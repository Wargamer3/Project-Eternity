using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A sound bank of the game: a Sony SCEI .hd header (chunks Vers, Head, Vagi, Smpl, SSet, Prog) and its .bd of PS-ADPCM samples.
    /// The Head chunk gives where the Prog, SSet, Smpl and Vagi chunks start. Each of those holds, after its 8-byte name and its size, the
    /// highest index and a table of entry offsets from the chunk's start (0xFFFFFFFF for an empty slot). A program's splits each cover a range
    /// of keys and name a sample set, whose one sample names a VAG of the .bd.
    /// </summary>
    public class DarkCloudSoundBank
    {
        private const int HeadProgramOffset = 0x24;
        private const int HeadSampleSetOffset = 0x28;
        private const int HeadSampleOffset = 0x2C;
        private const int HeadVagOffset = 0x30;
        private const int ChunkHighestIndexOffset = 0x0C;
        private const int ChunkTableOffset = 0x10;
        private const uint EmptyEntry = 0xFFFFFFFF;
        private const int NoSampleSet = 0xFFFF;
        private const int ProgramSplitCount = 0x04;
        private const int ProgramSplitSize = 0x05;
        private const int ProgramVolume = 0x06;
        private const int ProgramPan = 0x07;
        private const int ProgramTranspose = 0x08;
        private const int ProgramDetune = 0x09;
        private const int SplitKeyLow = 0x02;
        private const int SplitKeyHigh = 0x04;
        private const int SplitBendLow = 0x06;
        private const int SplitBendHigh = 0x08;
        private const int SplitVolume = 0x10;
        private const int SplitPan = 0x11;
        private const int SplitTranspose = 0x12;
        private const int SplitDetune = 0x13;
        private const int SampleSetCount = 0x03;
        private const int SampleSetFirst = 0x04;
        private const int ProgramHeaderSize = 0x24;
        private const int SampleSetHeaderSize = 0x06;
        private const int SampleSize = 0x2A;
        private const int VagSize = 0x08;
        private const int SampleBaseNote = 0x0B;
        private const int SampleDetune = 0x0C;
        private const int SamplePan = 0x0D;
        private const int SampleVolume = 0x10;
        private const int SampleEnvelope1 = 0x12;
        private const int SampleEnvelope2 = 0x14;

        /// <summary>
        /// The sample's SPU attribute (sampleSpuAttr): 1 and 2 send it straight out left and right, 4 and 8 to the reverb, 0x10 and 0x20 pick
        /// the core. The music's samples are 0x1F or 0x13, the effects' 0x2F or 0x23.
        /// </summary>
        private const int SampleSpuAttribute = 0x29;
        private const int EffectSendFlags = 0x0C;
        private const int VagRate = 0x04;
        private const int VagLoop = 0x06;
        private const float UnitVolume = 128f;
        private const float DetunePerSemitone = 128f;
        private const float SemitonesPerOctave = 12f;
        private const int BlockSize = 16;
        private const int SamplesPerBlock = 28;
        private const int EndFlag = 0x01;
        private const int LoopStartFlag = 0x04;
        private const int HighestShift = 12;
        private const int ShiftPastHighest = 9;
        private const int WaveHeaderSize = 44;
        private const int SampleChunkSize = 60;
        private const int UnityNote = 60;
        private const int CentrePan = 64;
        private const float BendUnitsPerSemitone = 256f;

        private static readonly int[] ArrayFilterFirst = new int[] { 0, 60, 115, 98, 122 };
        private static readonly int[] ArrayFilterSecond = new int[] { 0, 0, -52, -55, -60 };

        private readonly byte[] ArrayHeader;
        private readonly byte[] ArraySampleData;

        public bool IsValid
        {
            get
            {
                return ArrayHeader != null && ArraySampleData != null && ArrayHeader.Length >= HeadVagOffset + 4
                    && IsChunkInside(HeadProgramOffset) && IsChunkInside(HeadSampleSetOffset) && IsChunkInside(HeadSampleOffset) && IsChunkInside(HeadVagOffset);
            }
        }

        public DarkCloudSoundBank(byte[] ArrayHeader, byte[] ArraySampleData)
        {
            this.ArrayHeader = ArrayHeader;
            this.ArraySampleData = ArraySampleData;
        }

        /// <summary>
        /// The sample a key of a program plays, as the IOP synth picks it: the first split whose key range holds the key, its sample set's
        /// sample and that sample's VAG. The sample plays faster or slower by the key's distance to the sample's base note, moved by the program's
        /// and the split's transpose and by their detune (128 to a semitone). Gain is the product of the program, split and sample volumes over 128,
        /// the pan adds how far the program, split and sample pans each stand from the centre (64), and the envelope is the sample's SPU ADSR.
        /// The split's bend ranges hold semitones in their high byte. Null when the program, the key's split or its sample set is missing.
        /// </summary>
        public DarkCloudBankNote GetBankNote(int Program, int Key)
        {
            int ProgramStart = GetEntryOffset(HeadProgramOffset, Program, ProgramHeaderSize);
            if (ProgramStart < 0)
            {
                return null;
            }

            int SplitStart = ProgramStart + BitConverter.ToInt32(ArrayHeader, ProgramStart);
            int SplitCount = ArrayHeader[ProgramStart + ProgramSplitCount];
            int SplitSize = ArrayHeader[ProgramStart + ProgramSplitSize];

            for (int S = 0; S < SplitCount; ++S)
            {
                int Split = SplitStart + S * SplitSize;
                if (Split + SplitSize > ArrayHeader.Length || Key < ArrayHeader[Split + SplitKeyLow] || Key > ArrayHeader[Split + SplitKeyHigh])
                {
                    continue;
                }

                int SampleSetIndex = BitConverter.ToUInt16(ArrayHeader, Split);
                if (SampleSetIndex == NoSampleSet)
                {
                    return null;
                }

                int SampleSet = GetEntryOffset(HeadSampleSetOffset, SampleSetIndex, SampleSetHeaderSize);
                if (SampleSet < 0 || ArrayHeader[SampleSet + SampleSetCount] == 0)
                {
                    return null;
                }

                int Sample = GetEntryOffset(HeadSampleOffset, BitConverter.ToUInt16(ArrayHeader, SampleSet + SampleSetFirst), SampleSize);
                if (Sample < 0)
                {
                    return null;
                }

                int Vag = GetEntryOffset(HeadVagOffset, BitConverter.ToUInt16(ArrayHeader, Sample), VagSize);
                if (Vag < 0)
                {
                    return null;
                }

                int Semitones = Key - ArrayHeader[Sample + SampleBaseNote] + (sbyte)ArrayHeader[ProgramStart + ProgramTranspose] + (sbyte)ArrayHeader[Split + SplitTranspose];
                int Detune = (sbyte)ArrayHeader[ProgramStart + ProgramDetune] + (sbyte)ArrayHeader[Split + SplitDetune] + (sbyte)ArrayHeader[Sample + SampleDetune];

                int VagOffset = BitConverter.ToInt32(ArrayHeader, Vag);
                double PlaybackRate = BitConverter.ToUInt16(ArrayHeader, Vag + VagRate) * Math.Pow(2, (Semitones + Detune / DetunePerSemitone) / SemitonesPerOctave);
                if (VagOffset < 0 || VagOffset >= ArraySampleData.Length || PlaybackRate <= 0)
                {
                    return null;
                }

                bool IsLooping = ArrayHeader[Vag + VagLoop] == 1;
                float Gain = ArrayHeader[ProgramStart + ProgramVolume] / UnitVolume * ArrayHeader[Split + SplitVolume] / UnitVolume * ArrayHeader[Sample + SampleVolume] / UnitVolume;
                int Pan = ArrayHeader[ProgramStart + ProgramPan] + ArrayHeader[Split + SplitPan] + ArrayHeader[Sample + SamplePan] - 2 * CentrePan;
                int Envelope1 = BitConverter.ToUInt16(ArrayHeader, Sample + SampleEnvelope1);
                int Envelope2 = BitConverter.ToUInt16(ArrayHeader, Sample + SampleEnvelope2);
                float BendRangeDown = BitConverter.ToUInt16(ArrayHeader, Split + SplitBendLow) / BendUnitsPerSemitone;
                float BendRangeUp = BitConverter.ToUInt16(ArrayHeader, Split + SplitBendHigh) / BendUnitsPerSemitone;

                bool IsReverbSent = (ArrayHeader[Sample + SampleSpuAttribute] & EffectSendFlags) != 0;

                return new DarkCloudBankNote(VagOffset, PlaybackRate, IsLooping, Gain, Pan, Envelope1, Envelope2, BendRangeDown, BendRangeUp, IsReverbSent);
            }

            return null;
        }

        /// <summary>
        /// Decodes the PS-ADPCM VAG at VagOffset: 16-byte blocks of 28 samples, a shift and filter byte, a flag byte and 14 bytes of nibbles,
        /// low nibble first. The block whose flags end the sample is the last one played. A looping sample starts its loop at the block
        /// with the loop start flag; LoopStart is then that sample, otherwise -1.
        /// </summary>
        public short[] DecodeVag(int VagOffset, bool IsLooping, out int LoopStart)
        {
            List<short> ListSample = new List<short>();
            LoopStart = -1;
            int Previous = 0;
            int BeforePrevious = 0;

            for (int B = VagOffset; B + BlockSize <= ArraySampleData.Length; B += BlockSize)
            {
                int Shift = ArraySampleData[B] & 0x0F;
                int Filter = ArraySampleData[B] >> 4;
                int Flags = ArraySampleData[B + 1];

                if (Filter >= ArrayFilterFirst.Length)
                {
                    Filter = 0;
                }

                if (Shift > HighestShift)
                {
                    Shift = ShiftPastHighest;
                }

                if (IsLooping && LoopStart < 0 && (Flags & LoopStartFlag) != 0)
                {
                    LoopStart = ListSample.Count;
                }

                for (int N = 0; N < SamplesPerBlock; ++N)
                {
                    int Packed = ArraySampleData[B + 2 + N / 2];
                    int Nibble = Packed & 0x0F;
                    if (N % 2 == 1)
                    {
                        Nibble = Packed >> 4;
                    }

                    int Value = (short)(Nibble << 12) >> Shift;
                    Value += (Previous * ArrayFilterFirst[Filter] + BeforePrevious * ArrayFilterSecond[Filter] + 32) >> 6;
                    Value = Math.Max(short.MinValue, Math.Min(short.MaxValue, Value));
                    BeforePrevious = Previous;
                    Previous = Value;
                    ListSample.Add((short)Value);
                }

                if ((Flags & EndFlag) != 0)
                {
                    break;
                }
            }

            return ListSample.ToArray();
        }

        /// <summary>
        /// A 16-bit WAV file of the samples played at SampleRate, scaled by Gain, with ChannelCount interleaved channels (1 for mono, 2 for stereo).
        /// A loop start (in frames) adds a smpl chunk looping from there to the last frame.
        /// </summary>
        public static byte[] GetWave(short[] ArraySample, int ChannelCount, int SampleRate, float Gain, int LoopStart)
        {
            int DataSize = ArraySample.Length * 2;
            int FrameCount = ArraySample.Length / ChannelCount;
            int ChunkSize = 0;
            if (LoopStart >= 0)
            {
                ChunkSize = SampleChunkSize + 8;
            }

            using (MemoryStream Stream = new MemoryStream(WaveHeaderSize + ChunkSize + DataSize))
            using (BinaryWriter BW = new BinaryWriter(Stream))
            {
                BW.Write(Encoding.ASCII.GetBytes("RIFF"));
                BW.Write(WaveHeaderSize - 8 + ChunkSize + DataSize);
                BW.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                BW.Write(16);
                BW.Write((short)1);
                BW.Write((short)ChannelCount);
                BW.Write(SampleRate);
                BW.Write(SampleRate * 2 * ChannelCount);
                BW.Write((short)(2 * ChannelCount));
                BW.Write((short)16);

                if (LoopStart >= 0)
                {
                    BW.Write(Encoding.ASCII.GetBytes("smpl"));
                    BW.Write(SampleChunkSize);
                    BW.Write(0);
                    BW.Write(0);
                    BW.Write((int)(1000000000L / SampleRate));
                    BW.Write(UnityNote);
                    BW.Write(0);
                    BW.Write(0);
                    BW.Write(0);
                    BW.Write(1);
                    BW.Write(0);
                    BW.Write(0);
                    BW.Write(0);
                    BW.Write(LoopStart);
                    BW.Write(FrameCount - 1);
                    BW.Write(0);
                    BW.Write(0);
                }

                BW.Write(Encoding.ASCII.GetBytes("data"));
                BW.Write(DataSize);
                foreach (short ActiveSample in ArraySample)
                {
                    int Scaled = (int)Math.Round(ActiveSample * Gain);
                    BW.Write((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Scaled)));
                }

                BW.Flush();
                return Stream.ToArray();
            }
        }

        private bool IsChunkInside(int HeadOffset)
        {
            uint ChunkStart = BitConverter.ToUInt32(ArrayHeader, HeadOffset);
            return ChunkStart != EmptyEntry && ChunkStart + ChunkTableOffset <= ArrayHeader.Length;
        }

        /// <summary>
        /// The start of entry Index of the chunk the Head names at HeadOffset, or -1 when the slot is empty or its EntrySize bytes are not all in the header.
        /// </summary>
        private int GetEntryOffset(int HeadOffset, int Index, int EntrySize)
        {
            int ChunkStart = (int)BitConverter.ToUInt32(ArrayHeader, HeadOffset);
            if (Index < 0 || Index > BitConverter.ToInt32(ArrayHeader, ChunkStart + ChunkHighestIndexOffset))
            {
                return -1;
            }

            int TableEntry = ChunkStart + ChunkTableOffset + Index * 4;
            if (TableEntry + 4 > ArrayHeader.Length)
            {
                return -1;
            }

            uint EntryOffset = BitConverter.ToUInt32(ArrayHeader, TableEntry);
            if (EntryOffset == EmptyEntry || ChunkStart + EntryOffset + EntrySize > ArrayHeader.Length)
            {
                return -1;
            }

            return ChunkStart + (int)EntryOffset;
        }
    }
}
