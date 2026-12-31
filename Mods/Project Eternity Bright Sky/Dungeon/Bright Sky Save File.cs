using System;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the twelve save files (darkcloud0 to darkcloud11 on the memory card) as its board shows it (SAVEDATA_INFO, GetSaveFileInfoFromMc):
    /// whether it holds a save, the leader's name, the play time in frames, the party's size, the map the game resumes on (the game's map_no,
    /// from 0) and the times the dungeons were entered. The files live in User data/Saves/Bright Sky; the header comes first, then the game (BrightSkySaveData),
    /// and the number of the file last saved or loaded (config[17]) is kept beside them.
    /// </summary>
    public class BrightSkySaveFile
    {
        public const string DirectoryPath = "User data/Saves/Bright Sky";
        public const string Signature = "Bright Sky Save";
        public const int Format = 8;
        public const int FileCount = 12;

        /// <summary>
        /// The place of the file the game writes by itself, on each floor and in each town: after the player's own, which it never touches. Only
        /// Continue shows it.
        /// </summary>
        public const int AutoSlot = FileCount;
        private const string AutoFileName = "Auto.bin";

        /// <summary>
        /// The play time the board shows at most, 99:59:59 in frames, from 100 hours on.
        /// </summary>
        public const int PlayTimeLimit = 21600000;
        public const int PlayTimeShownLimit = 21599940;
        public const int DungeonCountLimit = 9999;
        private const string FileNameStart = "File ";
        private const string FileExtension = ".bin";
        private const string LastFileName = "Last File.txt";
        private const string GameClearFileName = "Game Clear.txt";
        private const string GameClearText = "1";

        /// <summary>
        /// Where the files are: User data/Saves/Bright Sky under the game's folder; a test may point it elsewhere.
        /// </summary>
        public static string FolderPath;

        public readonly int Slot;
        public readonly bool IsPresent;
        public readonly string LeaderName;
        public readonly int PlayFrames;
        public readonly int PartySize;
        public readonly int MapNumber;
        public readonly int DungeonCount;

        static BrightSkySaveFile()
        {
            FolderPath = ContentPaths.GetUserPath(DirectoryPath);
        }

        public BrightSkySaveFile(int Slot)
            : this(Slot, false, string.Empty, 0, 0, 0, 0)
        {
        }

        public BrightSkySaveFile(int Slot, bool IsPresent, string LeaderName, int PlayFrames, int PartySize, int MapNumber, int DungeonCount)
        {
            this.Slot = Slot;
            this.IsPresent = IsPresent;
            this.LeaderName = LeaderName;
            this.PlayFrames = PlayFrames;
            this.PartySize = PartySize;
            this.MapNumber = MapNumber;
            this.DungeonCount = DungeonCount;
        }

        public static string GetFolder()
        {
            return FolderPath;
        }

        public static string GetFilePath(int Slot)
        {
            if (Slot == AutoSlot)
            {
                return Path.Combine(GetFolder(), AutoFileName);
            }

            return Path.Combine(GetFolder(), FileNameStart + (Slot + 1) + FileExtension);
        }

        /// <summary>
        /// The header: signature, format, then the board's values.
        /// </summary>
        public void WriteHeader(BinaryWriter BW)
        {
            BW.Write(Signature);
            BW.Write(Format);
            BW.Write(LeaderName);
            BW.Write(PlayFrames);
            BW.Write(PartySize);
            BW.Write(MapNumber);
            BW.Write(DungeonCount);
        }

        /// <summary>
        /// The slot's header; an empty slot, or a file of another kind or format, reads as no save (the game shows those as NEW FILE).
        /// </summary>
        public static BrightSkySaveFile ReadHeader(BinaryReader BR, int Slot)
        {
            if (BR.ReadString() != Signature || BR.ReadInt32() != Format)
            {
                return new BrightSkySaveFile(Slot);
            }

            string LeaderName = BR.ReadString();
            int PlayFrames = BR.ReadInt32();
            int PartySize = BR.ReadInt32();
            int MapNumber = BR.ReadInt32();
            int DungeonCount = BR.ReadInt32();
            return new BrightSkySaveFile(Slot, true, LeaderName, PlayFrames, PartySize, MapNumber, DungeonCount);
        }

        /// <summary>
        /// GET_ALL_SAVE_FILE_INFO: the twelve slots' headers.
        /// </summary>
        public static BrightSkySaveFile[] ReadAll()
        {
            BrightSkySaveFile[] ArrayFile = new BrightSkySaveFile[FileCount];
            for (int S = 0; S < FileCount; ++S)
            {
                ArrayFile[S] = ReadInfo(S);
            }

            return ArrayFile;
        }

        /// <summary>
        /// The files Continue shows: the twelve, then the game's own once there is one.
        /// </summary>
        public static BrightSkySaveFile[] ReadAllToLoad()
        {
            BrightSkySaveFile[] ArrayFile = ReadAll();
            BrightSkySaveFile AutoFile = ReadInfo(AutoSlot);
            if (!AutoFile.IsPresent)
            {
                return ArrayFile;
            }

            BrightSkySaveFile[] ArrayFileToLoad = new BrightSkySaveFile[FileCount + 1];
            Array.Copy(ArrayFile, ArrayFileToLoad, FileCount);
            ArrayFileToLoad[AutoSlot] = AutoFile;
            return ArrayFileToLoad;
        }

        /// <summary>
        /// The file Continue starts on: the one written last between the player's last and the game's own.
        /// </summary>
        public static int ReadLastSlotToLoad()
        {
            int LastSlot = ReadLastSlot();
            string AutoPath = GetFilePath(AutoSlot);
            string LastPath = GetFilePath(LastSlot);
            if (File.Exists(AutoPath) && (!File.Exists(LastPath) || File.GetLastWriteTimeUtc(AutoPath) > File.GetLastWriteTimeUtc(LastPath)))
            {
                return AutoSlot;
            }

            return LastSlot;
        }

        public static BrightSkySaveFile ReadInfo(int Slot)
        {
            string FilePath = GetFilePath(Slot);
            if (!File.Exists(FilePath))
            {
                return new BrightSkySaveFile(Slot);
            }

            try
            {
                FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS);
                BrightSkySaveFile Info = ReadHeader(BR, Slot);
                BR.Close();
                FS.Close();
                return Info;
            }
            catch (IOException)
            {
                return new BrightSkySaveFile(Slot);
            }
            catch (UnauthorizedAccessException)
            {
                return new BrightSkySaveFile(Slot);
            }
        }

        /// <summary>
        /// InitExistData: whether any slot holds a save.
        /// </summary>
        public static bool HasAnySave()
        {
            foreach (BrightSkySaveFile ActiveFile in ReadAllToLoad())
            {
                if (ActiveFile.IsPresent)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// config[17]: the slot last saved or loaded, 0 when none.
        /// </summary>
        public static int ReadLastSlot()
        {
            string FilePath = Path.Combine(GetFolder(), LastFileName);
            int Slot;
            if (File.Exists(FilePath) && int.TryParse(File.ReadAllText(FilePath).Trim(), out Slot) && Slot >= 0 && Slot < FileCount)
            {
                return Slot;
            }

            return 0;
        }

        public static void WriteLastSlot(int Slot)
        {
            Directory.CreateDirectory(GetFolder());
            File.WriteAllText(Path.Combine(GetFolder(), LastFileName), Slot.ToString());
        }

        /// <summary>
        /// config[14], the clear word of the card's system config (GameClearWord): whether the game was ever cleared, for every file; the
        /// ending's save writes it alone, and every save writes it again.
        /// </summary>
        public static bool ReadGameClear()
        {
            string FilePath = Path.Combine(GetFolder(), GameClearFileName);
            return File.Exists(FilePath) && File.ReadAllText(FilePath).Trim() == GameClearText;
        }

        public static void WriteGameClear(bool IsCleared)
        {
            Directory.CreateDirectory(GetFolder());
            string ClearText = "0";
            if (IsCleared)
            {
                ClearText = GameClearText;
            }

            File.WriteAllText(Path.Combine(GetFolder(), GameClearFileName), ClearText);
        }

        /// <summary>
        /// The play time as the board shows it: hours, minutes and seconds, 99:59:59 at most.
        /// </summary>
        public static void GetPlayTime(int Frames, out int Hours, out int Minutes, out int Seconds)
        {
            if (Frames >= PlayTimeLimit)
            {
                Frames = PlayTimeShownLimit;
            }

            int TotalSeconds = Frames / 60;
            Hours = TotalSeconds / 3600;
            Minutes = (TotalSeconds / 60 - Hours * 60) % 60;
            Seconds = TotalSeconds % 60;
        }
    }
}
