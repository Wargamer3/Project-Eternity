using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public sealed class RseStoryBank
    {
        private const uint ImageBase = 0x82000000;
        private const uint SoundNameTable = 0x8283b6d8;
        private const uint SoundScheduleTable = 0x8283b838;
        private const uint SoundFadeTable = 0x8283b998;
        private const uint EnglishDialogueTable = 0x8284d788;
        private const uint SharedVoiceTable = 0x8283bb98;
        private const int SharedVoiceLength = 6;
        private const int ContinuedSceneNumber = 49;
        private const int FirstContinuationSceneNumber = 83;
        private const int LastContinuationSceneNumber = 87;
        private readonly byte[] ArrayImageByte;

        public RseStoryBank(string MappedImagePath)
        {
            ArrayImageByte = File.ReadAllBytes(MappedImagePath);
        }

        public SceneDialogue ReadDialogue(int SceneNumber, int MessageNumber, int Frame, string VoiceDirectory, string PortraitDirectory)
        {
            uint TextBank = ReadPointer(EnglishDialogueTable, SceneNumber - 1);
            uint Address = ReadPointer(TextBank, MessageNumber - 1);
            string Message = ReadString(Address);
            if (Message == null)
            {
                return null;
            }

            SceneDialogue Dialogue = new SceneDialogue { Frame = Frame, ConfirmSoundPath = "SFX/Sorcerer Street/Menu/Menu Confirm.wav", ConfirmSoundVolume = 0.75f };
            Dialogue.BoxAnimationPath = "Animations/Sorcerer Street/Cutscenes/Dialog Box.pea";
            Dialogue.RevealFramesPerCharacter = 2;
            Dialogue.OpeningDelay = 11;
            string[] ArrayPage = Message.Split("^P", StringSplitOptions.None);
            string Speaker = "";
            string PortraitId = "";
            string ExpressionId = "";
            for (int P = 0; P < ArrayPage.Length; P++)
            {
                string Page = ArrayPage[P];
                int TextStart = Page.IndexOf("^M", StringComparison.Ordinal);
                if (TextStart < 0)
                {
                    continue;
                }

                int SpeakerStart = Page.IndexOf("^C", StringComparison.Ordinal);
                if (SpeakerStart >= 0)
                {
                    Speaker = Page.Substring(SpeakerStart + 2, TextStart - SpeakerStart - 2);
                }

                PortraitId = ReadTag(Page, "^B", PortraitId);
                ExpressionId = ReadTag(Page, "^F", ExpressionId);
                string VoicePath = GetWavePath(VoiceDirectory, GetVoiceStem(SceneNumber, MessageNumber, P + 1));

                SceneDialoguePage DialoguePage = new SceneDialoguePage
                {
                    Text = Page.Substring(TextStart + 2).Replace("^E", string.Empty, StringComparison.Ordinal).TrimEnd(),
                    Speaker = Speaker,
                    VoicePath = VoicePath,
                    VoiceDelay = 20,
                    VoiceVolume = 0.75f
                };
                if (PortraitId == "99" || Speaker == "$P")
                {
                    DialoguePage.SpeakerSource = SceneDialoguePage.SpeakerSources.StoryPlayer;
                }

                string PortraitPath = Path.Combine(PortraitDirectory, PortraitId + "_" + ExpressionId + ".pea");
                if (File.Exists(PortraitPath))
                {
                    DialoguePage.PortraitAnimationPath = PortraitPath;
                }

                Dialogue.ListPage.Add(DialoguePage);
            }

            return Dialogue;
        }

        /// <summary>
        /// The voice file of a dialogue page. Some scenes repeat the lines of another one and share its voices.
        /// </summary>
        public string GetVoiceStem(int SceneNumber, int MessageNumber, int PageNumber)
        {
            int VoiceOffset = Convert.ToInt32(SharedVoiceTable - ImageBase);
            while (ArrayImageByte[VoiceOffset] != 0)
            {
                if (ArrayImageByte[VoiceOffset] == SceneNumber && ArrayImageByte[VoiceOffset + 1] == MessageNumber && ArrayImageByte[VoiceOffset + 2] == PageNumber)
                {
                    return FormattableString.Invariant($"ev{ArrayImageByte[VoiceOffset + 3]:D2}s{ArrayImageByte[VoiceOffset + 4]:D2}m{ArrayImageByte[VoiceOffset + 5]:D2}");
                }

                VoiceOffset += SharedVoiceLength;
            }

            return FormattableString.Invariant($"ev{SceneNumber:D2}s{MessageNumber:D2}m{PageNumber:D2}");
        }

        public static string GetStoryAudioDirectory()
        {
            return Path.GetFullPath(Path.Combine("Content", "Scenes", "Sorcerer Street", "Audio"));
        }

        public string LoadAudio(CinematicScene Scene, int SceneNumber, string AudioDirectory)
        {
            uint SoundNames = ReadPointer(SoundNameTable, GetSoundBankSceneNumber(SceneNumber) - 1);
            uint SoundSchedule = ReadPointer(SoundScheduleTable, SceneNumber - 1);
            if (SoundNames == 0 && SoundSchedule == 0)
            {
                return string.Empty;
            }

            int FirstSoundSlot = GetFirstSoundSlot(SceneNumber);
            int EndSoundSlot = GetEndSoundSlot(SceneNumber, FirstSoundSlot);
            int PreviousSoundFrame = -1;
            for (int S = FirstSoundSlot; S < EndSoundSlot; S++)
            {
                uint Schedule = ReadPointer(SoundSchedule, S);
                string SoundName = ReadString(ReadPointer(SoundNames, S));
                if (SoundName == null)
                {
                    return "Invalid mapped sound table for scene " + SceneNumber;
                }

                string SoundPath = GetWavePath(AudioDirectory, Path.GetFileNameWithoutExtension(SoundName));
                if (!File.Exists(SoundPath))
                {
                    return "Missing sound " + Path.GetFileName(SoundPath);
                }

                int SoundFrame = Math.Max(Convert.ToInt32(Schedule >> 16), PreviousSoundFrame + 1);
                PreviousSoundFrame = SoundFrame;
                SceneAudio Sound = new SceneAudio
                {
                    Frame = SoundFrame,
                    InstanceName = "Story sound " + S.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Volume = (Schedule & 0xffff) / 100f,
                    SoundPath = SoundPath,
                    Loop = HasLoopPoints(SoundPath)
                };
                if (Path.GetFileName(SoundPath).StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                {
                    Sound.Operation = SceneAudio.Operations.StartMusic;
                }

                Scene.ListAudio.Add(Sound);
            }
            uint FadeSchedule = ReadPointer(SoundFadeTable, SceneNumber - 1);
            int PreviousFadeFrame = -1;
            if (FadeSchedule != 0)
            {
                for (int S = 0; ; S++)
                {
                    uint Record = ReadPointer(FadeSchedule, S);
                    int Slot = Convert.ToInt32(Record >> 16);
                    if (Slot >= 0x8000)
                    {
                        break;
                    }
                    if (Slot >= EndSoundSlot)
                    {
                        return "Invalid mapped fade slot " + Slot;
                    }
                    int FadeFrame = Math.Max(Convert.ToInt32(Record & 0xffff), PreviousFadeFrame + 1);
                    PreviousFadeFrame = FadeFrame;
                    Scene.ListAudio.Add(new SceneAudio
                    {
                        Frame = FadeFrame,
                        InstanceName = "Story sound " + Slot.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Operation = SceneAudio.Operations.StopSound,
                        Duration = 30,
                        Volume = 0
                    });
                }
            }
            return string.Empty;
        }

        public static int GetSoundBankSceneNumber(int SceneNumber)
        {
            if (SceneNumber >= FirstContinuationSceneNumber && SceneNumber <= LastContinuationSceneNumber)
            {
                return ContinuedSceneNumber;
            }

            return SceneNumber;
        }

        public int GetFirstSoundSlot(int SceneNumber)
        {
            if (SceneNumber < FirstContinuationSceneNumber || SceneNumber > LastContinuationSceneNumber)
            {
                return 0;
            }

            int FirstSoundSlot = GetEndSoundSlot(ContinuedSceneNumber, 0);
            for (int P = FirstContinuationSceneNumber; P < SceneNumber; P++)
            {
                FirstSoundSlot = GetEndSoundSlot(P, FirstSoundSlot);
            }

            return FirstSoundSlot;
        }

        public int GetEndSoundSlot(int SceneNumber, int FirstSoundSlot)
        {
            uint SoundSchedule = ReadPointer(SoundScheduleTable, SceneNumber - 1);
            if (SoundSchedule == 0)
            {
                return FirstSoundSlot;
            }

            int EndSoundSlot = FirstSoundSlot;
            while ((ReadPointer(SoundSchedule, EndSoundSlot) >> 16) < 0x8000)
            {
                EndSoundSlot++;
            }

            return EndSoundSlot;
        }

        private string ReadString(uint Address)
        {
            if (Address < ImageBase || Address - ImageBase >= ArrayImageByte.Length)
            {
                return null;
            }

            int Start = Convert.ToInt32(Address - ImageBase);
            int End = Array.IndexOf(ArrayImageByte, Convert.ToByte(0), Start);
            if (End < 0)
            {
                return null;
            }

            return Encoding.Latin1.GetString(ArrayImageByte, Start, End - Start);
        }

        private static bool HasLoopPoints(string SoundPath)
        {
            using (BinaryReader WaveReader = new BinaryReader(File.OpenRead(SoundPath)))
            {
                WaveReader.BaseStream.Position = 12;
                while (WaveReader.BaseStream.Position + 8 <= WaveReader.BaseStream.Length)
                {
                    string ChunkName = Encoding.ASCII.GetString(WaveReader.ReadBytes(4));
                    uint ChunkSize = WaveReader.ReadUInt32();
                    if (ChunkName == "smpl")
                    {
                        WaveReader.BaseStream.Position += 28;
                        return WaveReader.ReadUInt32() > 0;
                    }

                    WaveReader.BaseStream.Position += ChunkSize + (ChunkSize & 1);
                }
            }

            return false;
        }

        private static string GetWavePath(string AudioDirectory, string SoundName)
        {
            string PlainPath = Path.Combine(AudioDirectory, SoundName + ".wav");
            if (File.Exists(PlainPath))
            {
                return PlainPath;
            }

            return Path.Combine(AudioDirectory, SoundName + " [1].wav");
        }

        private uint ReadPointer(uint Address, int Index)
        {
            if (Address < ImageBase || Index < 0)
            {
                return 0;
            }

            long Offset = Convert.ToInt64(Address - ImageBase) + sizeof(uint) * Convert.ToInt64(Index);
            if (Offset > ArrayImageByte.Length - sizeof(uint))
            {
                return 0;
            }

            return BinaryPrimitives.ReadUInt32BigEndian(ArrayImageByte.AsSpan(Convert.ToInt32(Offset), sizeof(uint)));
        }

        private static string ReadTag(string Page, string Tag, string PreviousValue)
        {
            int Start = Page.IndexOf(Tag, StringComparison.Ordinal);
            if (Start < 0)
            {
                return PreviousValue;
            }

            Start += Tag.Length;
            int End = Page.IndexOf('^', Start);
            return Page.Substring(Start, End - Start);
        }
    }
}
