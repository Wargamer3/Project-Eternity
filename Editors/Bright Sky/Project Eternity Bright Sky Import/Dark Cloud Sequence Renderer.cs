using System;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Plays a sequence with its bank into stereo samples at the SPU2's 48000 Hz, the way the IOP synth plays it: a program change picks the
    /// program, a note on starts a voice on the key's sample and a note off releases it. A voice's level is the square of its velocity, the
    /// channel's volume (controller 7) and expression (controller 11) over 127 each, times the note's gain; its pan adds the channel's pan
    /// (controller 10) to the note's and shares the level between the sides at constant power. The decomp does not hold MODHSYN's own laws:
    /// these are General MIDI's, the ones the usual SF2 conversions of these banks play with, and they keep the music from clipping.
    /// A pitch bend moves the channel's voices within their split's bend range.
    /// A looping sequence plays up to its loop end, jumps back to its loop start with every voice still sounding and plays the loop once more:
    /// the samples kept are the intro and that second pass, which starts with the sound of the loop end, so the loop joins seamlessly.
    /// With a reverb, the voices whose sample sends to it are mixed apart, run through it and added back with what it gives; the second pass
    /// starts with the reverb the first one left, and a sequence that ends keeps the reverb's tail.
    /// </summary>
    public class DarkCloudSequenceRenderer
    {
        public const int OutputRate = 48000;

        private const int ChannelCount = 16;
        private const int OutputChannels = 2;
        private const int DefaultTempo = 500000;
        private const double MicrosecondsPerSecond = 1000000.0;
        private const int FullMidiValue = 127;
        private const int CentrePan = 64;
        private const int PitchBendCentre = 8192;
        private const float PitchBendUp = 8191f;
        private const float PitchBendDown = 8192f;
        private const int VolumeController = 7;
        private const int PanController = 10;
        private const int ExpressionController = 11;
        private const int StartVolume = 100;
        private const int TailSeconds = 10;
        private const int InitialFrames = OutputRate * 60;

        private readonly DarkCloudSoundBank Bank;
        private readonly DarkCloudSequence Sequence;
        private readonly Dictionary<int, short[]> DicSampleByVag;
        private readonly Dictionary<int, int> DicLoopStartByVag;
        private readonly List<DarkCloudSynthVoice> ListVoice;
        private readonly int[] ArrayProgram;
        private readonly int[] ArrayVolume;
        private readonly int[] ArrayExpression;
        private readonly int[] ArrayPan;
        private readonly int[] ArrayBend;
        private readonly DarkCloudReverb Reverb;
        private float[] ArrayMix;
        private float[] ArraySend;
        private int MixFrameCount;

        /// <summary>
        /// The loudest sample of the last render, before Gain, as a share of full scale: above 1 the render clipped.
        /// </summary>
        public float Peak;

        public DarkCloudSequenceRenderer(DarkCloudSoundBank Bank, DarkCloudSequence Sequence)
            : this(Bank, Sequence, null)
        {
        }

        /// <summary>
        /// The renderer with the reverb of the set's configuration, or null for none.
        /// </summary>
        public DarkCloudSequenceRenderer(DarkCloudSoundBank Bank, DarkCloudSequence Sequence, DarkCloudReverb Reverb)
        {
            this.Bank = Bank;
            this.Reverb = Reverb;
            this.Sequence = Sequence;
            DicSampleByVag = new Dictionary<int, short[]>();
            DicLoopStartByVag = new Dictionary<int, int>();
            ListVoice = new List<DarkCloudSynthVoice>();
            ArrayProgram = new int[ChannelCount];
            ArrayVolume = new int[ChannelCount];
            ArrayExpression = new int[ChannelCount];
            ArrayPan = new int[ChannelCount];
            ArrayBend = new int[ChannelCount];
            ArrayMix = new float[0];
            ArraySend = new float[0];
            MixFrameCount = 0;
            Peak = 0f;
        }

        /// <summary>
        /// The whole sequence as interleaved 16-bit stereo, scaled by Gain. LoopStart is the frame the loop goes back to, the loop running to
        /// the last frame, or -1 when the sequence does not loop; it then plays to its end and on until every voice is silent (10 s at most).
        /// </summary>
        public short[] Render(float Gain, out int LoopStart)
        {
            Reset();

            List<DarkCloudSequenceEvent> ListEvent = Sequence.ListEvent;
            double FramesPerTick = GetFramesPerTick(DefaultTempo);
            double ExactFrame = 0;
            int Tick = 0;
            int Index = 0;
            int FirstLoopStartFrame = -1;
            int FirstLoopEndFrame = -1;
            int EndFrame = -1;

            while (Index < ListEvent.Count)
            {
                DarkCloudSequenceEvent ActiveEvent = ListEvent[Index];
                if (ActiveEvent.Tick > Tick)
                {
                    ExactFrame += (ActiveEvent.Tick - Tick) * FramesPerTick;
                    Tick = ActiveEvent.Tick;
                    RenderTo((int)Math.Round(ExactFrame));
                }

                if (Index == Sequence.LoopStartIndex && FirstLoopStartFrame < 0)
                {
                    FirstLoopStartFrame = MixFrameCount;
                }

                if (Index == Sequence.LoopEndIndex)
                {
                    if (FirstLoopEndFrame >= 0)
                    {
                        EndFrame = MixFrameCount;
                        break;
                    }

                    FirstLoopEndFrame = MixFrameCount;
                    Index = Sequence.LoopStartIndex + 1;
                    Tick = ListEvent[Sequence.LoopStartIndex].Tick;
                    continue;
                }

                if (ActiveEvent.Kind == DarkCloudSequenceEvent.EventKinds.End)
                {
                    break;
                }

                if (ActiveEvent.Kind == DarkCloudSequenceEvent.EventKinds.Tempo)
                {
                    FramesPerTick = GetFramesPerTick(ActiveEvent.Data1);
                }
                else
                {
                    ApplyEvent(ActiveEvent);
                }

                ++Index;
            }

            if (EndFrame < 0)
            {
                int TailEnd = MixFrameCount + TailSeconds * OutputRate;
                while (ListVoice.Count > 0 && MixFrameCount < TailEnd)
                {
                    RenderTo(Math.Min(TailEnd, MixFrameCount + OutputRate / 10));
                }

                AddReverb(true);
                LoopStart = -1;
                return GetSamples(Gain, 0, MixFrameCount, 0, 0);
            }

            AddReverb(false);
            LoopStart = FirstLoopStartFrame;
            return GetSamples(Gain, 0, FirstLoopStartFrame, FirstLoopEndFrame, EndFrame);
        }

        private void Reset()
        {
            ListVoice.Clear();
            MixFrameCount = 0;
            ArrayMix = new float[InitialFrames * OutputChannels];
            ArraySend = new float[InitialFrames * OutputChannels];
            Peak = 0f;

            for (int C = 0; C < ChannelCount; ++C)
            {
                ArrayProgram[C] = 0;
                ArrayVolume[C] = StartVolume;
                ArrayExpression[C] = FullMidiValue;
                ArrayPan[C] = CentrePan;
                ArrayBend[C] = PitchBendCentre;
            }
        }

        private double GetFramesPerTick(int Tempo)
        {
            return Tempo / MicrosecondsPerSecond * OutputRate / Math.Max(1, Sequence.Division);
        }

        private void ApplyEvent(DarkCloudSequenceEvent ActiveEvent)
        {
            int Channel = ActiveEvent.Channel;

            switch (ActiveEvent.Kind)
            {
                case DarkCloudSequenceEvent.EventKinds.NoteOn:
                    if (ActiveEvent.Data2 == 0)
                    {
                        ReleaseKey(Channel, ActiveEvent.Data1);
                    }
                    else
                    {
                        StartNote(Channel, ActiveEvent.Data1, ActiveEvent.Data2);
                    }
                    break;

                case DarkCloudSequenceEvent.EventKinds.NoteOff:
                    ReleaseKey(Channel, ActiveEvent.Data1);
                    break;

                case DarkCloudSequenceEvent.EventKinds.Program:
                    ArrayProgram[Channel] = ActiveEvent.Data1;
                    break;

                case DarkCloudSequenceEvent.EventKinds.Controller:
                    if (ActiveEvent.Data1 == VolumeController)
                    {
                        ArrayVolume[Channel] = ActiveEvent.Data2;
                    }
                    else if (ActiveEvent.Data1 == ExpressionController)
                    {
                        ArrayExpression[Channel] = ActiveEvent.Data2;
                    }
                    else if (ActiveEvent.Data1 == PanController)
                    {
                        ArrayPan[Channel] = ActiveEvent.Data2;
                    }

                    UpdateChannelVoices(Channel);
                    break;

                case DarkCloudSequenceEvent.EventKinds.PitchBend:
                    ArrayBend[Channel] = ActiveEvent.Data1 | (ActiveEvent.Data2 << 7);
                    UpdateChannelVoices(Channel);
                    break;
            }
        }

        /// <summary>
        /// A new voice for the key. A voice of the same key and channel still held is released first.
        /// </summary>
        private void StartNote(int Channel, int Key, int Velocity)
        {
            ReleaseKey(Channel, Key);

            DarkCloudBankNote Note = Bank.GetBankNote(ArrayProgram[Channel], Key);
            if (Note == null)
            {
                return;
            }

            if (!DicSampleByVag.ContainsKey(Note.VagOffset))
            {
                int SampleLoopStart;
                DicSampleByVag.Add(Note.VagOffset, Bank.DecodeVag(Note.VagOffset, Note.IsLooping, out SampleLoopStart));
                DicLoopStartByVag.Add(Note.VagOffset, SampleLoopStart);
            }

            DarkCloudSynthVoice NewVoice = new DarkCloudSynthVoice(Channel, Key, Velocity, Note, DicSampleByVag[Note.VagOffset], DicLoopStartByVag[Note.VagOffset], OutputRate);
            UpdateVoice(NewVoice);
            ListVoice.Add(NewVoice);
        }

        private void ReleaseKey(int Channel, int Key)
        {
            foreach (DarkCloudSynthVoice ActiveVoice in ListVoice)
            {
                if (ActiveVoice.Channel == Channel && ActiveVoice.Key == Key && !ActiveVoice.IsReleased)
                {
                    ActiveVoice.Release();
                }
            }
        }

        private void UpdateChannelVoices(int Channel)
        {
            foreach (DarkCloudSynthVoice ActiveVoice in ListVoice)
            {
                if (ActiveVoice.Channel == Channel)
                {
                    UpdateVoice(ActiveVoice);
                }
            }
        }

        private void UpdateVoice(DarkCloudSynthVoice ActiveVoice)
        {
            int Channel = ActiveVoice.Channel;
            float Loudness = ActiveVoice.Velocity / (float)FullMidiValue * ArrayVolume[Channel] / FullMidiValue * ArrayExpression[Channel] / FullMidiValue;
            float Level = Loudness * Loudness * ActiveVoice.Note.Gain;
            int Pan = Math.Max(0, Math.Min(FullMidiValue, ArrayPan[Channel] + ActiveVoice.Note.Pan - CentrePan));
            double PanAngle = Pan / (double)FullMidiValue * Math.PI / 2;

            ActiveVoice.LeftGain = Level * (float)Math.Cos(PanAngle);
            ActiveVoice.RightGain = Level * (float)Math.Sin(PanAngle);

            int Bend = ArrayBend[Channel] - PitchBendCentre;
            float Semitones = Bend / PitchBendDown * ActiveVoice.Note.BendRangeDown;
            if (Bend > 0)
            {
                Semitones = Bend / PitchBendUp * ActiveVoice.Note.BendRangeUp;
            }

            ActiveVoice.SetPitch(Semitones);
        }

        /// <summary>
        /// Mixes every voice up to frame EndFrame and forgets the voices that went silent.
        /// </summary>
        private void RenderTo(int EndFrame)
        {
            if (EndFrame <= MixFrameCount)
            {
                return;
            }

            Reserve(EndFrame);

            int FrameCount = EndFrame - MixFrameCount;
            for (int V = ListVoice.Count - 1; V >= 0; --V)
            {
                if (Reverb != null && ListVoice[V].Note.IsReverbSent)
                {
                    ListVoice[V].Mix(ArraySend, MixFrameCount, FrameCount);
                }
                else
                {
                    ListVoice[V].Mix(ArrayMix, MixFrameCount, FrameCount);
                }
                if (ListVoice[V].Phase == DarkCloudSynthVoice.EnvelopePhases.Off)
                {
                    ListVoice.RemoveAt(V);
                }
            }

            MixFrameCount = EndFrame;
        }

        /// <summary>
        /// Makes room in the mix and the send for EndFrame frames.
        /// </summary>
        private void Reserve(int EndFrame)
        {
            if (EndFrame * OutputChannels <= ArrayMix.Length)
            {
                return;
            }

            int Length = Math.Max(ArrayMix.Length * 2, EndFrame * OutputChannels);
            float[] ArrayLargerMix = new float[Length];
            Array.Copy(ArrayMix, ArrayLargerMix, MixFrameCount * OutputChannels);
            ArrayMix = ArrayLargerMix;

            float[] ArrayLargerSend = new float[Length];
            Array.Copy(ArraySend, ArrayLargerSend, Math.Min(ArraySend.Length, MixFrameCount * OutputChannels));
            ArraySend = ArrayLargerSend;
        }

        /// <summary>
        /// The sent voices back into the mix with the reverb they make; with HasTail, the reverb's tail lengthens the mix.
        /// </summary>
        private void AddReverb(bool HasTail)
        {
            if (Reverb == null)
            {
                return;
            }

            int ExtraFrames = 0;
            if (HasTail)
            {
                ExtraFrames = DarkCloudReverb.MaximumTailFrames;
            }

            float[] ArrayWet = Reverb.Process(ArraySend, MixFrameCount, ExtraFrames);
            int TailFrames = 0;
            if (HasTail)
            {
                TailFrames = DarkCloudReverb.GetTailFrames(ArrayWet, MixFrameCount);
            }

            int FrameCount = MixFrameCount;
            Reserve(FrameCount + TailFrames);
            for (int S = 0; S < (FrameCount + TailFrames) * OutputChannels; ++S)
            {
                float Sent = 0f;
                if (S < FrameCount * OutputChannels)
                {
                    Sent = ArraySend[S];
                }

                ArrayMix[S] += Sent + ArrayWet[S];
            }

            MixFrameCount = FrameCount + TailFrames;
        }

        /// <summary>
        /// Frames FirstStart to FirstEnd then SecondStart to SecondEnd of the mix, scaled by Gain and clipped to 16 bits.
        /// </summary>
        private short[] GetSamples(float Gain, int FirstStart, int FirstEnd, int SecondStart, int SecondEnd)
        {
            int FrameCount = FirstEnd - FirstStart + SecondEnd - SecondStart;
            short[] ArraySample = new short[FrameCount * OutputChannels];
            int Output = 0;

            Output = CopySamples(ArraySample, Output, Gain, FirstStart, FirstEnd);
            CopySamples(ArraySample, Output, Gain, SecondStart, SecondEnd);
            return ArraySample;
        }

        private int CopySamples(short[] ArraySample, int Output, float Gain, int StartFrame, int EndFrame)
        {
            for (int S = StartFrame * OutputChannels; S < EndFrame * OutputChannels; ++S)
            {
                float Value = ArrayMix[S];
                Peak = Math.Max(Peak, Math.Abs(Value) / short.MaxValue);
                int Scaled = (int)Math.Round(Value * Gain);
                ArraySample[Output] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Scaled));
                ++Output;
            }

            return Output;
        }
    }
}
