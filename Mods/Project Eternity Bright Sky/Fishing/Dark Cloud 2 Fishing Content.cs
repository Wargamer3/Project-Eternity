namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the import puts what Dark Cloud 2's fishing uses (sg/fish): the places of the fish (fishing.cfg) and the help lines (etc/help1.mes) in
    /// Data, the tackle of fishing2.pak (its info.cfg files in Data/sg/fish), the fish (f01a.chr to f19a.chr) and Max's motions with a rod
    /// (chara/c01_fishing.chr, whose export has them after his own).
    /// </summary>
    public static class DarkCloud2FishingContent
    {
        public const string FishingFolder = "sg/fish/";
        public const string PlacePath = "sg/fish/fishing.cfg";
        public const string HelpMessagePath = "etc/help1.mes";
        public const string TacklePackPath = "sg/fish/fishing2.pak";
        public const string FishPackSearch = "f??a.chr";
        public const string AnglerPackPath = "chara/c01_fishing.chr";
        public const string AnglerScriptPath = "chara/c01_fishing.cfg";
        public const string AnglerModelPath = "chara/c01_fishing.chr__c01b.mds__c01fuku3.chr__sh001.chr__ha001.chr";
        public const string RodName = "f_rod";
        public const string LureRodName = "f_rod2";
        public const string CursorName = "c_point";
        public const string FloatName = "uki";
        public const string HookName = "hari";
        public static readonly string[] ArrayTackleName = { RodName, LureRodName, CursorName, FloatName, HookName, "supina", "kaeru", "lure01", "fork" };

        /// <summary>
        /// lure_file: the lures' models, in the order of their items.
        /// </summary>
        public static readonly string[] ArrayLureName = { "supina", "kaeru", "lure01", "fork" };

        public const string GaugePicture = "linetens";
        public const string BannerPicture = "turi_hit";
        public const string ActionPicture = "fish_juji";

        public const string FishingSoundBank = "EN_901";
        public const string FanfareSoundBank = "SP_006";
        public const string MusicBank = "BG_193";

        public static string GetTackleModelPath(string TackleName)
        {
            return TacklePackPath + BrightSky2Content.PackSeparator + TackleName + ".chr/" + TackleName + ".mds";
        }

        /// <summary>
        /// The model of a fish by its file name (f01): sg/fish/f01a.chr.
        /// </summary>
        public static string GetFishModelPath(string FileName)
        {
            return FishingFolder + FileName + "a.chr" + BrightSky2Content.PackSeparator + FileName + "a.mds";
        }

        public static string GetFishScriptPath(string FileName)
        {
            return FishingFolder + FileName + "a.cfg";
        }
    }
}
