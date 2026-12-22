using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class TowerTerrain : TerrainSorcererStreet
    {
        public const string CheckpointAnimationName = "Sorcerer Street/Fort Checkpoint";

        public TowerTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        public static bool TryGetCheckpoint(string TerrainType, out SorcererStreetMap.Checkpoints Checkpoint)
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

        public static int GetCheckpointBonus(SorcererStreetMap Map, Player Visitor)
        {
            float Multiplier = Visitor.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CheckpointValueMultiplier;
            return Convert.ToInt32(Math.Truncate(Map.TowerMagicGain * Multiplier));
        }

        public override void AddAnimationPaths(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(CheckpointAnimationName));
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            Player Visitor = Map.ListPlayer[ActivePlayerIndex];
            string TerrainType = Map.TerrainHolder.ListTerrainType[TerrainTypeIndex];
            if (TryGetCheckpoint(TerrainType, out SorcererStreetMap.Checkpoints Checkpoint) && !Visitor.ListPassedCheckpoint.Contains(Checkpoint))
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTowerCommands(Map, ActivePlayerIndex, TerrainTypeIndex, MovementRemaining));
            }
            else if (MovementRemaining <= 0)
            {
                ActionPanelTerritoryMenuPhase.OpenForAllTerritories(Map, ActivePlayerIndex);
            }
        }
    }
}
