namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TempleTerrain : TerrainSorcererStreet
    {
        public TempleTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (HasSpecialTerrainLimit(Map.ListPlayer[ActivePlayerIndex]))
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                ShowSpecialTerrainLimit(Map, ActivePlayerIndex, MovementRemaining);
            }
            else if (Map.ListArea.Count > 0 && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, true);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSymbolShop(Map, ActivePlayerIndex, MovementRemaining));
            }
            else if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }
    }
}
