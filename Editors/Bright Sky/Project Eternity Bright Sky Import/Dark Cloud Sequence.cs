using System;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A music sequence of an SQ file (Sony SCEI chunks Vers, Sequ, Midi). The Sequ chunk gives where the Midi chunk starts, whose table gives each
    /// sequence's start from the chunk's start. A sequence holds a 4-byte mode, the ticks per quarter note and then MIDI events packed tighter than
    /// a standard file: a delta time comes first and after each event, except after a channel message whose last data byte carries the high bit,
    /// which means the next event follows on the same tick. A note off holds only its key, and running status applies as in MIDI.
    /// The sequence loops between controller 99 set to 0 (loop start) and controller 99 set to 1 (loop end).
    /// </summary>
    public class DarkCloudSequence
    {
        private const int SequenceChunkOffset = 0x10;
        private const int MidiChunkOffset = 0x14;
        private const int ChunkHighestIndexOffset = 0x0C;
        private const int ChunkTableOffset = 0x10;
        private const uint EmptyEntry = 0xFFFFFFFF;
        private const int SequenceHeaderSize = 6;
        private const int DivisionOffset = 4;
        private const int DataFlag = 0x80;
        private const int DataMask = 0x7F;
        private const int MetaStatus = 0xFF;
        private const int TempoMeta = 0x51;
        private const int EndMeta = 0x2F;
        private const int LoopController = 99;
        private const int LoopStartMarker = 0;
        private const int LoopEndMarker = 1;

        public readonly int Division;
        public readonly List<DarkCloudSequenceEvent> ListEvent;

        /// <summary>
        /// The index in ListEvent of the loop start and of the loop end markers, or -1 when the sequence does not loop.
        /// </summary>
        public readonly int LoopStartIndex;
        public readonly int LoopEndIndex;

        public DarkCloudSequence(int Division, List<DarkCloudSequenceEvent> ListEvent)
        {
            this.Division = Division;
            this.ListEvent = ListEvent;
            LoopStartIndex = -1;
            LoopEndIndex = -1;

            for (int E = 0; E < ListEvent.Count; ++E)
            {
                DarkCloudSequenceEvent ActiveEvent = ListEvent[E];
                if (ActiveEvent.Kind != DarkCloudSequenceEvent.EventKinds.Controller || ActiveEvent.Data1 != LoopController)
                {
                    continue;
                }

                if (ActiveEvent.Data2 == LoopStartMarker && LoopStartIndex < 0)
                {
                    LoopStartIndex = E;
                }
                else if (ActiveEvent.Data2 == LoopEndMarker && LoopStartIndex >= 0 && LoopEndIndex < 0)
                {
                    LoopEndIndex = E;
                }
            }

            if (LoopEndIndex < 0)
            {
                LoopStartIndex = -1;
            }
        }

        /// <summary>
        /// Every sequence of an SQ file, in the order of its Midi table. A file that is too short or broken gives the sequences read before the damage.
        /// </summary>
        public static List<DarkCloudSequence> ReadSequences(byte[] ArraySequence)
        {
            List<DarkCloudSequence> ListSequence = new List<DarkCloudSequence>();
            if (ArraySequence == null || ArraySequence.Length < SequenceChunkOffset + MidiChunkOffset + 4)
            {
                return ListSequence;
            }

            int MidiChunk = BitConverter.ToInt32(ArraySequence, SequenceChunkOffset + MidiChunkOffset);
            if (MidiChunk < 0 || MidiChunk + ChunkTableOffset > ArraySequence.Length)
            {
                return ListSequence;
            }

            int HighestIndex = BitConverter.ToInt32(ArraySequence, MidiChunk + ChunkHighestIndexOffset);
            for (int S = 0; S <= HighestIndex; ++S)
            {
                int TableEntry = MidiChunk + ChunkTableOffset + S * 4;
                if (TableEntry + 4 > ArraySequence.Length)
                {
                    break;
                }

                uint EntryOffset = BitConverter.ToUInt32(ArraySequence, TableEntry);
                if (EntryOffset == EmptyEntry || MidiChunk + EntryOffset + SequenceHeaderSize > ArraySequence.Length)
                {
                    continue;
                }

                int SequenceStart = MidiChunk + (int)EntryOffset;
                int Division = BitConverter.ToUInt16(ArraySequence, SequenceStart + DivisionOffset);
                ListSequence.Add(new DarkCloudSequence(Division, ReadEvents(ArraySequence, SequenceStart + SequenceHeaderSize)));
            }

            return ListSequence;
        }

        /// <summary>
        /// The events from Offset up to the end of track (or the end of the data).
        /// </summary>
        private static List<DarkCloudSequenceEvent> ReadEvents(byte[] ArraySequence, int Offset)
        {
            List<DarkCloudSequenceEvent> ListEvent = new List<DarkCloudSequenceEvent>();
            int Position = Offset;
            int Tick = 0;
            int Status = -1;

            if (!ReadDelta(ArraySequence, ref Position, ref Tick))
            {
                return ListEvent;
            }

            while (Position < ArraySequence.Length)
            {
                if (ArraySequence[Position] >= DataFlag)
                {
                    Status = ArraySequence[Position];
                    ++Position;
                }

                if (Status < 0)
                {
                    break;
                }

                if (Status == MetaStatus)
                {
                    if (Position + 2 > ArraySequence.Length)
                    {
                        break;
                    }

                    int MetaType = ArraySequence[Position];
                    int MetaLength = ArraySequence[Position + 1];
                    int MetaData = Position + 2;
                    Position = MetaData + MetaLength;
                    if (Position > ArraySequence.Length)
                    {
                        break;
                    }

                    if (MetaType == EndMeta)
                    {
                        ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.End, 0, 0, 0));
                        break;
                    }

                    if (MetaType == TempoMeta && MetaLength == 3)
                    {
                        int Tempo = (ArraySequence[MetaData] << 16) | (ArraySequence[MetaData + 1] << 8) | ArraySequence[MetaData + 2];
                        ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.Tempo, 0, Tempo, 0));
                    }

                    if (!ReadDelta(ArraySequence, ref Position, ref Tick))
                    {
                        break;
                    }

                    continue;
                }

                DarkCloudSequenceEvent.EventKinds Kind;
                int DataCount;
                if (!GetChannelMessage(Status, out Kind, out DataCount) || Position + DataCount > ArraySequence.Length)
                {
                    break;
                }

                int Data1 = ArraySequence[Position] & DataMask;
                int Data2 = 0;
                if (DataCount == 2)
                {
                    Data2 = ArraySequence[Position + 1] & DataMask;
                }

                bool IsSameTick = (ArraySequence[Position + DataCount - 1] & DataFlag) != 0;
                Position += DataCount;
                ListEvent.Add(new DarkCloudSequenceEvent(Tick, Kind, Status & 0x0F, Data1, Data2));

                if (!IsSameTick && !ReadDelta(ArraySequence, ref Position, ref Tick))
                {
                    break;
                }
            }

            return ListEvent;
        }

        /// <summary>
        /// The kind of a channel message's status byte and how many data bytes follow it. False for system messages, which sequences do not hold.
        /// </summary>
        private static bool GetChannelMessage(int Status, out DarkCloudSequenceEvent.EventKinds Kind, out int DataCount)
        {
            Kind = DarkCloudSequenceEvent.EventKinds.End;
            DataCount = 2;

            switch (Status & 0xF0)
            {
                case 0x80:
                    Kind = DarkCloudSequenceEvent.EventKinds.NoteOff;
                    DataCount = 1;
                    return true;

                case 0x90:
                    Kind = DarkCloudSequenceEvent.EventKinds.NoteOn;
                    return true;

                case 0xA0:
                    Kind = DarkCloudSequenceEvent.EventKinds.KeyPressure;
                    return true;

                case 0xB0:
                    Kind = DarkCloudSequenceEvent.EventKinds.Controller;
                    return true;

                case 0xC0:
                    Kind = DarkCloudSequenceEvent.EventKinds.Program;
                    DataCount = 1;
                    return true;

                case 0xD0:
                    Kind = DarkCloudSequenceEvent.EventKinds.ChannelPressure;
                    DataCount = 1;
                    return true;

                case 0xE0:
                    Kind = DarkCloudSequenceEvent.EventKinds.PitchBend;
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Reads a variable-length delta time and adds it to Tick. False when the data ends first.
        /// </summary>
        private static bool ReadDelta(byte[] ArraySequence, ref int Position, ref int Tick)
        {
            int Delta = 0;
            while (Position < ArraySequence.Length)
            {
                int Value = ArraySequence[Position];
                ++Position;
                Delta = (Delta << 7) | (Value & DataMask);
                if ((Value & DataFlag) == 0)
                {
                    Tick += Delta;
                    return true;
                }
            }

            return false;
        }
    }
}
