namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CastleTerrain : TerrainSorcererStreet
    {
        public const string CastleReachedLifetimeType = "Sorcerer Street Castle Reached";

        public CastleTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (!Map.Alive)
            {
                return;
            }

            Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            bool AllCheckpointsPassed = true;
            foreach (SorcererStreetMap.Checkpoints RequiredCheckpoint in Map.ListCheckpoint)
            {
                if (!ActivePlayer.ListPassedCheckpoint.Contains(RequiredCheckpoint))
                {
                    AllCheckpointsPassed = false;
                    break;
                }
            }
            if (AllCheckpointsPassed)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCastlePhase(Map, ActivePlayerIndex, MovementRemaining));
            }
            else
            {
                Map.UpdateTotalMagic();
                if (!CompleteCastleArrival(Map, ActivePlayer, false) && MovementRemaining <= 0)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
                }
            }

            EnchantHelper.UpdateLifetime(ActivePlayer, CastleReachedLifetimeType);
            EnchantHelper.ReapplyPlayerEnchant(Map, ActivePlayer);
        }

        public static bool CompleteCastleArrival(SorcererStreetMap Map, Player Visitor, bool CompletedLap)
        {
            if (!Map.Alive)
            {
                return true;
            }

            bool GoalReached = Map.DicTeam[Visitor.TeamIndex].TotalMagic >= Map.MagicGoal;
            if (GoalReached)
            {
                SorcererStreetAudio.PlayCastlePass(Map, CompletedLap, true);
                FinishMatch(Map, Visitor);
            }
            else if (!CompletedLap)
            {
                SorcererStreetAudio.PlayCastlePass(Map, false, false);
            }

            return GoalReached;
        }

        private static void FinishMatch(SorcererStreetMap Map, Player Winner)
        {
            switch (Map.GameRule.Name)
            {
                case CampaignGameInfo.ModeName:
                    CampaignGameRule.FinishMatch(Map, Winner);
                    break;

                default:
                    MatchResults.GiveGainsAndShowResults(Map, Winner);
                    break;
            }
        }

        public static TerrainSorcererStreet FindCastle(SorcererStreetMap Map)
        {
            for (int L = 0; L < Map.LayerManager.ListLayer.Count; ++L)
            {
                for (int X = 0; X < Map.MapSize.X; ++X)
                {
                    for (int Y = 0; Y < Map.MapSize.Y; ++Y)
                    {
                        TerrainSorcererStreet Terrain = Map.LayerManager.ListLayer[L].ArrayTerrain[X, Y];
                        if (Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex] == TerrainSorcererStreet.Castle)
                        {
                            return Terrain;
                        }
                    }
                }
            }

            return null;
        }
    }
}
