using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Scores the AI's possible routes and landings. An enemy landing is scored by rehearsing the invasion with BattleForecast.</summary>
    internal sealed class AIMovementForecast
    {

        private static readonly int[] ArrayTollAvoidanceFrom240;
        private static readonly int[] ArrayTollAvoidanceFrom400;
        private static readonly int[] ArrayTollAvoidanceFrom800;

        private readonly SorcererStreetMap Map;
        private readonly Player ActivePlayer;
        private readonly int ActivePlayerIndex;
        private readonly CheckpointFlags PassedCheckpoints;
        private readonly CheckpointFlags RequiredCheckpoints;
        private readonly Dictionary<RouteStep, long> DicRouteValue;
        private readonly Dictionary<TerrainSorcererStreet, long> DicLandingValue;
        [Flags]
        private enum CheckpointFlags { None = 0, North = 1, South = 2, West = 4, East = 8 }

        private readonly struct RouteStep : IEquatable<RouteStep>
        {
            public readonly TerrainSorcererStreet Terrain;
            public readonly float Direction;
            public readonly int StepsLeft;
            public readonly CheckpointFlags PassedCheckpoints;

            public RouteStep(TerrainSorcererStreet Terrain, float Direction, int StepsLeft, CheckpointFlags PassedCheckpoints)
            {
                this.Terrain = Terrain;
                this.Direction = Direction;
                this.StepsLeft = StepsLeft;
                this.PassedCheckpoints = PassedCheckpoints;
            }

            public bool Equals(RouteStep Other)
            {
                return object.ReferenceEquals(Terrain, Other.Terrain) && Direction.Equals(Other.Direction) && StepsLeft == Other.StepsLeft && PassedCheckpoints == Other.PassedCheckpoints;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int Hash = Terrain.GetHashCode();
                    Hash = Hash * 397 ^ Direction.GetHashCode();
                    Hash = Hash * 397 ^ StepsLeft;
                    return Hash * 397 ^ PassedCheckpoints.GetHashCode();
                }
            }
        }

        public AIMovementForecast(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            DicRouteValue = new Dictionary<RouteStep, long>();
            DicLandingValue = new Dictionary<TerrainSorcererStreet, long>();
            this.Map = Map;
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            foreach (SorcererStreetMap.Checkpoints Checkpoint in ActivePlayer.ListPassedCheckpoint)
            {
                PassedCheckpoints |= GetCheckpointFlagForAI(Checkpoint);
            }

            foreach (SorcererStreetMap.Checkpoints Checkpoint in Map.ListCheckpoint)
            {
                RequiredCheckpoints |= GetCheckpointFlagForAI(Checkpoint);
            }
        }

        static AIMovementForecast()
        {
            ArrayTollAvoidanceFrom240 = new int[]
            { 0, 0, 0, 0, 20, 40, 60, 80, 100 };
            ArrayTollAvoidanceFrom400 = new int[]
            { 0, 0, 0, 20, 40, 60, 80, 100, 100 };
            ArrayTollAvoidanceFrom800 = new int[]
            { 0, 25, 50, 75, 100, 100, 100, 100, 100 };
        }


        private static CheckpointFlags GetCheckpointFlagForAI(SorcererStreetMap.Checkpoints Checkpoint)
        {
            switch (Checkpoint)
            {
                case SorcererStreetMap.Checkpoints.North:
                    return CheckpointFlags.North;

                case SorcererStreetMap.Checkpoints.South:
                    return CheckpointFlags.South;

                case SorcererStreetMap.Checkpoints.West:
                    return CheckpointFlags.West;

                case SorcererStreetMap.Checkpoints.East:
                    return CheckpointFlags.East;

                default:
                    return CheckpointFlags.None;
            }
        }

        public float GetBestDirection(Dictionary<float, TerrainSorcererStreet> DicNextTerrain, int Movement, out long BestValue)
        {
            BestValue = long.MinValue;
            float BestDirection = DirectionNone;
            foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrain in DicNextTerrain)
            {
                RouteStep Step = new RouteStep(NextTerrain.Value, NextTerrain.Key, Movement - 1, PassedCheckpoints);
                long RouteValue = GetRouteValue(Step);
                if (RouteValue > BestValue || (RouteValue == BestValue && NextTerrain.Key == ActivePlayer.GamePiece.Direction))
                {
                    BestValue = RouteValue;
                    BestDirection = NextTerrain.Key;
                }
            }
            return BestDirection;
        }

        public decimal GetExpectedRollValue(Player.PlayerAbilities Abilities)
        {
            return GetExpectedRollValue(Abilities, ActivePlayer.GamePiece.Position, ActivePlayer.GamePiece.Direction);
        }

        public decimal GetExpectedRollValue(Player.PlayerAbilities Abilities, Vector3 PlayerPosition, float TravelDirection)
        {
            ActionPanelRollDicePhase.GetDiceRange(Map, Abilities, out int MinimumRoll, out int MaximumRoll);
            decimal TotalValue = 0;
            for (int R = MinimumRoll; R <= MaximumRoll; R++)
            {
                if (Abilities.ChooseMovementDirection)
                {
                    TotalValue += (GetRollValue(R, false, PlayerPosition, TravelDirection) + Convert.ToDecimal(GetRollValue(R, true, PlayerPosition, TravelDirection))) / 2;
                }
                else
                {
                    TotalValue += GetRollValue(R, Abilities.Backward, PlayerPosition, TravelDirection);
                }
            }

            return TotalValue / (MaximumRoll - MinimumRoll + 1);
        }

        public decimal GetExpectedTransportValue(IReadOnlyList<TerrainSorcererStreet> ListDestination, int GoldAfterCast)
        {
            decimal TotalValue = 0;
            foreach (TerrainSorcererStreet Destination in ListDestination)
            {
                TotalValue += GetImmediateLandingValue(Destination, GoldAfterCast);
            }
            return TotalValue / ListDestination.Count;
        }

        public long GetImmediateLandingValue(TerrainSorcererStreet Terrain, int GoldAfterCast)
        {
            if (Terrain is ShrineTerrain)
            {
                return GetShrineValue(GoldAfterCast);
            }
            if (Terrain is TempleTerrain)
            {
                return GetTempleValue(GoldAfterCast);
            }

            return GetRouteValue(new RouteStep(Terrain, DirectionNone, 0, PassedCheckpoints));
        }

        private long GetRollValue(int Movement, bool Backward, Vector3 PlayerPosition, float TravelDirection)
        {
            TerrainSorcererStreet CurrentTerrain = Map.GetTerrain(PlayerPosition);
            if (Backward && TravelDirection != DirectionNone)
            {
                TravelDirection = (TravelDirection + 180) % 360;
            }

            if (Movement == 0)
            {
                return GetRouteValue(new RouteStep(CurrentTerrain, TravelDirection, 0, PassedCheckpoints));
            }

            Dictionary<float, TerrainSorcererStreet> DicNextTerrain = ActionPanelMovementPhase.GetNextTerrains(Map, PlayerPosition, TravelDirection, false);
            if (DicNextTerrain.Count == 0)
            {
                return GetRouteValue(new RouteStep(CurrentTerrain, TravelDirection, 0, PassedCheckpoints));
            }

            if (TravelDirection == DirectionNone)
            {
                GetBestDirection(DicNextTerrain, Movement, out long BestValue);
                return BestValue;
            }

            if (DicNextTerrain.TryGetValue(TravelDirection, out TerrainSorcererStreet NextTerrain))
            {
                return GetRouteValue(new RouteStep(NextTerrain, TravelDirection, Movement - 1, PassedCheckpoints));
            }

            foreach (KeyValuePair<float, TerrainSorcererStreet> FirstTerrain in DicNextTerrain)
            {
                return GetRouteValue(new RouteStep(FirstTerrain.Value, FirstTerrain.Key, Movement - 1, PassedCheckpoints));
            }
            return 0;
        }

        private long GetRouteValue(RouteStep Step)
        {
            if (DicRouteValue.TryGetValue(Step, out long CachedValue))
            {
                return CachedValue;
            }

            TerrainSorcererStreet Terrain = Step.Terrain;
            CheckpointFlags PassedCheckpoints = Step.PassedCheckpoints;
            long RouteValue = 0;
            if (Terrain is TowerTerrain && TowerTerrain.TryGetCheckpoint(Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex], out SorcererStreetMap.Checkpoints Checkpoint))
            {
                RouteValue += Map.TowerMagicGain;
                CheckpointFlags CheckpointFlag = GetCheckpointFlagForAI(Checkpoint);
                if (RequiredCheckpoints.HasFlag(CheckpointFlag) && !PassedCheckpoints.HasFlag(CheckpointFlag))
                {
                    RouteValue += Map.MagicGainPerLap / (Map.ListCheckpoint.Count + 1);
                }
                PassedCheckpoints |= CheckpointFlag;
            }
            else if (Terrain is CastleTerrain && PassedCheckpoints.HasFlag(RequiredCheckpoints))
            {
                RouteValue += ActionPanelCastlePhase.GetLapBonus(Map, ActivePlayer, ActivePlayer.CompletedLaps + 1, out _, out _, out _);
                PassedCheckpoints = CheckpointFlags.None;
            }

            if (Terrain is TempleTerrain)
            {
                RouteValue += GetTempleValue(ActivePlayer.Gold);
            }

            if (Step.StepsLeft <= 0 || ActionPanelMovementPhase.HasForcedStop(Terrain))
            {
                RouteValue += GetCachedLandingValue(Terrain);
            }
            else
            {
                Dictionary<float, TerrainSorcererStreet> DicNextStep = ActionPanelMovementPhase.GetNextTerrains(Map, Terrain.WorldPosition, Step.Direction, false);
                if (DicNextStep.Count == 0)
                {
                    RouteValue += GetCachedLandingValue(Terrain);
                }
                else
                {
                    long BestContinuation = long.MinValue;
                    foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrain in DicNextStep)
                    {
                        RouteStep NextStep = new RouteStep(NextTerrain.Value, NextTerrain.Key, Step.StepsLeft - 1, PassedCheckpoints);
                        BestContinuation = Math.Max(BestContinuation, GetRouteValue(NextStep));
                    }
                    RouteValue += BestContinuation;
                }
            }

            DicRouteValue.Add(Step, RouteValue);
            return RouteValue;
        }

        private long GetCachedLandingValue(TerrainSorcererStreet Terrain)
        {
            if (!DicLandingValue.TryGetValue(Terrain, out long LandingValue))
            {
                LandingValue = GetLandingValue(Terrain);
                DicLandingValue.Add(Terrain, LandingValue);
            }
            return LandingValue;
        }

        private long GetTempleValue(int Gold)
        {
            if (Map.ListArea.Count == 0 || Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return 0;
            }

            return ActionPanelSymbolShop.GetBestPurchaseForAI(Map, ActivePlayer, Gold, out _, out _, out _);
        }

        private long GetShrineValue(int Gold)
        {
            if (ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AllowTerrainCommands)
            {
                return 0;
            }

            int GoldReserve = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter.GetGoldReserve();
            long BestUpgradeGain = 0;
            foreach (TerrainSorcererStreet Territory in ActivePlayer.ListSummonedCreature)
            {
                if (!ActionPanelTerrainLevelUpCommands.CanUpgrade(ActivePlayer, Territory) || Map.ListPassedTerrain.Contains(Territory))
                {
                    continue;
                }

                for (int L = Territory.LandLevel + 1; L <= 5; L++)
                {
                    int Price = ActionPanelTerrainLevelUpCommands.GetFinalUpgradePrice(Territory, L);
                    if (Gold - Price >= GoldReserve)
                    {
                        BestUpgradeGain = Math.Max(BestUpgradeGain, ActionPanelTerritoryMenuPhase.GetUpgradeGain(Map, Territory, L, Price));
                    }
                }
            }

            return BestUpgradeGain;
        }

        private long GetLandingValue(TerrainSorcererStreet Terrain)
        {
            if (Terrain is ShrineTerrain)
            {
                return GetShrineValue(ActivePlayer.Gold);
            }

            if (!(Terrain is ElementalTerrain))
            {
                return 0;
            }

            PlayerCharacterAIParameters Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            if (Terrain.DefendingCreature != null)
            {
                if (Terrain.PlayerOwner.TeamIndex == ActivePlayer.TeamIndex)
                {
                    return 0;
                }

                int Toll = ActionPanelPayTollPhase.GetToll(ActivePlayer, Terrain);
                ActionPanelPayTollPhase.GetBestInvasionForAI(Map, ActivePlayerIndex, Terrain, null, out long InvasionGain);
                return InvasionGain - Toll - GetTollAvoidanceCost(Toll, Preferences.AvoidExpensiveLand);
            }

            int HandIndex = ActionPanelCreatureCardSelectionPhase.GetBestSummonForAI(Map, ActivePlayer, Terrain, out long ClaimValue);
            if (HandIndex < ActivePlayer.ListCardInHand.Count)
            {
                CreatureCard Creature = ActivePlayer.GetCreatureInHand(HandIndex);
                string TerrainType = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
                if (BattlePreparationSequence.HasMatchingElement(Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), TerrainType))
                {
                    ClaimValue += (Math.Clamp(Convert.ToInt32(Preferences.ElementToStopOn), 1, 9) - 1) * 5;
                }
            }

            return ClaimValue;
        }

        private static long GetTollAvoidanceCost(int Toll, byte AvoidExpensiveLand)
        {
            int PreferenceIndex = Math.Clamp(Convert.ToInt32(AvoidExpensiveLand), 1, 9) - 1;
            int AvoidancePercent = 0;
            if (Toll >= 800)
            {
                AvoidancePercent = ArrayTollAvoidanceFrom800[PreferenceIndex];
            }
            else if (Toll >= 400)
            {
                AvoidancePercent = ArrayTollAvoidanceFrom400[PreferenceIndex];
            }
            else if (Toll >= 240)
            {
                AvoidancePercent = ArrayTollAvoidanceFrom240[PreferenceIndex];
            }

            return Convert.ToInt64(Toll) * AvoidancePercent / 100;
        }
    }
}
