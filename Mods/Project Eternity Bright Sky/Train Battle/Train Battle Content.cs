namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the import puts what the train's shooting game uses (sg/pb/pb.pak): the info.cfg of its packs in Data/sg/pb, their models in Models/sg/pb,
    /// and the picture of its gauges.
    /// </summary>
    public static class TrainBattleContent
    {
        public const string PackPath = "sg/pb/pb.pak";
        public const string BattleFolder = "sg/pb/";

        /// <summary>
        /// The buggy, the two who ride it, the one who hands the bombs, the bomb, and the gun's flash and hits.
        /// </summary>
        public const string BuggyPack = "b01a_buggy.chr";
        public const string DriverPack = "b01a_pol.chr";
        public const string GunnerPack = "b01a_macho.chr";
        public const string BomberPack = "starbre.chr";
        public const string BombPack = "bomb.chr";
        public const string GunFirePack = "gun_fire.chr";
        public const string GunHitPack = "gun_hit.chr";
        public static readonly string[] ArrayModelPack = { BuggyPack, DriverPack, GunnerPack, BomberPack, BombPack, GunFirePack, GunHitPack };

        /// <summary>
        /// Max's motions with a bomb, whose export has them after his own.
        /// </summary>
        public const string MaxPack = "mints_bomb.chr";

        public const string GaugeBank = "train_hp.img";
        public const string GaugePicture = "train_hp";
        public const string SoundBank = "EN_320";
        public const string SoundBankPath = "snd2/mon/EN_320.snd";
        public const string MusicBankPath = "snd2/bgm/BG_191.snd";
        public const int MusicNumber = 191;
    }
}
