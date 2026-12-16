namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A square that turns parts of the board, such as a platform and its gears, when a player passes or stops on it.
    /// The board's map scripts choose the parts through the Map Change Switch event.
    /// </summary>
    public sealed class MapChangeSwitchTerrain : TerrainSorcererStreet
    {
        public MapChangeSwitchTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelMapChangeSwitch(Map, ActivePlayerIndex, MovementRemaining));
        }
    }
}
