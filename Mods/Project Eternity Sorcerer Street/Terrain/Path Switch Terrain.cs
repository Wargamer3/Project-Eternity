namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PathSwitchTerrain : TerrainSorcererStreet
    {
        public const string ArrowModelPath = "Sorcerer Street/Models/Maps/Tiles/Path Switch Arrow.glb";

        private const string ArrivalSoundPath = "SFX/Sorcerer Street/Terrain/Path Switch.wav";

        private readonly PathSwitchExits SwitchExits;

        public PathSwitchTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, PathSwitchExits SwitchExits)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
            this.SwitchExits = SwitchExits;
        }

        public override float GetOpenDirection(SorcererStreetMap Map)
        {
            return SwitchExits.GetDirection(Map.PathSwitches.OpensSecondExit);
        }

        public override float GetClosedDirection(SorcererStreetMap Map)
        {
            return SwitchExits.GetDirection(!Map.PathSwitches.OpensSecondExit);
        }

        public override string GetStateText(SorcererStreetMap Map)
        {
            return "Rounds left: " + Map.PathSwitches.RemainingRounds;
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
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPathSwitch(Map, ActivePlayerIndex));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }
    }
}
