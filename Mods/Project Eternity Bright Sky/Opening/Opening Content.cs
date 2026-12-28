namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the opening (map 400), its storybook and its name entry find the files the import wrote for them.
    /// The game's packs hold different pictures of the same name (the faces' c01d01an), so each scene's pictures take a prefix of its own.
    /// Sounds are named after their sound list, their program and their key; each list has one looping music and one looping ambience.
    /// </summary>
    public static class OpeningContent
    {
        public const string ScriptPath = "opdat/opening.scr";
        public const string MessagePath = "opdat/optext_1.mes";
        public const string StorybookMessagePath = "commenu/openbook/opmes.bin";
        public const string NameHelpMessagePath = "commenu/openbook/nameregi.bin";
        public const string NameMessagePath = "commenu/openbook/nameregi2.bin";

        /// <summary>
        /// The attract movie the title plays when left alone: its script, its scenes' packs and cfgs (rmdat/rmdat1 to rmdat9), its sounds and its music.
        /// </summary>
        public const string AttractScriptPath = "rmdat/rmdat.scr";
        public const string AttractModelExtension = ".mds";
        public const int AttractSceneCount = 9;
        public const int AttractSoundSet = 309;
        public const int AttractMusicSet = 25;

        public const string PictureFolderName = "opening/";
        public const string PictureFolder = BrightSkyContent.InterfacePath + PictureFolderName;
        public const string SquarePicturePrefix = "square_";
        public const string VillagePicturePrefix = "village_";
        public const string NightPicturePrefix = "night_";
        public const string FairyPicturePrefix = "fairy_";
        public const string NamePicturePrefix = "name_";
        public const string TitlePicturePrefix = "title_";
        public const string AttractPicturePrefix = "attract_";
        public const string BookPictureName = "openbook";

        public const string TitleSoundList = "title";
        public const string SquareSoundList = "o01a";
        public const string DemonAwakeSoundList = "o01b";
        public const string VillageSoundList = "o02a";
        public const string NightSoundList = "o03a";
        public const string DemonSoundList = "o03b";
        public const string FairySoundList = "o04a";
        public const string MeadowSoundList = "o04b";
        public const string MeadowEndSoundList = "o04c";

        /// <summary>
        /// The music the opening ends on, packed behind the meadow.
        /// </summary>
        public const string EndMusicPath = BrightSkyContent.MusicPath + "bgm0/sq0" + BrightSkyContent.SoundExtension;

        private const string ListFolderPrefix = "opening_";
        private const string AttractScenePrefix = "rmdat/rmdat";
        private const string AttractPackExtension = ".pak";
        private const string AttractConfigExtension = ".cfg";
        private const string CastleSkyModelName = "s1402.mds";

        public static string GetPicturePath(string Prefix, string PictureName)
        {
            return PictureFolder + Prefix + PictureName + BrightSkyContent.PictureExtension;
        }

        /// <summary>
        /// The pack of a scene of the attract movie by the number its script gives it, from 0: rmdat/rmdat1.pak is the first's.
        /// </summary>
        public static string GetAttractPackPath(int SceneNumber)
        {
            return AttractScenePrefix + (SceneNumber + 1) + AttractPackExtension;
        }

        public static string GetAttractConfigPath(int SceneNumber)
        {
            return AttractScenePrefix + (SceneNumber + 1) + AttractConfigExtension;
        }

        /// <summary>
        /// Whether the game adds what the model blends: the sky of the attract movie's castle, drawn with the source times its alpha plus the screen.
        /// </summary>
        public static bool IsBlendAdded(string ModelPath)
        {
            return ModelPath == BrightSkyContent.GetPackedModelPath(GetAttractPackPath(AttractScenery.CastleScene), CastleSkyModelName);
        }

        /// <summary>
        /// The sound of a program's key in a list, such as Sounds/opening_o01a/p21k28.wav.
        /// </summary>
        public static string GetSoundPath(string SoundList, int Program, int Key)
        {
            return GetSoundFolder(SoundList) + "p" + Program + "k" + Key + BrightSkyContent.SoundExtension;
        }

        public static string GetSoundFolder(string SoundList)
        {
            return BrightSkyContent.SoundsPath + ListFolderPrefix + SoundList + "/";
        }

        public static string GetMusicPath(string SoundList)
        {
            return BrightSkyContent.MusicPath + ListFolderPrefix + SoundList + "/music" + BrightSkyContent.SoundExtension;
        }

        public static string GetAmbientPath(string SoundList)
        {
            return BrightSkyContent.MusicPath + ListFolderPrefix + SoundList + "/ambient" + BrightSkyContent.SoundExtension;
        }
    }
}
