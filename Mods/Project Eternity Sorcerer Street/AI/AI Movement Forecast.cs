using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIMovementForecast
    {

        [Flags]
        private enum CheckpointFlags { None = 0, North = 1, South = 2, West = 4, East = 8 }

        private static readonly int[] ArrayTollAvoidanceFrom240 = new int[]
        { 0, 0, 0, 0, 20, 40, 60, 80, 100 };
        private static readonly int[] ArrayTollAvoidanceFrom400 = new int[]
        { 0, 0, 0, 20, 40, 60, 80, 100, 100 };
        private static readonly int[] ArrayTollAvoidanceFrom800 = new int[]
        { 0, 25, 50, 75, 100, 100, 100, 100, 100 };

        private readonly SorcererStreetMap Map;
        private readonly Player ActivePlayer;
        private readonly int ActivePlayerIndex;
        private readonly CheckpointFlags PassedCheckpoints;
        private readonly CheckpointFlags RequiredCheckpoints;
        private readonly Dictionary<RouteStep, long> DicRouteValue;
        private readonly Dictionary<TerrainSorcererStreet, long> DicLandingValue;
        private readonly Dictionary<TerrainSorcererStreet, decimal> DicStopChanceByLand;

        private readonly struct RouteStep : IEquatable<RouteStep>
        {
            public readonly TerrainSorcererStreet Terrain;
            public readonly float Direction;
            public readonly int StepsLeft;
            public readonly CheckpointFlags PassedCheckpoints;
            public readonly float PaidTollMultiplier;
            public readonly int Roll;

            public RouteStep(TerrainSorcererStreet Terrain, float Direction, int StepsLeft, CheckpointFlags PassedCheckpoints, float PaidTollMultiplier, int Roll)
            {
                this.Terrain = Terrain;
                this.Direction = Direction;
                this.StepsLeft = StepsLeft;
                this.PassedCheckpoints = PassedCheckpoints;
                this.PaidTollMultiplier = PaidTollMultiplier;
                this.Roll = Roll;
            }

            public bool Equals(RouteStep Other)
            {
                return object.ReferenceEquals(Terrain, Other.Terrain) && Direction.Equals(Other.Direction) && StepsLeft == Other.StepsLeft && PassedCheckpoints == Other.PassedCheckpoints
                    && PaidTollMultiplier.Equals(Other.PaidTollMultiplier) && Roll == Other.Roll;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int Hash = Terrain.GetHashCode();
                    Hash = Hash * 397 ^ Direction.GetHashCode();
                    Hash = Hash * 397 ^ StepsLeft;
                    Hash = Hash * 397 ^ PassedCheckpoints.GetHashCode();
                    Hash = Hash * 397 ^ PaidTollMultiplier.GetHashCode();
                    return Hash * 397 ^ Roll;
                }
            }
        }

        public AIMovementForecast(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            DicRouteValue = new Dictionary<RouteStep, long>();
            DicLandingValue = new Dictionary<TerrainSorcererStreet, long>();
            DicStopChanceByLand = new Dictionary<TerrainSorcererStreet, decimal>();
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
            return GetBestDirection(DicNextTerrain, Movement, GetCurrentPaidTollMultiplierForAI(), ActivePlayer.TurnRoll, out BestValue);
        }

        private float GetBestDirection(Dictionary<float, TerrainSorcererStreet> DicNextTerrain, int Movement, float PaidTollMultiplier, int Roll, out long BestValue)
        {
            BestValue = long.MinValue;
            float BestDirection = DirectionNone;
            foreach (KeyValuePair<float, TerrainSorcererStreet> NextRouteEntry in DicNextTerrain)
            {
                RouteStep Step = new RouteStep(NextRouteEntry.Value, NextRouteEntry.Key, Movement - 1, PassedCheckpoints, PaidTollMultiplier, Roll);
                long RouteValue = GetRouteValue(Step);
                if (RouteValue > BestValue || (RouteValue == BestValue && NextRouteEntry.Key == ActivePlayer.GamePiece.Direction))
                {
                    BestValue = RouteValue;
                    BestDirection = NextRouteEntry.Key;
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
            float PaidTollMultiplier = GetPaidTollMultiplierForAI(Abilities);
            decimal TotalValue = 0;
            int TotalCombinationCount = 0;
            for (int R = MinimumRoll; R <= MaximumRoll; R++)
            {
                decimal RollValue = GetRollValue(R, Abilities.Backward, PlayerPosition, TravelDirection, PaidTollMultiplier);
                if (Abilities.ChooseMovementDirection)
                {
                    decimal ForwardValue = GetRollValue(R, false, PlayerPosition, TravelDirection, PaidTollMultiplier);
                    decimal BackwardValue = GetRollValue(R, true, PlayerPosition, TravelDirection, PaidTollMultiplier);
                    RollValue = (ForwardValue + BackwardValue) / 2;
                }

                int CombinationCount = ActionPanelRollDicePhase.GetRollCombinationCount(Map, Abilities, R);
                TotalValue += RollValue * CombinationCount;
                TotalCombinationCount += CombinationCount;
            }

            return TotalValue / TotalCombinationCount;
        }

        public decimal GetExpectedTransportValue(IReadOnlyList<TerrainSorcererStreet> ListDestination)
        {
            decimal TotalValue = 0;
            foreach (TerrainSorcererStreet Destination in ListDestination)
            {
                TotalValue += GetImmediateLandingValue(Destination);
            }
            return TotalValue / ListDestination.Count;
        }

        public long GetImmediateLandingValue(TerrainSorcererStreet Terrain)
        {
            return GetRouteValue(new RouteStep(Terrain, DirectionNone, 0, PassedCheckpoints, GetCurrentPaidTollMultiplierForAI(), ActivePlayer.TurnRoll));
        }

        private float GetCurrentPaidTollMultiplierForAI()
        {
            return GetPaidTollMultiplierForAI(ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant));
        }

        private static float GetPaidTollMultiplierForAI(Player.PlayerAbilities Abilities)
        {
            if (Abilities.TollProtection)
            {
                return 0;
            }

            return Abilities.PaidTollMultiplier;
        }

        private long GetRollValue(int Movement, bool Backward, Vector3 PlayerPosition, float TravelDirection, float PaidTollMultiplier)
        {
            TerrainSorcererStreet CurrentTerrain = Map.GetTerrain(PlayerPosition);
            if (Backward && TravelDirection != DirectionNone)
            {
                TravelDirection = (TravelDirection + 180) % 360;
            }

            if (Movement == 0)
            {
                return GetRouteValue(new RouteStep(CurrentTerrain, TravelDirection, 0, PassedCheckpoints, PaidTollMultiplier, Movement));
            }

            Dictionary<float, TerrainSorcererStreet> DicNextTerrain = ActionPanelMovementPhase.GetNextTerrains(Map, PlayerPosition, TravelDirection, false);
            if (DicNextTerrain.Count == 0)
            {
                return GetRouteValue(new RouteStep(CurrentTerrain, TravelDirection, 0, PassedCheckpoints, PaidTollMultiplier, Movement));
            }

            //Moving backward starts with the square behind the piece. The player only chooses when there is none.
            if (Backward && DicNextTerrain.TryGetValue(TravelDirection, out TerrainSorcererStreet NextTerrain))
            {
                return GetRouteValue(new RouteStep(NextTerrain, TravelDirection, Movement - 1, PassedCheckpoints, PaidTollMultiplier, Movement));
            }

            GetBestDirection(DicNextTerrain, Movement, PaidTollMultiplier, Movement, out long BestValue);
            return BestValue;
        }

        private long GetRouteValue(RouteStep Step)
        {
            if (DicRouteValue.TryGetValue(Step, out long CachedValue))
            {
                return CachedValue;
            }

            TerrainSorcererStreet Terrain = Step.Terrain;
            CheckpointFlags PassedCheckpoints = Step.PassedCheckpoints;
            long RouteValue = Terrain.GetArrivalValueForAI(ActivePlayer, Step.Roll);
            if (Terrain is TowerTerrain && TowerTerrain.TryGetCheckpoint(Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex], out SorcererStreetMap.Checkpoints Checkpoint))
            {
                CheckpointFlags CheckpointFlag = GetCheckpointFlagForAI(Checkpoint);
                CheckpointFlags ReachedCheckpoints = PassedCheckpoints | CheckpointFlag;
                if (!Map.HasCastle && ReachedCheckpoints.HasFlag(RequiredCheckpoints))
                {
                    RouteValue += SpellBoardValue.GetNextLapBonus(Map, ActivePlayer);
                    PassedCheckpoints = CheckpointFlags.None;
                }
                else if (!PassedCheckpoints.HasFlag(CheckpointFlag))
                {
                    RouteValue += TowerTerrain.GetCheckpointBonus(Map, ActivePlayer);
                    if (RequiredCheckpoints.HasFlag(CheckpointFlag))
                    {
                        RouteValue += Map.MagicGainPerLap / Map.GetLapStopCount();
                    }
                    PassedCheckpoints = ReachedCheckpoints;
                }
            }
            else if (Terrain is CastleTerrain && PassedCheckpoints.HasFlag(RequiredCheckpoints))
            {
                RouteValue += ActionPanelCastlePhase.GetLapBonus(Map, ActivePlayer, ActivePlayer.CompletedLaps + 1, out _, out _, out _);
                PassedCheckpoints = CheckpointFlags.None;
            }

            int MovementRemaining = Step.StepsLeft;
            float Heading = Step.Direction;
            if (ActionPanelMovementPhase.HasForcedStop(Terrain))
            {
                MovementRemaining = 0;
            }

            TerrainSorcererStreet Destination = Terrain.GetTransportDestination(Map, MovementRemaining, out float TransportHeading);
            if (Destination != null)
            {
                Terrain = Destination;
                Heading = TransportHeading;
            }

            if (MovementRemaining <= 0)
            {
                if (Destination == null)
                {
                    RouteValue += GetCachedLandingValue(Terrain, Step.PaidTollMultiplier);
                }
            }
            else
            {
                Dictionary<float, TerrainSorcererStreet> DicNextStep = ActionPanelMovementPhase.GetNextTerrains(Map, Terrain.WorldPosition, Heading, false);
                if (DicNextStep.Count == 0)
                {
                    if (Destination == null)
                    {
                        RouteValue += GetCachedLandingValue(Terrain, Step.PaidTollMultiplier);
                    }
                }
                else
                {
                    long BestContinuation = long.MinValue;
                    foreach (KeyValuePair<float, TerrainSorcererStreet> NextRouteEntry in DicNextStep)
                    {
                        RouteStep NextStep = new RouteStep(NextRouteEntry.Value, NextRouteEntry.Key, MovementRemaining - 1, PassedCheckpoints, Step.PaidTollMultiplier, Step.Roll);
                        BestContinuation = Math.Max(BestContinuation, GetRouteValue(NextStep));
                    }
                    RouteValue += BestContinuation;
                }
            }

            DicRouteValue.Add(Step, RouteValue);
            return RouteValue;
        }

        private long GetCachedLandingValue(TerrainSorcererStreet Terrain, float PaidTollMultiplier)
        {
            if (!DicLandingValue.TryGetValue(Terrain, out long LandingValue))
            {
                LandingValue = GetLandingValue(Terrain);
                if (Terrain.Enchant != null)
                {
                    LandingValue += SpellBoardValue.GetLandEnchantValueForAI(Map, ActivePlayer, Terrain.Enchant);
                }

                DicLandingValue.Add(Terrain, LandingValue);
            }
            return LandingValue - GetTollCostForAI(Terrain, PaidTollMultiplier);
        }

        private long GetLandingValue(TerrainSorcererStreet Terrain)
        {
            if ((Terrain is FortuneTellerTerrain || Terrain is SpellCircleTerrain || Terrain is SiegeTowerTerrain) && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                return 5;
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

                ActionPanelPayTollPhase.GetBestInvasionForAI(Map, ActivePlayerIndex, Terrain, null, out long InvasionGain);
                return InvasionGain;
            }

            int HandIndex = ActionPanelCreatureCardSelectionPhase.GetBestSummonForAI(Map, ActivePlayer, Terrain, out long ClaimValue);
            if (HandIndex < ActivePlayer.ListCardInHand.Count)
            {
                CreatureCard Creature = ActivePlayer.GetCreatureInHand(HandIndex);
                string TerrainType = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
                if (BattleTerrainBonuses.HasMatchingElement(Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), TerrainType))
                {
                    ClaimValue += (Math.Clamp(Convert.ToInt32(Preferences.ElementToStopOn), 1, 9) - 1) * 5;
                }
            }

            return ClaimValue;
        }

        /// <summary>
        /// Chance that the player's next roll ends on the land, when every road is as likely as the others.
        /// </summary>
        public decimal GetStopChance(TerrainSorcererStreet Land)
        {
            if (DicStopChanceByLand.Count == 0)
            {
                Player.PlayerAbilities Abilities = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                ActionPanelRollDicePhase.GetDiceRange(Map, Abilities, out int MinimumRoll, out int MaximumRoll);
                TerrainSorcererStreet CurrentLand = Map.GetTerrain(ActivePlayer.GamePiece.Position);
                int TotalCombinationCount = 0;
                for (int R = MinimumRoll; R <= MaximumRoll; R++)
                {
                    TotalCombinationCount += ActionPanelRollDicePhase.GetRollCombinationCount(Map, Abilities, R);
                }

                for (int R = MinimumRoll; R <= MaximumRoll; R++)
                {
                    decimal RollChance = Convert.ToDecimal(ActionPanelRollDicePhase.GetRollCombinationCount(Map, Abilities, R)) / TotalCombinationCount;
                    AddStopChance(CurrentLand, ActivePlayer.GamePiece.Direction, R, RollChance);
                }
            }

            DicStopChanceByLand.TryGetValue(Land, out decimal StopChance);
            return StopChance;
        }

        private void AddStopChance(TerrainSorcererStreet Land, float Direction, int StepsLeft, decimal RoadChance)
        {
            Dictionary<float, TerrainSorcererStreet> DicNextLand = ActionPanelMovementPhase.GetNextTerrains(Map, Land.WorldPosition, Direction, false);
            if (StepsLeft == 0 || DicNextLand.Count == 0)
            {
                DicStopChanceByLand.TryGetValue(Land, out decimal StopChance);
                DicStopChanceByLand[Land] = StopChance + RoadChance;
                return;
            }

            foreach (KeyValuePair<float, TerrainSorcererStreet> NextLandEntry in DicNextLand)
            {
                AddStopChance(NextLandEntry.Value, NextLandEntry.Key, StepsLeft - 1, RoadChance / DicNextLand.Count);
            }
        }

        private long GetTollCostForAI(TerrainSorcererStreet Terrain, float PaidTollMultiplier)
        {
            if (!(Terrain is ElementalTerrain) || Terrain.DefendingCreature == null || Terrain.PlayerOwner.TeamIndex == ActivePlayer.TeamIndex)
            {
                return 0;
            }

            PlayerCharacterAIParameters Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            int Toll = ActionPanelPayTollPhase.GetToll(PaidTollMultiplier, Terrain, Terrain.PlayerOwner, Terrain.DefendingCreature);
            return Toll + GetTollAvoidanceCost(Toll, Preferences.AvoidExpensiveLand);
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
