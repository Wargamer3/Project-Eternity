using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the title's extras keep (CSubGameSaveData): the records of Spheda's nine holes and the fish of the Free Race. Like the game, which keeps them apart
    /// from the saves, they have their own file, beside those of the saves.
    /// </summary>
    public class BrightSky2Extras
    {
        private const string FileName = "Extras.bin";
        private const string UnfinishedExtension = ".tmp";
        private const string Signature = "Bright Sky 2 Extras";
        private const int Format = 2;

        public readonly SphedaRecords Records;
        public readonly DarkCloud2RaceRoster Roster;

        public BrightSky2Extras()
        {
            Records = new SphedaRecords();
            Roster = new DarkCloud2RaceRoster();
        }

        private static string GetFilePath()
        {
            return Path.Combine(BrightSky2SaveFile.FolderPath, FileName);
        }

        /// <summary>
        /// The extras kept, or empty ones without a file that can be read.
        /// </summary>
        public static BrightSky2Extras Read()
        {
            string FilePath = GetFilePath();
            if (!File.Exists(FilePath))
            {
                return new BrightSky2Extras();
            }

            try
            {
                BinaryReader BR = new BinaryReader(new MemoryStream(File.ReadAllBytes(FilePath)));
                if (BR.ReadString() != Signature || BR.ReadInt32() != Format)
                {
                    return new BrightSky2Extras();
                }

                BrightSky2Extras ReadExtras = new BrightSky2Extras();
                ReadExtras.Records.Load(BR);
                ReadExtras.Roster.Load(BR);
                return ReadExtras;
            }
            catch (IOException)
            {
                return new BrightSky2Extras();
            }
            catch (UnauthorizedAccessException)
            {
                return new BrightSky2Extras();
            }
        }

        /// <summary>
        /// Writes the file whole under another name first, as a save is.
        /// </summary>
        public bool Write()
        {
            string FilePath = GetFilePath();
            string UnfinishedPath = Path.ChangeExtension(FilePath, UnfinishedExtension);
            try
            {
                Directory.CreateDirectory(BrightSky2SaveFile.FolderPath);
                FileStream FS = new FileStream(UnfinishedPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS);
                BW.Write(Signature);
                BW.Write(Format);
                Records.Save(BW);
                Roster.Save(BW);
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
    }
}
