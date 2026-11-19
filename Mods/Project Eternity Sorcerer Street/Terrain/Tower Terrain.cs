namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class TowerTerrain : TerrainSorcererStreet
    {
        public TowerTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        internal static bool TryGetCheckpoint(string TerrainType, out SorcererStreetMap.Checkpoints Checkpoint)
        {
            switch (TerrainType)
            {
                case EastTower:
                    Checkpoint = SorcererStreetMap.Checkpoints.East;
                    return true;

                case WestTower:
                    Checkpoint = SorcererStreetMap.Checkpoints.West;
                    return true;

                case SouthTower:
                    Checkpoint = SorcererStreetMap.Checkpoints.South;
                    return true;

                case NorthTower:
                    Checkpoint = SorcererStreetMap.Checkpoints.North;
                    return true;
            }

            Checkpoint = default;
            return false;
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTowerCommands(Map, ActivePlayerIndex, TerrainTypeIndex, MovementRemaining));
        }
    }
}
