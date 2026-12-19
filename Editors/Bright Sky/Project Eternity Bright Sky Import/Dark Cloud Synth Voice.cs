using System;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// One SPU voice playing a note of a sequence: the decoded sample read at the note's rate (linear interpolation, where the SPU uses its
    /// Gaussian filter), looping from its loop start, shaped by the sample's ADSR envelope as the SPU steps it once per output sample.
    /// ADSR1 holds the attack mode (bit 15), the attack rate (bits 14-8), the decay shift (bits 7-4) and the sustain level (bits 3-0, (N + 1) x 0x800);
    /// ADSR2 holds the sustain mode (bit 15), direction (bit 14) and rate (bits 12-6), and the release mode (bit 5) and shift (bits 4-0).
    /// A rate is a shift (its upper bits) and a step (its two lower bits): the level moves by the step every 2^(shift - 11) samples, or by the step
    /// times 2^(11 - shift) every sample. Exponential decreases scale the step by the level; an exponential increase slows four times above 0x6000.
    /// </summary>
    public class DarkCloudSynthVoice
    {
        public enum EnvelopePhases { Attack, Decay, Sustain, Release, Off }

        public const int MaximumLevel = 0x7FFF;

        private const int SustainLevelUnit = 0x800;
        private const int ExponentialSlowLevel = 0x6000;
        private const int SlowCycleFactor = 4;
        private const int UnshiftedRate = 11;
        private const int LevelShift = 15;
        private const double MaximumStep = 4.0;
        private const float SemitonesPerOctave = 12f;

        public readonly int Channel;
        public readonly int Key;
        public readonly int Velocity;
        public readonly DarkCloudBankNote Note;
        public EnvelopePhases Phase;
        public int Level;
        public float LeftGain;
        public float RightGain;

        private readonly short[] ArraySample;
        private readonly int LoopStart;
        private readonly int OutputRate;
        private double Position;
        private double Step;
        private int EnvelopeCounter;

        public bool IsReleased
        {
            get
            {
                return Phase == EnvelopePhases.Release || Phase == EnvelopePhases.Off;
            }
        }

        public DarkCloudSynthVoice(int Channel, int Key, int Velocity, DarkCloudBankNote Note, short[] ArraySample, int LoopStart, int OutputRate)
        {
            this.Channel = Channel;
            this.Key = Key;
            this.Velocity = Velocity;
            this.Note = Note;
            this.ArraySample = ArraySample;
            this.LoopStart = LoopStart;
            this.OutputRate = OutputRate;
            Phase = EnvelopePhases.Attack;
            Level = 0;
            LeftGain = 0f;
            RightGain = 0f;
            Position = 0;
            Step = Note.PlaybackRate / OutputRate;
            EnvelopeCounter = 0;

            if (ArraySample.Length == 0)
            {
                Phase = EnvelopePhases.Off;
            }
        }

        /// <summary>
        /// The pitch moved by Semitones from the note's own (a pitch bend). The SPU cannot play faster than four times the output rate.
        /// </summary>
        public void SetPitch(float Semitones)
        {
            Step = Math.Min(MaximumStep, Note.PlaybackRate * Math.Pow(2, Semitones / SemitonesPerOctave) / OutputRate);
        }

        /// <summary>
        /// Key off: the envelope goes to its release.
        /// </summary>
        public void Release()
        {
            if (Phase != EnvelopePhases.Off)
            {
                Phase = EnvelopePhases.Release;
                EnvelopeCounter = 0;
            }
        }

        /// <summary>
        /// Adds FrameCount frames of the voice to the interleaved stereo ArrayMix from frame FirstFrame. The voice stops when its envelope ends
        /// or a sample that does not loop runs out.
        /// </summary>
        public void Mix(float[] ArrayMix, int FirstFrame, int FrameCount)
        {
            for (int F = 0; F < FrameCount && Phase != EnvelopePhases.Off; ++F)
            {
                int Index = (int)Position;
                double Fraction = Position - Index;
                float Current = ArraySample[Index];
                float Next = GetNextSample(Index);
                float Value = (float)(Current + (Next - Current) * Fraction) * Level / MaximumLevel;

                int MixIndex = (FirstFrame + F) * 2;
                ArrayMix[MixIndex] += Value * LeftGain;
                ArrayMix[MixIndex + 1] += Value * RightGain;

                Position += Step;
                if (Position >= ArraySample.Length)
                {
                    if (LoopStart < 0)
                    {
                        Phase = EnvelopePhases.Off;
                        return;
                    }

                    Position = LoopStart + (Position - ArraySample.Length) % (ArraySample.Length - LoopStart);
                }

                StepEnvelope();
            }
        }

        /// <summary>
        /// One SPU envelope step. Attack rises to the top and gives way to the decay, which falls to the sustain level; sustain moves until key off,
        /// and the release falls to silence, which ends the voice.
        /// </summary>
        public void StepEnvelope()
        {
            switch (Phase)
            {
                case EnvelopePhases.Attack:
                    Advance((Note.Envelope1 >> 8) & 0x7F, (Note.Envelope1 & 0x8000) != 0, false);
                    if (Level >= MaximumLevel)
                    {
                        Level = MaximumLevel;
                        Phase = EnvelopePhases.Decay;
                        EnvelopeCounter = 0;
                    }
                    break;

                case EnvelopePhases.Decay:
                    if (Level <= GetSustainLevel())
                    {
                        Phase = EnvelopePhases.Sustain;
                        EnvelopeCounter = 0;
                        break;
                    }

                    Advance(((Note.Envelope1 >> 4) & 0x0F) << 2, true, true);
                    break;

                case EnvelopePhases.Sustain:
                    Advance((Note.Envelope2 >> 6) & 0x7F, (Note.Envelope2 & 0x8000) != 0, (Note.Envelope2 & 0x4000) != 0);
                    break;

                case EnvelopePhases.Release:
                    Advance((Note.Envelope2 & 0x1F) << 2, (Note.Envelope2 & 0x20) != 0, true);
                    if (Level <= 0)
                    {
                        Level = 0;
                        Phase = EnvelopePhases.Off;
                    }
                    break;
            }
        }

        private int GetSustainLevel()
        {
            return Math.Min(MaximumLevel, ((Note.Envelope1 & 0x0F) + 1) * SustainLevelUnit);
        }

        private void Advance(int Rate, bool IsExponential, bool IsDecreasing)
        {
            int Shift = Rate >> 2;
            int BaseStep = 7 - (Rate & 3);
            if (IsDecreasing)
            {
                BaseStep = -8 + (Rate & 3);
            }

            int Cycles = 1 << Math.Max(0, Shift - UnshiftedRate);
            int StepValue = BaseStep << Math.Max(0, UnshiftedRate - Shift);

            if (IsExponential && !IsDecreasing && Level > ExponentialSlowLevel)
            {
                Cycles *= SlowCycleFactor;
            }

            if (IsExponential && IsDecreasing)
            {
                StepValue = (StepValue * Level) >> LevelShift;
            }

            ++EnvelopeCounter;
            if (EnvelopeCounter < Cycles)
            {
                return;
            }

            EnvelopeCounter = 0;
            Level = Math.Max(0, Math.Min(MaximumLevel, Level + StepValue));
        }

        private float GetNextSample(int Index)
        {
            if (Index + 1 < ArraySample.Length)
            {
                return ArraySample[Index + 1];
            }

            if (LoopStart >= 0)
            {
                return ArraySample[LoopStart];
            }

            return 0f;
        }
    }
}
