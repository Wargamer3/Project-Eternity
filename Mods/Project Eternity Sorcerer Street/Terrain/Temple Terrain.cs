namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TempleTerrain : TerrainSorcererStreet
    {
        private const string GemStoreArrivalSoundPath = "SFX/Sorcerer Street/Terrain/Gem Store.wav";

        private readonly bool AllowsTheft;

        public TempleTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, bool AllowsTheft)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
            this.AllowsTheft = AllowsTheft;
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
                if (AllowsTheft)
                {
                    SorcererStreetAudio.PlayBoardSound(Map, GemStoreArrivalSoundPath);
                }

                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSymbolShop(Map, ActivePlayerIndex, MovementRemaining, AllowsTheft));
            }
            else if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }
    }
}
