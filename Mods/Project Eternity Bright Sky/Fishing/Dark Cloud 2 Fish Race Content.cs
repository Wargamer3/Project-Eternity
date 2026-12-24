namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the import puts what the fish races use (sg/gyo): the speaker's words, the rivals, the board's pictures and the sounds.
    /// </summary>
    public static class DarkCloud2FishRaceContent
    {
        public const string MessagePath = "sg/gyo/gyore1.mes";
        public const string SheetBankPath = "sg/gyo/grttex_new6.img";
        public const string SheetPicture = "grt1";
        public const string SoundBank = "EN_902";
        public static readonly string[] ArrayDataPath = { MessagePath, DarkCloud2RivalFish.RivalPath, DarkCloud2FishPrizes.RacePrizePath, DarkCloud2FishPrizes.ContestPrizePath };
        public static readonly string[] ArraySoundBankPath = { "snd2/mon/EN_902.snd", "snd2/mon/EN_903.snd", "snd2/sp/sp_000.snd", "snd2/bgm/BG_165.snd", "snd2/env/SR_010.snd",
            "snd2/env/SR_011.snd" };
    }
}
