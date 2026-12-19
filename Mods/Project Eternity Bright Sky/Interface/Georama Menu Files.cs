namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The files of the georama edit menu (EditMenuInit, InitMenuAtoraSelect): the menu's textures (editmenu.img of the language's
    /// emenu.pak, written with an "emenu_" prefix), each town's Atla board textures (a{n}.img of a{n}.pak, prefixed "a{n}_" since every town's
    /// pack names them alike), the board's help messages (atrames.bin), the menu's own allmenu.mes and the names over the plates
    /// (SystemMes: meswin/system_language.mes).
    /// </summary>
    public static class GeoramaMenuFiles
    {
        public const string MenuTexturePrefix = "emenu_";
        public const string BoardTexturePrefix = "a";
        public const string BoardMessagePath = "commenu/atrames.bin";
        public const string MenuMessagePath = "commenu/emenu_allmenu.mes";
        public const string SystemMessagePath = "meswin/system_1.mes";
        public const int BoardTownCount = 6;

        /// <summary>
        /// The textures of editmenu.img the menu draws.
        /// </summary>
        public static readonly string[] ArrayMenuTextureName = { "analyzeB", "anabar", "complete", "vilname", "viltag" };

        /// <summary>
        /// The textures of a town's a{n}.img.
        /// </summary>
        public static readonly string[] ArrayBoardTextureName = { "sozai", "holegray", "holegold", "obtip", "obperson", "complete" };

        /// <summary>
        /// The interface texture name of a town's board texture: a4_sozai for Muska Racka (town 3).
        /// </summary>
        public static string GetBoardTextureName(int TownNumber, string TextureName)
        {
            return BoardTexturePrefix + (TownNumber + 1) + "_" + TextureName;
        }
    }
}
