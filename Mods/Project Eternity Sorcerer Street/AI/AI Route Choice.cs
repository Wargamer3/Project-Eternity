using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Chooses a direction at a crossing. The search goes on past the roll until a route is worth more than its length, so the AI heads for a tower or a castle it cannot reach yet.
    /// </summary>
    public sealed class AIRouteChoice
    {
        private const int CheckpointScore = 110;
        private const int LastCheckpointScore = 200;
        private const int LapScore = 1000;
        private const int GoalScore = 10000;
        private const int ScoreAboveStepsToStop = 300;
        private const int FirstStepUpScore = 3;
        private const int FirstStepRightScore = 2;
        private const int FirstStepDownScore = 1;
        private const int GoldPerPoint = 15;
        private const int NeutralLandScore = 18;
        private const int MultiElementLandScore = 19;
        private const int VacantLandScore = 20;
        private const int SpecialTerrainScore = 5;
        private const int ElementPreferenceScore = 5;
        private const int MorphPreferenceStep = 4;
        private const int WeakCreatureHP = 20;
        private const int LowLandLevel = 2;

        private readonly SorcererStreetMap Map;
        private readonly Player ActivePlayer;
        private readonly PlayerCharacterAIParameters Preferences;
        private readonly int Movement;
        private readonly bool GoalReached;

        public AIRouteChoice(SorcererStreetMap Map, Player ActivePlayer, int Movement)
        {
            this.Map = Map;
            this.ActivePlayer = ActivePlayer;
            this.Movement = Movement;
            Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            GoalReached = Map.HasTeamReachedMagicGoal(ActivePlayer);
        }

        public float GetBestDirectionForAI(Dictionary<float, TerrainSorcererStreet> DicNextTerrain)
        {
            List<AIRoute> ListRoute = new List<AIRoute>();
            foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrainEntry in DicNextTerrain)
            {
                AddRouteForAI(ListRoute, GetRouteForAI(NextTerrainEntry.Value, NextTerrainEntry.Key, NextTerrainEntry.Key, 1, GetFirstStepScoreForAI(NextTerrainEntry.Key), ActivePlayer.ListPassedCheckpoint));
            }

            for (int S = 1; S < Movement; S++)
            {
                ListRoute = GetNextRoutesForAI(ListRoute, S);
            }

            int SquareCount = GetSquareCount();
            int StepCount = Movement;
            AIRoute BestRoute = GetBestRouteForAI(ListRoute, ListRoute[0]);
            while (BestRoute.Score - StepCount < ScoreAboveStepsToStop && StepCount + 1 < SquareCount)
            {
                ListRoute = GetNextRoutesForAI(ListRoute, StepCount);
                StepCount++;
                BestRoute = GetBestRouteForAI(ListRoute, BestRoute);
            }

            return BestRoute.FirstDirection;
        }

        private static AIRoute GetBestRouteForAI(List<AIRoute> ListRoute, AIRoute BestRoute)
        {
            foreach (AIRoute ReachedRoute in ListRoute)
            {
                if (ReachedRoute.Score > BestRoute.Score)
                {
                    BestRoute = ReachedRoute;
                }
            }

            return BestRoute;
        }

        private List<AIRoute> GetNextRoutesForAI(List<AIRoute> ListRoute, int StepCount)
        {
            List<AIRoute> ListNextRoute = new List<AIRoute>();
            foreach (AIRoute PreviousRoute in ListRoute)
            {
                //A route that was stopped before the end of the roll waits there for the others.
                if (PreviousRoute.StepCount > StepCount)
                {
                    AddRouteForAI(ListNextRoute, PreviousRoute);
                    continue;
                }

                Dictionary<float, TerrainSorcererStreet> DicNextTerrain = ActionPanelMovementPhase.GetNextTerrains(Map, PreviousRoute.Terrain.WorldPosition, PreviousRoute.Heading, false);
                foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrainEntry in DicNextTerrain)
                {
                    AddRouteForAI(ListNextRoute,
                        GetRouteForAI(NextTerrainEntry.Value, NextTerrainEntry.Key, PreviousRoute.FirstDirection, StepCount + 1, PreviousRoute.Score, PreviousRoute.ListPassedCheckpoint));
                }
            }

            return ListNextRoute;
        }

        private static void AddRouteForAI(List<AIRoute> ListRoute, AIRoute NewRoute)
        {
            for (int R = 0; R < ListRoute.Count; R++)
            {
                AIRoute KnownRoute = ListRoute[R];
                if (KnownRoute.Terrain == NewRoute.Terrain && KnownRoute.Heading == NewRoute.Heading && KnownRoute.StepCount == NewRoute.StepCount)
                {
                    if (NewRoute.Score > KnownRoute.Score)
                    {
                        ListRoute[R] = NewRoute;
                    }

                    return;
                }
            }

            ListRoute.Add(NewRoute);
        }

        private AIRoute GetRouteForAI(TerrainSorcererStreet Terrain, float Heading, float FirstDirection, int StepCount, int Score, List<SorcererStreetMap.Checkpoints> ListPassedCheckpoint)
        {
            bool StopsHere = StepCount == Movement;
            if (ActionPanelMovementPhase.HasForcedStop(Terrain))
            {
                StopsHere = true;
                StepCount = Math.Max(StepCount, Movement);
            }

            if (StepCount <= Movement)
            {
                Score += Convert.ToInt32(Terrain.GetArrivalValueForAI(ActivePlayer, ActivePlayer.TurnRoll) / GoldPerPoint);
            }

            if (TowerTerrain.TryGetCheckpoint(Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex], out SorcererStreetMap.Checkpoints ReachedCheckpoint))
            {
                if (GoalReached && !Map.HasCastle)
                {
                    Score += GoalScore;
                }
                else if (!ListPassedCheckpoint.Contains(ReachedCheckpoint))
                {
                    ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>(ListPassedCheckpoint);
                    ListPassedCheckpoint.Add(ReachedCheckpoint);
                    Score += CheckpointScore;
                    if (HasEveryCheckpoint(ListPassedCheckpoint))
                    {
                        Score += LastCheckpointScore;
                        if (!Map.HasCastle)
                        {
                            Score += LapScore;
                            ListPassedCheckpoint.Clear();
                        }
                    }
                }
            }
            else if (Terrain is CastleTerrain)
            {
                if (GoalReached)
                {
                    Score += GoalScore;
                }
                else if (HasEveryCheckpoint(ListPassedCheckpoint))
                {
                    Score += LapScore;
                    ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
                }
            }

            int MovementRemaining = 1;
            if (StopsHere)
            {
                MovementRemaining = 0;
            }

            TerrainSorcererStreet Destination = Terrain.GetTransportDestination(Map, MovementRemaining, out float TransportHeading);
            if (Destination != null)
            {
                return new AIRoute(Destination, TransportHeading, FirstDirection, StepCount, Score, ListPassedCheckpoint);
            }

            if (StopsHere)
            {
                Score += GetLandingScoreForAI(Terrain);
            }

            return new AIRoute(Terrain, Heading, FirstDirection, StepCount, Score, ListPassedCheckpoint);
        }

        private static int GetFirstStepScoreForAI(float Direction)
        {
            if (Direction == DirectionUp)
            {
                return FirstStepUpScore;
            }

            if (Direction == DirectionRight)
            {
                return FirstStepRightScore;
            }

            if (Direction == DirectionDown)
            {
                return FirstStepDownScore;
            }

            return 0;
        }

        private bool HasEveryCheckpoint(List<SorcererStreetMap.Checkpoints> ListPassedCheckpoint)
        {
            foreach (SorcererStreetMap.Checkpoints RequiredCheckpoint in Map.ListCheckpoint)
            {
                if (!ListPassedCheckpoint.Contains(RequiredCheckpoint))
                {
                    return false;
                }
            }

            return true;
        }

        private int GetSquareCount()
        {
            int SquareCount = 0;
            foreach (TerrainSorcererStreet BoardSquare in Map.GetBoardSquares())
            {
                if (BoardSquare.TerrainTypeIndex != 0)
                {
                    SquareCount++;
                }
            }

            return SquareCount;
        }

        private int GetLandingScoreForAI(TerrainSorcererStreet Terrain)
        {
            int LandingScore = 0;
            if (Terrain.Enchant != null)
            {
                LandingScore += Convert.ToInt32(SpellBoardValue.GetLandEnchantValueForAI(Map, ActivePlayer, Terrain.Enchant) / GoldPerPoint);
            }

            if ((Terrain is FortuneTellerTerrain || Terrain is SpellCircleTerrain || Terrain is SiegeTowerTerrain) && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                return LandingScore + SpecialTerrainScore;
            }

            if (ActionPanelCreatureCardSelectionPhase.AllowsSummoning(Map, Terrain))
            {
                return LandingScore + GetVacantLandScoreForAI(Terrain);
            }

            if (Terrain.DefendingCreature != null && Terrain.PlayerOwner.TeamIndex != ActivePlayer.TeamIndex)
            {
                return LandingScore - GetTollScoreForAI(Terrain);
            }

            return LandingScore;
        }

        private int GetTollScoreForAI(TerrainSorcererStreet Terrain)
        {
            int Toll = ActionPanelPayTollPhase.GetToll(ActivePlayer, Terrain);
            int TollScore = Toll / GoldPerPoint;
            if (Toll > Map.DicTeam[ActivePlayer.TeamIndex].TotalMagic || RandomHelper.Next(100) < AIMovementForecast.GetTollAvoidancePercentForAI(Toll, Preferences.AvoidExpensiveLand))
            {
                TollScore += Toll;
            }

            return TollScore;
        }

        private int GetVacantLandScoreForAI(TerrainSorcererStreet Terrain)
        {
            int PlayableCreatureCount = 0;
            bool HasAffordableElement = false;
            bool HasAffordableMatch = false;
            string TerrainType = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
            List<CreatureCard.ElementalAffinity> ListPlayableElement = new List<CreatureCard.ElementalAffinity>();
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(C);
                if (HandCreature == null || !ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, HandCreature, Terrain))
                {
                    continue;
                }

                PlayableCreatureCount++;
                if (HandCreature.MaxHP <= WeakCreatureHP)
                {
                    continue;
                }

                CardAbilities Abilities = HandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
                bool KeepsGoldReserve = ActivePlayer.Gold - ActivePlayer.GetFinalCardCost(HandCreature, Map) > Preferences.GetGoldReserve();
                foreach (CreatureCard.ElementalAffinity CreatureElement in Abilities.ArrayElementAffinity)
                {
                    if (CreatureElement == CreatureCard.ElementalAffinity.Neutral)
                    {
                        continue;
                    }

                    HasAffordableElement |= KeepsGoldReserve;
                    if (!ListPlayableElement.Contains(CreatureElement))
                    {
                        ListPlayableElement.Add(CreatureElement);
                    }
                }

                HasAffordableMatch |= KeepsGoldReserve && BattleTerrainBonuses.HasMatchingElement(Abilities, TerrainType);
            }

            if (PlayableCreatureCount == 0)
            {
                return 0;
            }

            int ElementPreference = Math.Clamp(Convert.ToInt32(Preferences.ElementToStopOn), 1, 9) - 1;
            int VacantScore = 0;
            if (Terrain.LandLevel > LowLandLevel)
            {
                VacantScore = Terrain.CalculateValue(1) / 2;
            }

            switch (TerrainType)
            {
                case TerrainSorcererStreet.NeutralElement:
                    return VacantScore + NeutralLandScore * PlayableCreatureCount;

                case TerrainSorcererStreet.MultiElement:
                    return VacantScore + MultiElementLandScore * PlayableCreatureCount;

                case TerrainSorcererStreet.MorphElement:
                    int CreatureScore = VacantLandScore;
                    if (HasAffordableElement)
                    {
                        CreatureScore += ListPlayableElement.Count * ElementPreference / MorphPreferenceStep * MorphPreferenceStep;
                    }

                    return VacantScore + CreatureScore * PlayableCreatureCount;

                default:
                    VacantScore += VacantLandScore;
                    if (HasAffordableMatch)
                    {
                        VacantScore += ElementPreference * ElementPreferenceScore;
                    }

                    return VacantScore;
            }
        }
    }
}
