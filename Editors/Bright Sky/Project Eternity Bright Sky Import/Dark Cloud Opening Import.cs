using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The files of the game's title and opening (opdat, map 400) with the storybook and the name entry before it: the script and the messages as the game
    /// reads them, the pictures its scenes put on the screen or on the faces, and the sounds and music of each of its sound lists.
    /// The models come with the others (DarkCloudAssetCopy) and the characters with the event models (DarkCloudImport).
    /// </summary>
    public class DarkCloudOpeningImport
    {
        private const int FullSoundVolume = 127;

        /// <summary>
        /// The packs whose cfgs name the opening's characters. Its loose character files are read from opdat/chara and opdat/toan.
        /// </summary>
        public static readonly string[] ArrayCharacterPack = { "opdat/dungeon/dungeon.pak", "opdat/norn2/norn2b.pak", "opdat/norn2/ndance.pak", "opdat/norn2/majin.pak",
            "opdat/norn2/majinb.pak", "opdat/norn3/norn3.pak", "opdat/norn4/seirei.pak", "opdat/norn4/seirei2.pak" };

        /// <summary>
        /// Files the opening reads as they are.
        /// </summary>
        private static readonly string[] ArrayDataFile = { OpeningContent.ScriptPath, OpeningContent.MessagePath, "opdat/opinfo.cfg", "opdat/norn.cfg", "opdat/norn2.cfg",
            "opdat/toan.cfg", "opdat/seirei.cfg" };

        /// <summary>
        /// Each picture bank and the prefix of its pictures' files, as two packs hold different pictures of the same name (c01d01an).
        /// </summary>
        private static readonly string[][] ArrayPictureBank =
        {
            new string[] { "opdat/dungeon/dungeon.pim", OpeningContent.SquarePicturePrefix, "c07a01.img", "c07a01an.img", "c09a01.img", "c09a01an.img", "c11a01.img",
                "c11a01an.img", "p19a01.img", "p19a01an.img", "cloud.img", "cloudan.img", "cloud2.img", "ex.img", "i01t02.img", "ashikage.img", "fire.img", "pause_e.img" },
            new string[] { "opdat/toan/toan.pim", OpeningContent.VillagePicturePrefix, "p09a01.img", "p09a01an.img", "i01h01n.img" },
            new string[] { "opdat/norn2/norn2b.pak", OpeningContent.NightPicturePrefix, "c01d01.img", "c01d01an.img" },
            new string[] { "opdat/norn2/norn2.pim", OpeningContent.NightPicturePrefix, "bakuhatu.img", "sunakemuri.img", "e01b02.img", "e01b03.img" },
            new string[] { "opdat/norn2/ndance.pak", OpeningContent.NightPicturePrefix, "ashikage.img" },
            new string[] { "opdat/norn2/majin.pak", OpeningContent.NightPicturePrefix, "c09a01.img", "c09a01an.img", "beem.img" },
            new string[] { "opdat/norn3/norn3.pak", OpeningContent.NightPicturePrefix, "p09a01.img", "p09a01an.img", "smoke.img" },
            new string[] { "opdat/norn4/seirei.pak", OpeningContent.FairyPicturePrefix, "c01d01.img", "c01d01an.img", "eef01.img", "eef02.img", "eef04.img", "eef05.img",
                "b0402.img" },
            new string[] { "opdat/norn4/seirei2.pak", OpeningContent.FairyPicturePrefix, "lensfler.img" },
            new string[] { "rmdat/rmdat1.pak", OpeningContent.AttractPicturePrefix, "start.img" },
            new string[] { "rmdat/title.pak", OpeningContent.AttractPicturePrefix, "title.img" },
            new string[] { "titledat/title.pak", OpeningContent.TitlePicturePrefix, "main.img", "pat01.img", "pat02.img", "start.img", "start3.img", "icon01.img" },
            new string[] { "commenu/a_usa/openbook.pak", string.Empty, "opentex.img" },
            new string[] { "commenu/a_usa/nameregi.pak", OpeningContent.NamePicturePrefix, "nameregi.img" }
        };

        /// <summary>
        /// The stills the king's tale shows (loose banks of one picture each).
        /// </summary>
        private static readonly string[] ArrayStillPicture = { "i00002", "i00006", "i00022", "0519", "0519p" };

        /// <summary>
        /// Each pack with the sound list it holds.
        /// </summary>
        private static readonly string[] ArraySoundPack = { "titledat/title.pak", "opdat/dungeon/dungeon.pak", "opdat/dungeon/o1bbgm.snd", "opdat/norn/norn.pak",
            "opdat/norn2/norn2b.pak", "opdat/norn2/majin.pak", "opdat/norn4/seirei.pak", "opdat/norn4/seirei2.pak", "opdat/norn4/seirei2.pak" };
        private static readonly string[] ArraySoundList = { OpeningContent.TitleSoundList, OpeningContent.SquareSoundList, OpeningContent.DemonAwakeSoundList,
            OpeningContent.VillageSoundList, OpeningContent.NightSoundList, OpeningContent.DemonSoundList, OpeningContent.FairySoundList, OpeningContent.MeadowSoundList, OpeningContent.MeadowEndSoundList };

        /// <summary>
        /// The reverb each list's code sets on the music's side (CSnd.SetReverb(0, mode, depth)) then on the effects' side (1), 0 for none set.
        /// </summary>
        private static readonly int[][] ArrayReverb =
        {
            new int[] { 4, 40, 0, 0 },
            new int[] { 4, 80, 4, 60 },
            new int[] { 4, 50, 0, 0 },
            new int[] { 4, 30, 4, 5 },
            new int[] { 3, 20, 4, 5 },
            new int[] { 4, 50, 4, 5 },
            new int[] { 4, 50, 2, 5 },
            new int[] { 4, 30, 2, 5 },
            new int[] { 4, 30, 2, 5 }
        };

        /// <summary>
        /// The programs the opening's script and code play (OpPlayVolSE) with the port each plays on, then its keys.
        /// </summary>
        private static readonly int[][] ArrayPlayedSound =
        {
            new int[] { 15, 16, 20, 21, 22, 24, 28 },
            new int[] { 14, 1, 67 },
            new int[] { 14, 21, 20, 21, 28, 29, 32, 33 },
            new int[] { 14, 38, 20, 21, 38, 39 },
            new int[] { 13, 122, 24, 25 },
            new int[] { 14, 40, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 34, 35, 36, 37, 38, 39, 40, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 55, 56, 57, 59, 61, 62,
                64, 65, 66, 67, 69, 71, 72, 74, 75, 77 },
            new int[] { 12, 124, 60, 62 }
        };

        private const char MusicBankLetter = 'a';
        private const char AmbientBankLetter = 'e';

        private readonly string UnpackedFolder;
        private readonly List<string> ListMissingSource;

        public DarkCloudOpeningImport(string UnpackedFolder)
        {
            this.UnpackedFolder = UnpackedFolder;
            ListMissingSource = new List<string>();
        }

        /// <summary>
        /// Writes everything and returns the report lines.
        /// </summary>
        public List<string> Import()
        {
            List<string> ListReport = new List<string>();
            ListMissingSource.Clear();

            int DataCount = 0;
            foreach (string DataFile in ArrayDataFile)
            {
                DataCount += WriteData(DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, DataFile), ListMissingSource), DataFile);
            }

            DataCount += WriteData(DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, OpeningContent.AttractScriptPath), ListMissingSource), OpeningContent.AttractScriptPath);
            for (int S = 0; S < OpeningContent.AttractSceneCount; ++S)
            {
                string ConfigPath = OpeningContent.GetAttractConfigPath(S);
                DataCount += WriteData(DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, ConfigPath), ListMissingSource), ConfigPath);
            }

            DataCount += WriteData(ReadMember("commenu/a_usa/openbook.pak", "opmes.bin"), OpeningContent.StorybookMessagePath);
            DataCount += WriteData(ReadMember("commenu/a_usa/nameregi.pak", "nameregi.bin"), OpeningContent.NameHelpMessagePath);
            DataCount += WriteData(ReadMember("commenu/a_usa/nameregi.pak", "nameregi2.bin"), OpeningContent.NameMessagePath);

            int PictureCount = ImportPictures();
            float Peak = 0f;
            int SoundCount = ImportSounds();
            int MusicCount = ImportMusic(ref Peak);
            ListReport.Add("Wrote the opening: " + DataCount + " data files, " + PictureCount + " pictures, " + SoundCount + " sounds and " + MusicCount
                + " music files (loudest sample at " + Peak.ToString("0.00") + " of full scale).");
            if (ListMissingSource.Count > 0)
            {
                ListReport.Add("Opening files not found: " + string.Join(", ", ListMissingSource) + ".");
            }

            return ListReport;
        }

        private byte[] ReadMember(string PackPath, string MemberName)
        {
            return DarkCloudImport.ReadPackMember(Path.Combine(UnpackedFolder, PackPath), MemberName, ListMissingSource);
        }

        private static int WriteData(byte[] ArrayData, string DataPath)
        {
            if (ArrayData == null)
            {
                return 0;
            }

            string TargetPath = BrightSkyContent.DataPath + DataPath;
            Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
            File.WriteAllBytes(TargetPath, ArrayData);
            return 1;
        }

        private int ImportPictures()
        {
            int PictureCount = 0;
            Directory.CreateDirectory(OpeningContent.PictureFolder);
            foreach (string[] ArrayBank in ArrayPictureBank)
            {
                for (int B = 2; B < ArrayBank.Length; ++B)
                {
                    PictureCount += WritePictures(ReadMember(ArrayBank[0], ArrayBank[B]), ArrayBank[1]);
                }
            }

            foreach (string StillPicture in ArrayStillPicture)
            {
                PictureCount += WritePictures(DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, "opdat", "norn4", StillPicture + ".img"), ListMissingSource),
                    OpeningContent.FairyPicturePrefix);
            }

            return PictureCount;
        }

        private static int WritePictures(byte[] ArrayBank, string Prefix)
        {
            int PictureCount = 0;
            if (ArrayBank == null)
            {
                return PictureCount;
            }

            foreach (DarkCloudPicture ActivePicture in DarkCloudTextureBank.ReadBank(ArrayBank))
            {
                ActivePicture.SavePng(OpeningContent.GetPicturePath(Prefix, ActivePicture.Name));
                ++PictureCount;
            }

            return PictureCount;
        }

        /// <summary>
        /// Every sound of ArrayPlayedSound each list's banks hold, at the volume of sound/tbl/setbl.txt.
        /// </summary>
        private int ImportSounds()
        {
            int SoundCount = 0;
            byte[] ArrayVolumeTable = DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, "sound", "tbl", "setbl.txt"), ListMissingSource);
            if (ArrayVolumeTable == null)
            {
                return SoundCount;
            }

            Dictionary<int, int> DicSoundVolume = DarkCloudImport.ReadSoundVolumes(ArrayVolumeTable);
            for (int L = 0; L < ArraySoundList.Length; ++L)
            {
                byte[] ArrayPack = DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, ArraySoundPack[L]), ListMissingSource);
                if (ArrayPack == null)
                {
                    continue;
                }

                Dictionary<int, DarkCloudSoundBank> DicBankByPort = new Dictionary<int, DarkCloudSoundBank>();
                DarkCloudImport.ReadSoundBanks(ArrayPack, ArraySoundList[L], DicBankByPort);
                DarkCloudReverb SoundReverb = GetReverb(ArrayReverb[L][2], ArrayReverb[L][3]);
                foreach (int[] ArraySound in ArrayPlayedSound)
                {
                    DarkCloudSoundBank Bank;
                    if (!DicBankByPort.TryGetValue(ArraySound[0], out Bank))
                    {
                        continue;
                    }

                    for (int K = 2; K < ArraySound.Length; ++K)
                    {
                        if (DarkCloudImport.WriteSound(Bank, ArraySound[1], ArraySound[K], FullSoundVolume, DicSoundVolume, SoundReverb,
                            OpeningContent.GetSoundPath(ArraySoundList[L], ArraySound[1], ArraySound[K])))
                        {
                            ++SoundCount;
                        }
                    }
                }
            }

            return SoundCount;
        }

        /// <summary>
        /// The first sequence of the music port and of the ambient port of each list, at the volume of sound/tbl/sqtbl.txt.
        /// </summary>
        private int ImportMusic(ref float Peak)
        {
            int MusicCount = 0;
            byte[] ArrayVolumeTable = DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, "sound", "tbl", "sqtbl.txt"), ListMissingSource);
            if (ArrayVolumeTable == null)
            {
                return MusicCount;
            }

            Dictionary<string, int> DicSequenceVolume = DarkCloudImport.ReadSequenceVolumes(ArrayVolumeTable);
            for (int L = 0; L < ArraySoundList.Length; ++L)
            {
                byte[] ArrayPack = DarkCloudImport.ReadFile(Path.Combine(UnpackedFolder, ArraySoundPack[L]), ListMissingSource);
                if (DarkCloudImport.WriteMusic(ArrayPack, ArraySoundList[L], MusicBankLetter, DicSequenceVolume, GetReverb(ArrayReverb[L][0], ArrayReverb[L][1]),
                    DarkCloudImport.ImportedTrack, OpeningContent.GetMusicPath(ArraySoundList[L]), ref Peak))
                {
                    ++MusicCount;
                }

                if (DarkCloudImport.WriteMusic(ArrayPack, ArraySoundList[L], AmbientBankLetter, DicSequenceVolume, GetReverb(ArrayReverb[L][2], ArrayReverb[L][3]),
                    DarkCloudImport.ImportedTrack, OpeningContent.GetAmbientPath(ArraySoundList[L]), ref Peak))
                {
                    ++MusicCount;
                }
            }

            return MusicCount;
        }

        private static DarkCloudReverb GetReverb(int Mode, int Depth)
        {
            if (Depth == 0)
            {
                return null;
            }

            return DarkCloudReverb.Create(Mode, Depth);
        }
    }
}
