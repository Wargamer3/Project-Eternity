namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the import puts what Dark Cloud 2's aquarium uses (menu/aqua): the messages (fconv1.bin), the three tanks (aqua0.pak to aqua2.pak), the
    /// fish (f1a.chr to f20a.chr) and the pictures of their colours, the plate of the window, the heart of a birth, and the name entry's boards
    /// (nregi.pac).
    /// </summary>
    public static class DarkCloud2AquariumContent
    {
        public const string AquariumFolder = "menu/aqua/";
        public const string MessagePath = "menu/aqua/mes/fconv1.bin";
        public const string SheetBankPath = "menu/aqua/amenu1.img";
        public const string TankFolder = "menu/aqua/pack";
        public const string FishFolder = "menu/aqua/fish";
        public const string FishPackSearch = "f*a.chr";
        public const string FishPictureSearch = "f01a*.img";

        /// <summary>
        /// Every fish model wears one picture, which each colour's picture takes the place of.
        /// </summary>
        public const string FishPicture = "f01a";
        public const string ReflectionBankName = "water_ref.img";
        public const string InnerPieceModelPath = "menu/aqua/aqua_naka.mds__aqua_naka__null12___0";
        public const string LovePackPath = "menu/eff/haigou_love.chr";
        public const string LoveModelPath = "menu/eff/haigou_love.chr__haigou_love.mds";
        public const string LoveScriptPath = "menu/eff/haigou_love.cfg";
        public const string LoveMotion = "配合";

        public const string PieceGround = "ground";
        public const string PieceOrnament = "aqua";
        public const string PieceGlass = "aqua_glass";
        public const string PieceWater = "aqua_mizu";
        public const string PieceSurface = "suimen";
        public static readonly string[] ArrayPieceName = { PieceGround, PieceOrnament, PieceGlass, PieceWater, PieceSurface };

        public const string SheetPicture = "amenu0";
        public const string EffectPicture = "fisheff";
        public const string ReflectionPicture = "ref";
        public const string SoundBank = "SP_004";
        public const string RoastSoundBank = "SP_046";
        public const string SoundBankPath = "snd2/sp/SP_004.snd";
        public const string RoastSoundBankPath = "snd2/sp/SP_046.snd";

        public const string NamePackPath = "menu/1/nregi.pac";
        public const string NameSheetPicture = "nameregi";
        public const string NameFramePicture = "menueff0";
        public const string NameFrameTextureFolder = "interface/name";

        /// <summary>
        /// The electric fish has a model and a picture of its own.
        /// </summary>
        private const string ElectricFishNumber = "20";

        public static string GetTankPackPath(int Tank)
        {
            return TankFolder + "/aqua" + Tank + ".pak";
        }

        public static string GetTankModelPath(int Tank, string PieceName)
        {
            return GetTankPackPath(Tank) + BrightSky2Content.PackSeparator + PieceName + ".mds";
        }

        /// <summary>
        /// The model of a fish by its kind's file name (f01), or the electric one's.
        /// </summary>
        public static string GetFishModelPath(string FileName, bool IsElectric)
        {
            string Number = GetFishNumber(FileName, IsElectric);
            return FishFolder + "/f" + Number.TrimStart('0') + "a.chr" + BrightSky2Content.PackSeparator + "f" + Number + "a.mds";
        }

        public static string GetFishScriptPath(string FileName, bool IsElectric)
        {
            return FishFolder + "/f" + GetFishNumber(FileName, IsElectric).TrimStart('0') + "a.cfg";
        }

        public static string GetFishColorPicture(int Color)
        {
            return FishPicture + Color;
        }

        private static string GetFishNumber(string FileName, bool IsElectric)
        {
            if (IsElectric)
            {
                return ElectricFishNumber;
            }

            return FileName.Substring(1);
        }
    }
}
