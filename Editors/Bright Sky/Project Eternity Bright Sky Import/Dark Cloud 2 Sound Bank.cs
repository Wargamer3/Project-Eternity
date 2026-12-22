using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A Dark Cloud 2 sound bank (snd2/*/*.snd): a pack of the bank's instruments (.hd and .bd), its sound table (.cfg), its default volumes (.vol)
    /// and the one-shot sequences some entries play (.mid). Each entry of the table that sounds is written as a WAV file at its default volume:
    /// a KeyOn entry as the sample of its program and key at full velocity, a sequence entry (sndCSeSeq) rendered with the bank.
    /// LoadSeInfoTxt fills one entry for each line that starts with a digit, in order, and reads the trigger (column 4): "KeyOn" or anything
    /// without a dot plays the program (column 5) and key (column 6), the name of a .mid or a .sq (the music's and the ambience's, SQ_Play) of
    /// the bank plays that sequence, a .sq with the reverb the bank's .vol sets (its REVERB line), any other file name plays nothing. LoadVolInfoTxt gives entries their default volume, 64 for the ones it does not list.
    /// A KeyOn entry whose sample loops is never keyed off: its envelope (ADSR) decides whether it dies away, so it is played through the synth
    /// and kept as that render when it falls silent, or kept as its looping sample when it holds (a loop the game stops itself).
    /// </summary>
    public class DarkCloud2SoundBank
    {
        private const string KeyOnTrigger = "KeyOn";
        private const string EndLine = "END";
        private const int TriggerColumn = 4;
        private const int ProgramColumn = 5;
        private const int KeyColumn = 6;
        private const int DefaultVolume = 64;
        private const int FullVolume = 127;
        private const string ReverbLine = "REVERB";
        private const string MusicSequenceExtension = ".sq";
        private const int ProgramMask = 0x7F;

        /// <summary>
        /// sndCSeSeq steps its sequences at division x 225 / 60 ticks a second whatever their tempo, a quarter note of 266667 microseconds.
        /// </summary>
        private const int SequenceTempo = 266667;

        /// <summary>
        /// The tracks start at full volume (sndCSeSeq's vol 127), where the renderer starts its channels at 100.
        /// </summary>
        private const int SequenceChannelCount = 16;
        private const int VolumeController = 7;
        private const int PanController = 10;
        private const int ExpressionController = 11;

        /// <summary>
        /// Controller 110 marks the loop (0 its start, 127 the jump back), which the renderer reads as controller 99 set to 0 and 1.
        /// </summary>
        private const int SequenceLoopController = 110;
        private const int SequenceLoopEnd = 127;
        private const int RendererLoopController = 99;
        private const int RendererLoopEnd = 1;
        private const int StereoChannels = 2;

        /// <summary>
        /// The renderer keeps playing a held voice for 10 seconds after the sequence ends; a render that long never fell silent.
        /// </summary>
        private const int HeldRenderFrames = DarkCloudSequenceRenderer.OutputRate * 10;

        /// <summary>
        /// The renderer shares a centred voice between both sides at constant power; a mono sample plays at its full level on both.
        /// </summary>
        private static readonly float CentreCompensation = (float)Math.Sqrt(2.0);

        private readonly byte[] ArrayPack;
        private readonly string BankName;
        private readonly DarkCloudSoundBank Bank;
        private readonly Dictionary<string, byte[]> DicSequenceByName;
        private DarkCloudReverb MusicReverb;

        public DarkCloud2SoundBank(byte[] ArrayPack, string BankName)
        {
            this.ArrayPack = ArrayPack;
            this.BankName = BankName;
            DicSequenceByName = new Dictionary<string, byte[]>();
            Bank = null;
            MusicReverb = null;

            byte[] ArrayHeader = DarkCloudPack.GetMember(ArrayPack, BankName + ".hd");
            byte[] ArraySampleData = DarkCloudPack.GetMember(ArrayPack, BankName + ".bd");
            if (ArrayHeader != null && ArraySampleData != null)
            {
                Bank = new DarkCloudSoundBank(ArrayHeader, ArraySampleData);
            }

            foreach (string MemberName in DarkCloudPack.GetMemberNames(ArrayPack))
            {
                bool IsSequence = MemberName.EndsWith(".mid", StringComparison.OrdinalIgnoreCase)
                    || MemberName.EndsWith(MusicSequenceExtension, StringComparison.OrdinalIgnoreCase);
                if (IsSequence && !DicSequenceByName.ContainsKey(MemberName.ToLowerInvariant()))
                {
                    DicSequenceByName.Add(MemberName.ToLowerInvariant(), DarkCloudPack.GetMember(ArrayPack, MemberName));
                }
            }
        }

        /// <summary>
        /// Writes every entry that sounds as TargetFolder/se<n>.wav and returns how many were written.
        /// </summary>
        public int Export(string TargetFolder, Encoding ShiftJis)
        {
            byte[] ArrayTable = DarkCloudPack.GetMember(ArrayPack, BankName + ".cfg");
            if (Bank == null || !Bank.IsValid || ArrayTable == null)
            {
                return 0;
            }

            List<string[]> ListEntry = ReadTable(ShiftJis.GetString(ArrayTable));
            Dictionary<int, int> DicVolumeByEntry = new Dictionary<int, int>();
            byte[] ArrayVolume = DarkCloudPack.GetMember(ArrayPack, BankName + ".vol");
            if (ArrayVolume != null)
            {
                ReadVolumes(Encoding.ASCII.GetString(ArrayVolume), DicVolumeByEntry);
            }

            Directory.CreateDirectory(TargetFolder);
            int SoundCount = 0;
            for (int E = 0; E < ListEntry.Count; ++E)
            {
                int Volume = DefaultVolume;
                if (DicVolumeByEntry.ContainsKey(E))
                {
                    Volume = DicVolumeByEntry[E];
                }

                byte[] ArrayWave = GetEntryWave(ListEntry[E], Volume);
                if (ArrayWave != null)
                {
                    File.WriteAllBytes(Path.Combine(TargetFolder, "se" + E + ".wav"), ArrayWave);
                    ++SoundCount;
                }
            }

            return SoundCount;
        }

        /// <summary>
        /// The columns of each line that starts with a digit, up to END.
        /// </summary>
        private static List<string[]> ReadTable(string Table)
        {
            List<string[]> ListEntry = new List<string[]>();
            foreach (string Line in Table.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] ArrayColumn = Line.Split(new char[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (ArrayColumn.Length == 0)
                {
                    continue;
                }

                if (ArrayColumn[0] == EndLine)
                {
                    break;
                }

                if (char.IsDigit(ArrayColumn[0][0]))
                {
                    ListEntry.Add(ArrayColumn);
                }
            }

            return ListEntry;
        }

        /// <summary>
        /// LoadVolInfoTxt: each entry's default volume, and the reverb of the port the bank's sequences play on (REVERB, its mode and depth).
        /// </summary>
        private void ReadVolumes(string Volumes, Dictionary<int, int> DicVolumeByEntry)
        {
            foreach (string Line in Volumes.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] ArrayColumn = Line.Split(new char[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (ArrayColumn.Length == 0 || ArrayColumn[0] == EndLine)
                {
                    break;
                }

                int Entry;
                int Volume;
                int ReverbMode;
                int ReverbDepth;
                if (ArrayColumn[0] == ReverbLine && ArrayColumn.Length >= 3 && int.TryParse(ArrayColumn[1], out ReverbMode)
                    && int.TryParse(ArrayColumn[2], out ReverbDepth))
                {
                    MusicReverb = DarkCloudReverb.Create(ReverbMode, ReverbDepth);
                }
                else if (ArrayColumn.Length >= 2 && int.TryParse(ArrayColumn[0], out Entry) && int.TryParse(ArrayColumn[1], out Volume))
                {
                    DicVolumeByEntry[Entry] = Volume;
                }
            }
        }

        /// <summary>
        /// The WAV of an entry, or null for one that plays nothing.
        /// </summary>
        private byte[] GetEntryWave(string[] ArrayColumn, int Volume)
        {
            string Trigger = string.Empty;
            if (ArrayColumn.Length > TriggerColumn)
            {
                Trigger = ArrayColumn[TriggerColumn];
            }

            if (Trigger.EndsWith(MusicSequenceExtension, StringComparison.OrdinalIgnoreCase) && DicSequenceByName.ContainsKey(Trigger.ToLowerInvariant()))
            {
                return GetMusicWave(DicSequenceByName[Trigger.ToLowerInvariant()], Volume);
            }

            if (Trigger != KeyOnTrigger && DicSequenceByName.ContainsKey(Trigger.ToLowerInvariant()))
            {
                return GetSequenceWave(DicSequenceByName[Trigger.ToLowerInvariant()], Volume);
            }

            if (Trigger != KeyOnTrigger && Trigger.Contains("."))
            {
                return null;
            }

            int Program;
            int Key;
            if (ArrayColumn.Length <= KeyColumn || !int.TryParse(ArrayColumn[ProgramColumn], out Program) || !int.TryParse(ArrayColumn[KeyColumn], out Key))
            {
                return null;
            }

            DarkCloudBankNote Note = Bank.GetBankNote(Program & ProgramMask, Key);
            if (Note == null)
            {
                return null;
            }

            if (Note.IsLooping)
            {
                byte[] ArrayEnvelopeWave = GetHeldNoteWave(Program & ProgramMask, Key, Volume);
                if (ArrayEnvelopeWave != null)
                {
                    return ArrayEnvelopeWave;
                }
            }

            int LoopStart;
            short[] ArraySample = Bank.DecodeVag(Note.VagOffset, Note.IsLooping, out LoopStart);
            if (ArraySample == null || ArraySample.Length == 0)
            {
                return null;
            }

            return DarkCloudSoundBank.GetWave(ArraySample, 1, (int)Math.Round(Note.PlaybackRate), Note.Gain * Volume / FullVolume, LoopStart);
        }

        /// <summary>
        /// A key-on that is never keyed off, played through the synth: null when its envelope holds it for good.
        /// </summary>
        private byte[] GetHeldNoteWave(int Program, int Key, int Volume)
        {
            List<DarkCloudSequenceEvent> ListEvent = new List<DarkCloudSequenceEvent>();
            ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.Controller, 0, VolumeController, FullVolume));
            ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.Program, 0, Program, 0));
            ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.NoteOn, 0, Key, FullVolume));
            ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.End, 0, 0, 0));

            int LoopStart;
            DarkCloudSequenceRenderer Renderer = new DarkCloudSequenceRenderer(Bank, new DarkCloudSequence(1, ListEvent));
            short[] ArraySample = Renderer.Render(CentreCompensation * Volume / FullVolume, out LoopStart);
            if (ArraySample.Length == 0 || ArraySample.Length / StereoChannels >= HeldRenderFrames)
            {
                return null;
            }

            return DarkCloudSoundBank.GetWave(ArraySample, StereoChannels, DarkCloudSequenceRenderer.OutputRate, 1f, -1);
        }

        /// <summary>
        /// A .sq of the bank (SQ_Play) at its own tempo, with the bank's reverb.
        /// </summary>
        private byte[] GetMusicWave(byte[] ArraySequence, int Volume)
        {
            List<DarkCloudSequence> ListSequence = DarkCloudSequence.ReadSequences(ArraySequence);
            if (ListSequence.Count == 0)
            {
                return null;
            }

            int LoopStart;
            DarkCloudSequenceRenderer Renderer = new DarkCloudSequenceRenderer(Bank, ListSequence[0], MusicReverb);
            short[] ArraySample = Renderer.Render(Volume / (float)FullVolume, out LoopStart);
            if (ArraySample.Length == 0)
            {
                return null;
            }

            return DarkCloudSoundBank.GetWave(ArraySample, StereoChannels, DarkCloudSequenceRenderer.OutputRate, 1f, LoopStart);
        }

        private byte[] GetSequenceWave(byte[] ArrayMidi, int Volume)
        {
            DarkCloudSequence Sequence = ReadStandardMidi(ArrayMidi);
            if (Sequence == null)
            {
                return null;
            }

            int LoopStart;
            DarkCloudSequenceRenderer Renderer = new DarkCloudSequenceRenderer(Bank, Sequence);
            short[] ArraySample = Renderer.Render(Volume / (float)FullVolume, out LoopStart);
            if (ArraySample.Length == 0)
            {
                return null;
            }

            return DarkCloudSoundBank.GetWave(ArraySample, StereoChannels, DarkCloudSequenceRenderer.OutputRate, 1f, LoopStart);
        }

        /// <summary>
        /// sndCSeSeqData::LoadSMF: the notes, programs, pitch bends, volume, pan and expression of a format 0 standard MIDI file, at
        /// sndCSeSeq's fixed tempo, with every channel starting at full volume and the loop markers the renderer reads. Null when it is not one.
        /// </summary>
        public static DarkCloudSequence ReadStandardMidi(byte[] ArrayMidi)
        {
            if (ArrayMidi == null || ArrayMidi.Length < 22 || Encoding.ASCII.GetString(ArrayMidi, 0, 4) != "MThd")
            {
                return null;
            }

            int HeaderLength = ReadBigEndian(ArrayMidi, 4, 4);
            int Division = ReadBigEndian(ArrayMidi, 12, 2);
            int Position = 8 + HeaderLength;
            if (Position + 8 > ArrayMidi.Length || Encoding.ASCII.GetString(ArrayMidi, Position, 4) != "MTrk" || (Division & 0x8000) != 0)
            {
                return null;
            }

            int TrackEnd = Math.Min(ArrayMidi.Length, Position + 8 + ReadBigEndian(ArrayMidi, Position + 4, 4));
            Position += 8;

            List<DarkCloudSequenceEvent> ListEvent = new List<DarkCloudSequenceEvent>();
            ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.Tempo, 0, SequenceTempo, 0));
            for (int C = 0; C < SequenceChannelCount; ++C)
            {
                ListEvent.Add(new DarkCloudSequenceEvent(0, DarkCloudSequenceEvent.EventKinds.Controller, C, VolumeController, FullVolume));
            }

            int Tick = 0;
            int Status = -1;
            while (Position < TrackEnd)
            {
                Tick += ReadVariableLength(ArrayMidi, ref Position);
                if (Position >= TrackEnd)
                {
                    break;
                }

                if (ArrayMidi[Position] >= 0x80)
                {
                    Status = ArrayMidi[Position];
                    ++Position;
                }

                if (Status == 0xFF)
                {
                    if (Position >= TrackEnd)
                    {
                        break;
                    }

                    int MetaType = ArrayMidi[Position];
                    ++Position;
                    int MetaLength = ReadVariableLength(ArrayMidi, ref Position);
                    Position += MetaLength;
                    Status = -1;
                    if (MetaType == 0x2F)
                    {
                        break;
                    }

                    continue;
                }

                if (Status == 0xF0 || Status == 0xF7)
                {
                    int SystemLength = ReadVariableLength(ArrayMidi, ref Position);
                    Position += SystemLength;
                    Status = -1;
                    continue;
                }

                if (Status < 0x80)
                {
                    return null;
                }

                int Channel = Status & 0x0F;
                int Kind = Status & 0xF0;
                int DataCount = 2;
                if (Kind == 0xC0 || Kind == 0xD0)
                {
                    DataCount = 1;
                }

                if (Position + DataCount > TrackEnd)
                {
                    break;
                }

                int Data1 = ArrayMidi[Position] & 0x7F;
                int Data2 = 0;
                if (DataCount == 2)
                {
                    Data2 = ArrayMidi[Position + 1] & 0x7F;
                }

                Position += DataCount;
                AddEvent(ListEvent, Tick, Kind, Channel, Data1, Data2);
            }

            ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.End, 0, 0, 0));
            return new DarkCloudSequence(Division, ListEvent);
        }

        /// <summary>
        /// The events sndCSeSeqData::LoadSMF keeps.
        /// </summary>
        private static void AddEvent(List<DarkCloudSequenceEvent> ListEvent, int Tick, int Kind, int Channel, int Data1, int Data2)
        {
            switch (Kind)
            {
                case 0x80:
                    ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.NoteOff, Channel, Data1, Data2));
                    break;

                case 0x90:
                    ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.NoteOn, Channel, Data1, Data2));
                    break;

                case 0xC0:
                    ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.Program, Channel, Data1, 0));
                    break;

                case 0xE0:
                    ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.PitchBend, Channel, Data1, Data2));
                    break;

                case 0xB0:
                    if (Data1 == VolumeController || Data1 == PanController || Data1 == ExpressionController)
                    {
                        ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.Controller, Channel, Data1, Data2));
                    }
                    else if (Data1 == SequenceLoopController)
                    {
                        int Marker = 0;
                        if (Data2 == SequenceLoopEnd)
                        {
                            Marker = RendererLoopEnd;
                        }

                        ListEvent.Add(new DarkCloudSequenceEvent(Tick, DarkCloudSequenceEvent.EventKinds.Controller, Channel, RendererLoopController, Marker));
                    }
                    break;
            }
        }

        private static int ReadBigEndian(byte[] ArrayData, int Offset, int Length)
        {
            int Value = 0;
            for (int B = 0; B < Length; ++B)
            {
                Value = (Value << 8) | ArrayData[Offset + B];
            }

            return Value;
        }

        private static int ReadVariableLength(byte[] ArrayData, ref int Position)
        {
            int Value = 0;
            while (Position < ArrayData.Length)
            {
                int Byte = ArrayData[Position];
                ++Position;
                Value = (Value << 7) | (Byte & 0x7F);
                if ((Byte & 0x80) == 0)
                {
                    break;
                }
            }

            return Value;
        }
    }
}
