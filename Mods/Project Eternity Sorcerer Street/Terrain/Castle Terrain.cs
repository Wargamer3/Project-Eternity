using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CastleTerrain : TerrainSorcererStreet
    {
        public const string CastleReachedLifetimeType = "Sorcerer Street Castle Reached";
        public const string LapAnimationName = "Sorcerer Street/Castle Lap Complete";

        public CastleTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        public override void AddAnimationPaths(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(LapAnimationName));
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (Map.IsMatchOver())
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
                    ActionPanelTerritoryMenuPhase.OpenForAllTerritories(Map, ActivePlayerIndex);
                }
            }

            if (ActivePlayer.Enchant != null)
            {
                EnchantHelper.CountDownLifetimes(ActivePlayer.Enchant, CastleReachedLifetimeType);
                EnchantHelper.EndExpiredPlayerEnchant(ActivePlayer, CastleReachedLifetimeType);
            }

            EnchantHelper.ReapplyPlayerEnchant(Map, ActivePlayer);
        }

        public static bool CompleteCastleArrival(SorcererStreetMap Map, Player Visitor, bool CompletedLap)
        {
            if (Map.IsMatchOver())
            {
                return true;
            }

            bool GoalReached = Map.HasTeamReachedMagicGoal(Visitor);
            if (GoalReached)
            {
                SorcererStreetAudio.PlayCastlePass(Map, CompletedLap, true);
                Map.FinishMatch(Visitor);
            }
            else if (!CompletedLap)
            {
                SorcererStreetAudio.PlayCastlePass(Map, false, false);
            }

            return GoalReached;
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
