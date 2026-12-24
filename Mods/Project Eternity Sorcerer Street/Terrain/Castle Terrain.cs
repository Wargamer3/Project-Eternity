using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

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

        public override void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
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

        //A board can have several castles. Players only return to the one where they start.
        public static TerrainSorcererStreet FindStartingCastle(SorcererStreetMap Map)
        {
            TerrainSorcererStreet FirstCastle = null;

            for (int L = 0; L < Map.LayerManager.ListLayer.Count; ++L)
            {
                MapLayer ActiveLayer = Map.LayerManager.ListLayer[L];

                for (int X = 0; X < Map.MapSize.X; ++X)
                {
                    for (int Y = 0; Y < Map.MapSize.Y; ++Y)
                    {
                        TerrainSorcererStreet Terrain = ActiveLayer.ArrayTerrain[X, Y];
                        if (Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex] != TerrainSorcererStreet.Castle)
                        {
                            continue;
                        }

                        if (IsStartingPoint(ActiveLayer, X, Y))
                        {
                            return Terrain;
                        }

                        if (FirstCastle == null)
                        {
                            FirstCastle = Terrain;
                        }
                    }
                }
            }

            return FirstCastle;
        }

        private static bool IsStartingPoint(MapLayer ActiveLayer, int X, int Y)
        {
            foreach (EventPoint StartingPoint in ActiveLayer.ListMultiplayerSpawns)
            {
                if (StartingPoint.Position.X == X && StartingPoint.Position.Y == Y)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
