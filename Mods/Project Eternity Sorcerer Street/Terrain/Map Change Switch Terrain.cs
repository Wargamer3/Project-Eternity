namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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
