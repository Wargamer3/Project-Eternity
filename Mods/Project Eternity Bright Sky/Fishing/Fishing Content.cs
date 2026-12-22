using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The files fishing reads: the angler's character, the shadow every swimming fish shows (LoadFish) and the fish landed (GetFishFileName),
    /// the float and the hook, the boards of the exchange and the records, and the messages.
    /// </summary>
    public static class FishingContent
    {
        /// <summary>
        /// _LOAD_MAIN_CHARA("chara/c01d_turi.chr", "c01d_turi.cfg", 1): Toan holding his rod.
        /// </summary>
        public const string AnglerPack = "chara/c01d_turi.chr";
        public const string AnglerConfig = "c01d_turi.cfg";
        public const string FishShadowPack = "chara/f00s.chr";
        public const string FishConfig = "info.cfg";
        public const string TacklePack = "chara/fishing.pak";
        public const string HookModel = "hari";
        public const string FloatModel = "uki";
        public const string TackleExtension = ".mds";

        /// <summary>
        /// The anglers' rod tip, and the hook and the float it holds, the last two drawn by the line instead.
        /// </summary>
        public const string RodTipNode = "sao";
        public const string HeldFloatNode = "uki";
        public const string HeldHookNode = "hari";
        public const string FloatMeshNode = "maru_uki";
        public const string HookMeshNode = "turibari";

        public const string ExchangeSheetName = "fishbrd";
        public const string RecordSheetName = "fprecbrd";
        public const string BaitSheetName = "fishmnu";
        public const string RippleSheetName = "hamon";
        public const string MenuMessagePath = "commenu/a_usa/fishmes.bin";
        public const string HelpMessagePath = "gedit/system/editsys.bin";

        /// <summary>
        /// eventmnu2.pak's message for an item that is no bait.
        /// </summary>
        public const string RefusalMessagePath = "commenu/a_usa/eventuse.bin";

        private const string FishPackStart = "chara/f";
        private const string FishPackEnd = "a.chr";
        private const string FishNumberFormat = "00";

        /// <summary>
        /// The kind without a file of its own (f09a), which no spot holds.
        /// </summary>
        private const int UnusedKind = 8;

        /// <summary>
        /// GetFishFileName: f01a.chr for kind 0 to f18a.chr for kind 17.
        /// </summary>
        public static string GetFishPack(int Kind)
        {
            return FishPackStart + (Kind + 1).ToString(FishNumberFormat) + FishPackEnd;
        }

        public static List<string> GetCharacterPacks()
        {
            List<string> ListPack = new List<string>();
            ListPack.Add(AnglerPack);
            ListPack.Add(FishShadowPack);
            for (int K = 0; K < FishKind.KindCount; ++K)
            {
                if (K != UnusedKind)
                {
                    ListPack.Add(GetFishPack(K));
                }
            }

            return ListPack;
        }
    }
}
