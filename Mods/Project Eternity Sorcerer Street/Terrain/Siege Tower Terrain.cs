namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SiegeTowerTerrain : TerrainSorcererStreet
    {
        private const string ArrivalSoundPath = "SFX/Sorcerer Street/Terrain/Siege Tower.wav";

        public SiegeTowerTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining > 0)
            {
                return;
            }

            SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
            if (HasSpecialTerrainLimit(Map.ListPlayer[ActivePlayerIndex]))
            {
                ShowSpecialTerrainLimit(Map, ActivePlayerIndex, MovementRemaining);
            }
            else if (!Map.IsOnlineClient && Map.OnlineServer == null)
            {
                SorcererStreetAudio.PlayBoardSound(Map, ArrivalSoundPath);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSiegeTower(Map, ActivePlayerIndex));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }
    }
}
