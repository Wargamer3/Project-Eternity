using System;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The SPU2 reverb a sound set's configuration asks for (REVERBE mode, depth; CSound::SetReverb): the libsd preset of the mode in the core's
    /// work area, its output at EVOL = depth &lt;&lt; 8, so depth / 128 of full scale. The SPU's reverb runs at half the output rate, 24000 Hz, on
    /// what the voices with their effect send on (the sample's SPU attribute) feed it, and is the same circuit as the PS1's: two reflections per side
    /// fed back through the wall volume, four combs, then two all-pass filters, over a ring of 16-bit samples (psx-spx, SPU Reverb). The presets are
    /// libspu's, whose addresses count 8 bytes, so 4 samples. The reverb is linear, so what it adds to a sound can be computed beforehand.
    /// Modes 1 to 6 are ROOM, STUDIO_A, STUDIO_B, STUDIO_C, HALL and SPACE; the echo, delay and pipe modes need delay and feedback the game
    /// never sets, and are left without reverb like mode 0.
    /// </summary>
    public class DarkCloudReverb
    {
        public const int OutputRate = 48000;
        public const int RateDivider = 2;

        private const int SamplesPerAddressUnit = 4;
        private const float FullScale = 32768f;
        private const float DepthScale = 128f;
        private const int LastPresetMode = 6;

        /// <summary>
        /// The longest tail Process is asked to add after a sound.
        /// </summary>
        public const int MaximumTailFrames = OutputRate * 8;

        private const float SilentLevel = 1f;

        // The preset's registers, from 1F801DC0h on (psx-spx names: dAPF1, dAPF2, vIIR, vCOMB1, vWALL, vAPF1, vAPF2, mLSAME, mRSAME, mLCOMB1,
        // mRCOMB1, mLCOMB2, mRCOMB2, dLSAME, dRSAME, mLDIFF, mRDIFF, mLCOMB3, mRCOMB3, mLCOMB4, mRCOMB4, dLDIFF, dRDIFF, mLAPF1, mRAPF1,
        // mLAPF2, mRAPF2, vLIN, vRIN).
        private const int ApfDisplacement1 = 0;
        private const int ApfDisplacement2 = 1;
        private const int ReflectionVolume = 2;
        private const int CombVolume1 = 3;
        private const int WallVolume = 7;
        private const int ApfVolume1 = 8;
        private const int ApfVolume2 = 9;
        private const int LeftSame = 10;
        private const int RightSame = 11;
        private const int LeftComb1 = 12;
        private const int RightComb1 = 13;
        private const int LeftComb2 = 14;
        private const int RightComb2 = 15;
        private const int LeftSameSource = 16;
        private const int RightSameSource = 17;
        private const int LeftDifferent = 18;
        private const int RightDifferent = 19;
        private const int LeftComb3 = 20;
        private const int RightComb3 = 21;
        private const int LeftComb4 = 22;
        private const int RightComb4 = 23;
        private const int LeftDifferentSource = 24;
        private const int RightDifferentSource = 25;
        private const int LeftApf1 = 26;
        private const int RightApf1 = 27;
        private const int LeftApf2 = 28;
        private const int RightApf2 = 29;
        private const int LeftInputVolume = 30;
        private const int RightInputVolume = 31;

        private static readonly int[] ArrayWorkAreaSize = new int[] { 0, 0x26C0, 0x1F40, 0x4840, 0x6FE0, 0xADE0, 0xF6C0 };

        private static readonly ushort[][] ArrayPreset = new ushort[][]
        {
            null,
            new ushort[]
            {
                0x007D, 0x005B, 0x6D80, 0x54B8, 0xBED0, 0x0000, 0x0000, 0xBA80, 0x5800, 0x5300, 0x04D6, 0x0333, 0x03F0, 0x0227, 0x0374, 0x01EF,
                0x0334, 0x01B5, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000, 0x01B4, 0x0136, 0x00B8, 0x005C, 0x8000, 0x8000,
            },
            new ushort[]
            {
                0x0033, 0x0025, 0x70F0, 0x4FA8, 0xBCE0, 0x4410, 0xC0F0, 0x9C00, 0x5280, 0x4EC0, 0x03E4, 0x031B, 0x03A4, 0x02AF, 0x0372, 0x0266,
                0x031C, 0x025D, 0x025C, 0x018E, 0x022F, 0x0135, 0x01D2, 0x00B7, 0x018F, 0x00B5, 0x00B4, 0x0080, 0x004C, 0x0026, 0x8000, 0x8000,
            },
            new ushort[]
            {
                0x00B1, 0x007F, 0x70F0, 0x4FA8, 0xBCE0, 0x4510, 0xBEF0, 0xB4C0, 0x5280, 0x4EC0, 0x0904, 0x076B, 0x0824, 0x065F, 0x07A2, 0x0616,
                0x076C, 0x05ED, 0x05EC, 0x042E, 0x050F, 0x0305, 0x0462, 0x02B7, 0x042F, 0x0265, 0x0264, 0x01B2, 0x0100, 0x0080, 0x8000, 0x8000,
            },
            new ushort[]
            {
                0x00E3, 0x00A9, 0x6F60, 0x4FA8, 0xBCE0, 0x4510, 0xBEF0, 0xA680, 0x5680, 0x52C0, 0x0DFB, 0x0B58, 0x0D09, 0x0A3C, 0x0BD9, 0x0973,
                0x0B59, 0x08DA, 0x08D9, 0x05E9, 0x07EC, 0x04B0, 0x06EF, 0x03D2, 0x05EA, 0x031D, 0x031C, 0x0238, 0x0154, 0x00AA, 0x8000, 0x8000,
            },
            new ushort[]
            {
                0x01A5, 0x0139, 0x6000, 0x5000, 0x4C00, 0xB800, 0xBC00, 0xC000, 0x6000, 0x5C00, 0x15BA, 0x11BB, 0x14C2, 0x10BD, 0x11BC, 0x0DC1,
                0x11C0, 0x0DC3, 0x0DC0, 0x09C1, 0x0BC4, 0x07C1, 0x0A00, 0x06CD, 0x09C2, 0x05C1, 0x05C0, 0x041A, 0x0274, 0x013A, 0x8000, 0x8000,
            },
            new ushort[]
            {
                0x033D, 0x0231, 0x7E00, 0x5000, 0xB400, 0xB000, 0x4C00, 0xB000, 0x6000, 0x5400, 0x1ED6, 0x1A31, 0x1D14, 0x183B, 0x1BC2, 0x16B2,
                0x1A32, 0x15EF, 0x15EE, 0x1055, 0x1334, 0x0F2D, 0x11F6, 0x0C5D, 0x1056, 0x0AE1, 0x0AE0, 0x07A2, 0x0464, 0x0232, 0x8000, 0x8000,
            },
        };

        public readonly int Mode;
        public readonly int Depth;

        private readonly ushort[] ArrayRegister;
        private readonly float[] ArrayWork;
        private readonly float OutputVolume;
        private int BufferAddress;

        private DarkCloudReverb(int Mode, int Depth)
        {
            this.Mode = Mode;
            this.Depth = Depth;
            ArrayRegister = ArrayPreset[Mode];
            ArrayWork = new float[ArrayWorkAreaSize[Mode] / 2];
            OutputVolume = Depth / DepthScale;
            BufferAddress = 0;
        }

        /// <summary>
        /// The reverb of REVERBE Mode, Depth, or null when it adds nothing: mode 0 or one without a preset, or a depth of 0.
        /// </summary>
        public static DarkCloudReverb Create(int Mode, int Depth)
        {
            if (Mode < 1 || Mode > LastPresetMode || Depth <= 0)
            {
                return null;
            }

            return new DarkCloudReverb(Mode, Depth);
        }

        /// <summary>
        /// The reverb (already at its output volume) of interleaved stereo ArraySend at 48000 Hz, FrameCount frames of it followed by silence up to
        /// FrameCount + ExtraFrames, interleaved stereo. The reverb starts from a clear work area (SD_REV_MODE_CLEAR_WA). Each pair of frames is
        /// fed as their mean and the reverb's outputs are joined by a straight line.
        /// </summary>
        public float[] Process(float[] ArraySend, int FrameCount, int ExtraFrames)
        {
            Array.Clear(ArrayWork, 0, ArrayWork.Length);
            BufferAddress = 0;

            int TotalFrames = FrameCount + ExtraFrames;
            float[] ArrayWet = new float[TotalFrames * 2];
            float PreviousLeft = 0f;
            float PreviousRight = 0f;

            for (int F = 0; F < TotalFrames; F += RateDivider)
            {
                float InputLeft = 0f;
                float InputRight = 0f;
                for (int D = 0; D < RateDivider; ++D)
                {
                    if (F + D < FrameCount)
                    {
                        InputLeft += ArraySend[(F + D) * 2] / RateDivider;
                        InputRight += ArraySend[(F + D) * 2 + 1] / RateDivider;
                    }
                }

                float OutputLeft;
                float OutputRight;
                Step(InputLeft, InputRight, out OutputLeft, out OutputRight);

                for (int D = 0; D < RateDivider && F + D < TotalFrames; ++D)
                {
                    float Share = (D + 1) / (float)RateDivider;
                    ArrayWet[(F + D) * 2] = (PreviousLeft + (OutputLeft - PreviousLeft) * Share) * OutputVolume;
                    ArrayWet[(F + D) * 2 + 1] = (PreviousRight + (OutputRight - PreviousRight) * Share) * OutputVolume;
                }

                PreviousLeft = OutputLeft;
                PreviousRight = OutputRight;
            }

            return ArrayWet;
        }

        /// <summary>
        /// A mono sound effect played at SampleRate with its reverb, at 48000 Hz and scaled by Gain: the sound reaches both sides of the reverb, which
        /// comes back as the mean of its sides so the file stays mono and is panned as before. A sound that ends keeps the reverb's tail; a looping
        /// one (LoopStart from 0) plays its loop twice through the reverb and keeps the intro and the second pass, so its loop joins with the reverb
        /// the loop leaves. NewLoopStart is where the loop starts in the result, or -1.
        /// </summary>
        public short[] AddToMono(short[] ArraySample, double SampleRate, float Gain, int LoopStart, out int NewLoopStart)
        {
            double Step = SampleRate / OutputRate;
            float[] ArrayIntro;
            float[] ArrayLoop = new float[0];
            if (LoopStart >= 0)
            {
                ArrayIntro = Resample(ArraySample, 0, LoopStart, Step, Gain);
                ArrayLoop = Resample(ArraySample, LoopStart, ArraySample.Length - LoopStart, Step, Gain);
            }
            else
            {
                ArrayIntro = Resample(ArraySample, 0, ArraySample.Length, Step, Gain);
            }

            int DryFrames = ArrayIntro.Length + 2 * ArrayLoop.Length;
            float[] ArrayDry = new float[DryFrames];
            Array.Copy(ArrayIntro, 0, ArrayDry, 0, ArrayIntro.Length);
            Array.Copy(ArrayLoop, 0, ArrayDry, ArrayIntro.Length, ArrayLoop.Length);
            Array.Copy(ArrayLoop, 0, ArrayDry, ArrayIntro.Length + ArrayLoop.Length, ArrayLoop.Length);

            float[] ArraySend = new float[DryFrames * 2];
            for (int F = 0; F < DryFrames; ++F)
            {
                ArraySend[F * 2] = ArrayDry[F];
                ArraySend[F * 2 + 1] = ArrayDry[F];
            }

            int ExtraFrames = 0;
            if (LoopStart < 0)
            {
                ExtraFrames = MaximumTailFrames;
            }

            float[] ArrayWet = Process(ArraySend, DryFrames, ExtraFrames);
            List<float> ListOutput = new List<float>();
            if (LoopStart >= 0)
            {
                AddFrames(ListOutput, ArrayDry, ArrayWet, 0, ArrayIntro.Length);
                AddFrames(ListOutput, ArrayDry, ArrayWet, ArrayIntro.Length + ArrayLoop.Length, DryFrames);
                NewLoopStart = ArrayIntro.Length;
            }
            else
            {
                AddFrames(ListOutput, ArrayDry, ArrayWet, 0, DryFrames + GetTailFrames(ArrayWet, DryFrames));
                NewLoopStart = -1;
            }

            short[] ArrayOutput = new short[ListOutput.Count];
            for (int S = 0; S < ArrayOutput.Length; ++S)
            {
                ArrayOutput[S] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(ListOutput[S])));
            }

            return ArrayOutput;
        }

        private static void AddFrames(List<float> ListOutput, float[] ArrayDry, float[] ArrayWet, int StartFrame, int EndFrame)
        {
            for (int F = StartFrame; F < EndFrame; ++F)
            {
                float Dry = 0f;
                if (F < ArrayDry.Length)
                {
                    Dry = ArrayDry[F];
                }

                ListOutput.Add(Dry + (ArrayWet[F * 2] + ArrayWet[F * 2 + 1]) / 2f);
            }
        }

        /// <summary>
        /// Count samples from Start, read every Step samples between their neighbours, scaled by Gain.
        /// </summary>
        private static float[] Resample(short[] ArraySample, int Start, int Count, double Step, float Gain)
        {
            int FrameCount = (int)Math.Round(Count / Step);
            float[] ArrayFrame = new float[FrameCount];
            for (int F = 0; F < FrameCount; ++F)
            {
                double Position = F * Step;
                int Index = (int)Position;
                float Share = (float)(Position - Index);
                float First = ArraySample[Start + Math.Min(Index, Count - 1)];
                float Second = ArraySample[Start + Math.Min(Index + 1, Count - 1)];
                ArrayFrame[F] = (First + (Second - First) * Share) * Gain;
            }

            return ArrayFrame;
        }

        /// <summary>
        /// The frames of ArrayWet worth keeping after FrameCount: up to the last one louder than one 16-bit step.
        /// </summary>
        public static int GetTailFrames(float[] ArrayWet, int FrameCount)
        {
            int TotalFrames = ArrayWet.Length / 2;
            int LastLoudFrame = FrameCount;
            for (int F = FrameCount; F < TotalFrames; ++F)
            {
                if (Math.Abs(ArrayWet[F * 2]) >= SilentLevel || Math.Abs(ArrayWet[F * 2 + 1]) >= SilentLevel)
                {
                    LastLoudFrame = F + 1;
                }
            }

            return Math.Min(LastLoudFrame - FrameCount, MaximumTailFrames);
        }

        /// <summary>
        /// One step of the reverb at 24000 Hz (psx-spx): the same side and different side reflections, the combs, then both all-pass filters.
        /// </summary>
        private void Step(float InputLeft, float InputRight, out float OutputLeft, out float OutputRight)
        {
            float Lin = GetVolume(LeftInputVolume) * InputLeft;
            float Rin = GetVolume(RightInputVolume) * InputRight;
            float IIR = GetVolume(ReflectionVolume);
            float Wall = GetVolume(WallVolume);

            Write(LeftSame, 0, (Lin + Read(LeftSameSource, 0) * Wall - Read(LeftSame, -1)) * IIR + Read(LeftSame, -1));
            Write(RightSame, 0, (Rin + Read(RightSameSource, 0) * Wall - Read(RightSame, -1)) * IIR + Read(RightSame, -1));
            Write(LeftDifferent, 0, (Lin + Read(RightDifferentSource, 0) * Wall - Read(LeftDifferent, -1)) * IIR + Read(LeftDifferent, -1));
            Write(RightDifferent, 0, (Rin + Read(LeftDifferentSource, 0) * Wall - Read(RightDifferent, -1)) * IIR + Read(RightDifferent, -1));

            OutputLeft = GetVolume(CombVolume1) * Read(LeftComb1, 0) + GetVolume(CombVolume1 + 1) * Read(LeftComb2, 0)
                + GetVolume(CombVolume1 + 2) * Read(LeftComb3, 0) + GetVolume(CombVolume1 + 3) * Read(LeftComb4, 0);
            OutputRight = GetVolume(CombVolume1) * Read(RightComb1, 0) + GetVolume(CombVolume1 + 1) * Read(RightComb2, 0)
                + GetVolume(CombVolume1 + 2) * Read(RightComb3, 0) + GetVolume(CombVolume1 + 3) * Read(RightComb4, 0);

            OutputLeft = StepAllPass(OutputLeft, LeftApf1, ApfDisplacement1, ApfVolume1);
            OutputRight = StepAllPass(OutputRight, RightApf1, ApfDisplacement1, ApfVolume1);
            OutputLeft = StepAllPass(OutputLeft, LeftApf2, ApfDisplacement2, ApfVolume2);
            OutputRight = StepAllPass(OutputRight, RightApf2, ApfDisplacement2, ApfVolume2);

            BufferAddress = (BufferAddress + 1) % ArrayWork.Length;
        }

        private float StepAllPass(float Input, int Address, int Displacement, int Volume)
        {
            float Delayed = Read(Address, -ArrayRegister[Displacement] * SamplesPerAddressUnit);
            float Output = Input - GetVolume(Volume) * Delayed;
            Write(Address, 0, Output);
            return Output * GetVolume(Volume) + Delayed;
        }

        private float GetVolume(int Register)
        {
            return (short)ArrayRegister[Register] / FullScale;
        }

        private float Read(int Register, int Offset)
        {
            return ArrayWork[GetIndex(Register, Offset)];
        }

        /// <summary>
        /// What goes into the work area is held to 16 bits.
        /// </summary>
        private void Write(int Register, int Offset, float Value)
        {
            ArrayWork[GetIndex(Register, Offset)] = Math.Max(short.MinValue, Math.Min(short.MaxValue, Value));
        }

        private int GetIndex(int Register, int Offset)
        {
            int Index = (BufferAddress + ArrayRegister[Register] * SamplesPerAddressUnit + Offset) % ArrayWork.Length;
            if (Index < 0)
            {
                Index += ArrayWork.Length;
            }

            return Index;
        }
    }
}
