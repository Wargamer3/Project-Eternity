using System;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the thirteen files of the save menu (SAVEDATA_INFO): how long the game was played, how far its story went and where the party is. The files live in
    /// User data/Saves/Bright Sky 2: the header, then the game as the screen writes it.
    /// </summary>
    public class BrightSky2SaveFile
    {
        private const string DirectoryPath = "User data/Saves/Bright Sky 2";
        private const string Signature = "Bright Sky 2 Save";
        private const int Format = 17;
        public const int FileCount = 13;
        public const int NoSlot = -1;
        private const string FileNameStart = "File ";
        private const string FileExtension = ".bin";
        private const string UnfinishedExtension = ".tmp";

        /// <summary>
        /// The longest time the menu shows, 999:59.
        /// </summary>
        private const int MaximumMinutes = 999 * 60 + 59;

        /// <summary>
        /// The chapters by their number in the menu's messages, and the game_progress of the last one.
        /// </summary>
        private const int FirstChapterMessage = 3199;
        private const int FirstChapterProgress = 2;
        private const int SecondChapterProgress = 4;
        private const int LastChapterProgress = 100;
        private const int LastChapter = 11;

        /// <summary>
        /// Where the files are; a test may point it elsewhere.
        /// </summary>
        public static string FolderPath = ContentPaths.GetUserPath(DirectoryPath);

        public readonly int Slot;
        public readonly bool IsPresent;
        public readonly double PlaySeconds;
        public readonly int GameProgress;
        public readonly string PlaceName;
        public readonly DateTime WriteTime;

        public BrightSky2SaveFile(int Slot)
            : this(Slot, false, 0, 0, string.Empty, DateTime.MinValue)
        {
        }

        public BrightSky2SaveFile(int Slot, bool IsPresent, double PlaySeconds, int GameProgress, string PlaceName, DateTime WriteTime)
        {
            this.Slot = Slot;
            this.IsPresent = IsPresent;
            this.PlaySeconds = PlaySeconds;
            this.GameProgress = GameProgress;
            this.PlaceName = PlaceName;
            this.WriteTime = WriteTime;
        }

        /// <summary>
        /// The message of the chapter the story is in.
        /// </summary>
        public int GetChapterMessage()
        {
            int Chapter = 0;
            if (GameProgress == LastChapterProgress)
            {
                Chapter = LastChapter;
            }
            else if (GameProgress >= SecondChapterProgress)
            {
                Chapter = GameProgress - FirstChapterProgress;
            }
            else if (GameProgress >= FirstChapterProgress)
            {
                Chapter = 1;
            }

            return FirstChapterMessage + Chapter;
        }

        /// <summary>
        /// omake_flag: the title's Spheda course opens with a save that is past the seventh chapter.
        /// </summary>
        public static bool IsTourOpen(BrightSky2SaveFile[] ArrayFile)
        {
            foreach (BrightSky2SaveFile ActiveFile in ArrayFile)
            {
                if (ActiveFile.IsPresent && ActiveFile.GameProgress == LastChapterProgress)
                {
                    return true;
                }
            }

            return false;
        }

        public string GetTimeText()
        {
            int Minutes = Math.Min(MaximumMinutes, (int)(PlaySeconds / 60));
            return (Minutes / 60) + ":" + (Minutes % 60).ToString("00");
        }

        private static string GetFilePath(int Slot)
        {
            return Path.Combine(FolderPath, FileNameStart + (Slot + 1) + FileExtension);
        }

        /// <summary>
        /// Writes the file whole under another name first: a save cut short leaves the one before it.
        /// </summary>
        public bool Write(byte[] ArrayGameData)
        {
            string FilePath = GetFilePath(Slot);
            string UnfinishedPath = Path.ChangeExtension(FilePath, UnfinishedExtension);
            try
            {
                Directory.CreateDirectory(FolderPath);
                FileStream FS = new FileStream(UnfinishedPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS);
                BW.Write(Signature);
                BW.Write(Format);
                BW.Write(PlaySeconds);
                BW.Write(GameProgress);
                BW.Write(PlaceName);
                BW.Write(ArrayGameData.Length);
                BW.Write(ArrayGameData);
                BW.Close();
                FS.Close();
                SavedFile.Replace(UnfinishedPath, FilePath);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// The game a file keeps, or null when it cannot be read.
        /// </summary>
        public static byte[] ReadGameData(int Slot)
        {
            byte[] ArrayGameData;
            ReadFile(Slot, out ArrayGameData);
            return ArrayGameData;
        }

        /// <summary>
        /// A file of another kind or format reads as an unused one.
        /// </summary>
        private static BrightSky2SaveFile ReadFile(int Slot, out byte[] ArrayGameData)
        {
            ArrayGameData = null;
            string FilePath = GetFilePath(Slot);
            if (!File.Exists(FilePath))
            {
                return new BrightSky2SaveFile(Slot);
            }

            try
            {
                BinaryReader BR = new BinaryReader(new MemoryStream(File.ReadAllBytes(FilePath)));
                if (BR.ReadString() != Signature || BR.ReadInt32() != Format)
                {
                    return new BrightSky2SaveFile(Slot);
                }

                double PlaySeconds = BR.ReadDouble();
                int GameProgress = BR.ReadInt32();
                string PlaceName = BR.ReadString();
                int DataLength = BR.ReadInt32();
                byte[] ArrayData = BR.ReadBytes(DataLength);
                if (ArrayData.Length != DataLength)
                {
                    return new BrightSky2SaveFile(Slot);
                }

                ArrayGameData = ArrayData;
                return new BrightSky2SaveFile(Slot, true, PlaySeconds, GameProgress, PlaceName, File.GetLastWriteTime(FilePath));
            }
            catch (IOException)
            {
                return new BrightSky2SaveFile(Slot);
            }
            catch (UnauthorizedAccessException)
            {
                return new BrightSky2SaveFile(Slot);
            }
        }

        public static BrightSky2SaveFile[] ReadAll()
        {
            BrightSky2SaveFile[] ArrayFile = new BrightSky2SaveFile[FileCount];
            for (int S = 0; S < FileCount; ++S)
            {
                byte[] ArrayGameData;
                ArrayFile[S] = ReadFile(S, out ArrayGameData);
            }

            return ArrayFile;
        }

        /// <summary>
        /// The file last written, or NoSlot without any.
        /// </summary>
        public static int GetNewestSlot(BrightSky2SaveFile[] ArrayFile)
        {
            int NewestSlot = NoSlot;
            foreach (BrightSky2SaveFile ActiveFile in ArrayFile)
            {
                if (ActiveFile.IsPresent && (NewestSlot == NoSlot || ActiveFile.WriteTime > ArrayFile[NewestSlot].WriteTime))
                {
                    NewestSlot = ActiveFile.Slot;
                }
            }

            return NewestSlot;
        }
    }
}
