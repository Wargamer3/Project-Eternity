using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish race worked out from its entrants before it is shown (gyoracesim.cpp): the fish swim twice around the pool, change lanes, and push the one beside
    /// them once they have been next to each other for a while.
    /// </summary>
    public class DarkCloud2RaceSimulation
    {
        public const int LaneCount = 6;
        public const float GoalPosition = DarkCloud2RaceSwimmer.GoalPosition;
        private const int StepLimit = 1000;
        private const int StepsAfterGoal = 20;

        private const uint SeedStart = 0x3526D02F;
        private const uint SeedMultiplier = 0x5D588B65;

        private const float FishLength = 0.05f;
        private const float NearDistance = 0.075f;
        private const float AheadDistance = 0.1f;
        private const float BattleSteps = 5f;
        private const float PowerRange = 30f;
        private const int ShuffleCount = 20;
        private const int NoFish = -1;
        private const float WinnerBoost = 0.5f;
        private const float UrgeStep = 0.1f;
        private const int InnerLaneChance = 10;
        private const int OvertakeChance = 75;
        private const int OuterLaneChance = 80;

        public readonly List<DarkCloud2RaceEntrant> ListEntrant;
        private readonly DarkCloud2RaceRandom RaceRandom;
        private readonly List<DarkCloud2RaceSwimmer> ListSwimmer;
        private readonly List<DarkCloud2RaceStep>[] ArrayListStep;

        /// <summary>
        /// The step each fish reaches the goal at, with its fraction.
        /// </summary>
        public readonly float[] ArrayGoalTime;

        public DarkCloud2RaceSimulation(List<DarkCloud2RaceEntrant> ListEntrant)
        {
            this.ListEntrant = ListEntrant;
            RaceRandom = new DarkCloud2RaceRandom(GetSeed(ListEntrant));
            ListSwimmer = new List<DarkCloud2RaceSwimmer>();
            ArrayListStep = new List<DarkCloud2RaceStep>[ListEntrant.Count];
            ArrayGoalTime = new float[ListEntrant.Count];

            float AverageAbility = 0f;
            foreach (DarkCloud2RaceEntrant ActiveEntrant in ListEntrant)
            {
                AverageAbility += ActiveEntrant.Stamina;
                foreach (int ActiveSpeed in ActiveEntrant.ArraySpeed)
                {
                    AverageAbility += ActiveSpeed;
                }
            }

            AverageAbility /= (DarkCloud2RaceEntrant.SpeedCount + 1) * ListEntrant.Count;
            for (int E = 0; E < ListEntrant.Count; ++E)
            {
                ListSwimmer.Add(new DarkCloud2RaceSwimmer(ListEntrant[E], AverageAbility, ListEntrant.Count, RaceRandom));
                ArrayListStep[E] = new List<DarkCloud2RaceStep>();
            }

            Swim();
        }

        /// <summary>
        /// grGyoRaceSimulate: the seed of a race comes from all that its entrants are.
        /// </summary>
        private static uint GetSeed(List<DarkCloud2RaceEntrant> ListEntrant)
        {
            uint Seed = 0;
            uint Factor = SeedStart;
            foreach (DarkCloud2RaceEntrant ActiveEntrant in ListEntrant)
            {
                List<int> ListValue = new List<int>();
                foreach (char ActiveLetter in ActiveEntrant.Name)
                {
                    ListValue.Add(ActiveLetter);
                }

                ListValue.Add(ActiveEntrant.Slot.ItemNumber);
                ListValue.Add(ActiveEntrant.Slot.Fish.Color);
                ListValue.Add(ActiveEntrant.Slot.Fish.Variety);
                ListValue.Add(ActiveEntrant.Power);
                ListValue.Add(ActiveEntrant.Stamina);
                ListValue.AddRange(ActiveEntrant.ArraySpeed);
                ListValue.Add(ActiveEntrant.Tactics);
                ListValue.Add(ActiveEntrant.Lane);
                foreach (int ActiveValue in ListValue)
                {
                    Factor = Factor * SeedMultiplier + 1;
                    Seed += (uint)ActiveValue * Factor;
                }
            }

            return Seed;
        }

        /// <summary>
        /// StepGyoRace.
        /// </summary>
        private void Swim()
        {
            int StepNumber = 0;
            bool IsOver = false;
            while (!IsOver && StepNumber < StepLimit)
            {
                IsOver = true;
                for (int S = 0; S < ListSwimmer.Count; ++S)
                {
                    StepSwimmer(S);
                    if (!ListSwimmer[S].IsGoalReached)
                    {
                        IsOver = false;
                    }
                    else if (ArrayGoalTime[S] == 0f)
                    {
                        ArrayGoalTime[S] = StepNumber - (ListSwimmer[S].Position - GoalPosition) / ListSwimmer[S].Velocity;
                    }
                }

                foreach (DarkCloud2RaceSwimmer ActiveSwimmer in ListSwimmer)
                {
                    ActiveSwimmer.Rank = 1;
                    foreach (DarkCloud2RaceSwimmer OtherSwimmer in ListSwimmer)
                    {
                        if (ActiveSwimmer.Position < OtherSwimmer.Position)
                        {
                            ++ActiveSwimmer.Rank;
                        }
                    }
                }

                QueueLanes();
                StepLanes();
                ++StepNumber;
            }

            for (int E = 0; E <= StepsAfterGoal && StepNumber + E < StepLimit; ++E)
            {
                for (int S = 0; S < ListSwimmer.Count; ++S)
                {
                    StepSwimmer(S);
                }
            }
        }

        private void StepSwimmer(int Swimmer)
        {
            ListSwimmer[Swimmer].Step();
            ArrayListStep[Swimmer].Add(ListSwimmer[Swimmer].GetStep());
        }

        /// <summary>
        /// CollisionFish: a fish cannot go through the one before it in its lane.
        /// </summary>
        private void QueueLanes()
        {
            List<DarkCloud2RaceSwimmer> ListByPlace = new List<DarkCloud2RaceSwimmer>();
            foreach (DarkCloud2RaceSwimmer ActiveSwimmer in ListSwimmer)
            {
                int Place = 0;
                while (Place < ListByPlace.Count
                    && ListByPlace[Place].Position - ListByPlace[Place].Velocity >= ActiveSwimmer.Position - ActiveSwimmer.Velocity)
                {
                    ++Place;
                }

                ListByPlace.Insert(Place, ActiveSwimmer);
            }

            for (int L = 0; L < LaneCount; ++L)
            {
                DarkCloud2RaceSwimmer Ahead = null;
                foreach (DarkCloud2RaceSwimmer ActiveSwimmer in ListByPlace)
                {
                    if (ActiveSwimmer.Lane != L)
                    {
                        continue;
                    }

                    if (Ahead != null)
                    {
                        ActiveSwimmer.Position = Math.Min(ActiveSwimmer.Position, Ahead.Position - FishLength);
                    }

                    Ahead = ActiveSwimmer;
                }
            }
        }

        /// <summary>
        /// LaneBattleStep: in a random order, each fish goes on with its battle, or looks at the lanes beside its own to change or to start one. The lanes are
        /// the ones of the start of the step for all of them.
        /// </summary>
        private void StepLanes()
        {
            List<int>[] ArrayListInLane = new List<int>[LaneCount];
            for (int L = 0; L < LaneCount; ++L)
            {
                ArrayListInLane[L] = new List<int>();
            }

            int[] ArrayOrder = new int[ListSwimmer.Count];
            for (int S = 0; S < ListSwimmer.Count; ++S)
            {
                ArrayOrder[S] = S;
                ArrayListInLane[ListSwimmer[S].Lane].Add(S);
            }

            for (int S = 0; S < ShuffleCount; ++S)
            {
                int First = (RaceRandom.GetNumber() >> 22) % ArrayOrder.Length;
                int Second = (RaceRandom.GetNumber() >> 22) % ArrayOrder.Length;
                int Swapped = ArrayOrder[First];
                ArrayOrder[First] = ArrayOrder[Second];
                ArrayOrder[Second] = Swapped;
            }

            foreach (int ActiveNumber in ArrayOrder)
            {
                DarkCloud2RaceSwimmer Swimmer = ListSwimmer[ActiveNumber];
                bool[] ArrayCrowded = new bool[2];
                int[] ArrayNeighbour = new int[2];
                FindNeighbour(Swimmer, ArrayListInLane, 0, Swimmer.Lane - 1, ArrayCrowded, ArrayNeighbour);
                FindNeighbour(Swimmer, ArrayListInLane, 1, Swimmer.Lane + 1, ArrayCrowded, ArrayNeighbour);
                bool IsFishAhead = false;
                foreach (int OtherNumber in ArrayListInLane[Swimmer.Lane])
                {
                    float Lead = ListSwimmer[OtherNumber].GetLead(Swimmer);
                    if (Lead > 0f && Lead < AheadDistance)
                    {
                        IsFishAhead = true;
                    }
                }

                if (Swimmer.IsInBattle)
                {
                    StepBattle(Swimmer);
                }
                else
                {
                    UpdateUrge(Swimmer, ArrayCrowded);
                }

                if (!Swimmer.IsInBattle)
                {
                    ChangeLane(Swimmer, ActiveNumber, ArrayCrowded, ArrayNeighbour, IsFishAhead);
                }
            }
        }

        private void FindNeighbour(DarkCloud2RaceSwimmer Swimmer, List<int>[] ArrayListInLane, int Side, int Lane, bool[] ArrayCrowded, int[] ArrayNeighbour)
        {
            ArrayCrowded[Side] = false;
            ArrayNeighbour[Side] = NoFish;
            if (Lane < 0 || Lane >= LaneCount)
            {
                return;
            }

            float FarthestLead = 0f;
            foreach (int OtherNumber in ArrayListInLane[Lane])
            {
                float Lead = ListSwimmer[OtherNumber].GetLead(Swimmer);
                if (Math.Abs(Lead) >= NearDistance)
                {
                    continue;
                }

                ArrayCrowded[Side] = true;
                if (Math.Abs(Lead) < FishLength && !ListSwimmer[OtherNumber].IsInBattle && (ArrayNeighbour[Side] == NoFish || FarthestLead < Lead))
                {
                    ArrayNeighbour[Side] = OtherNumber;
                    FarthestLead = Lead;
                }
            }
        }

        /// <summary>
        /// A step of a battle: at its end, the more a fish is stronger, the likelier it leaves the other behind.
        /// </summary>
        private void StepBattle(DarkCloud2RaceSwimmer Swimmer)
        {
            DarkCloud2RaceSwimmer Opponent = ListSwimmer[Swimmer.BattleTarget];
            Swimmer.BattleTime -= 1f;
            float Difference = Math.Min(PowerRange, Math.Max(-PowerRange, Swimmer.Power - Opponent.Power));
            int Chance = Math.Max(1, (int)((Difference + PowerRange) / (2f * PowerRange) * 100f));

            // The battle's strokes, which are only counted.
            RaceRandom.GetNumber();
            if (Swimmer.BattleTime >= 0f)
            {
                return;
            }

            DarkCloud2RaceSwimmer Winner = Opponent;
            DarkCloud2RaceSwimmer Loser = Swimmer;
            if (RaceRandom.IsChanceMet(Chance))
            {
                Winner = Swimmer;
                Loser = Opponent;
            }

            Winner.Boost = WinnerBoost;
            Loser.Boost = -WinnerBoost * WinnerBoost;
            Swimmer.IsInBattle = false;
            Swimmer.BattleTime = 0f;
            Opponent.IsInBattle = false;
            Opponent.BattleTime = 0f;
        }

        /// <summary>
        /// The wish to push another grows with the fish at its sides.
        /// </summary>
        private void UpdateUrge(DarkCloud2RaceSwimmer Swimmer, bool[] ArrayCrowded)
        {
            float Share = UrgeStep * RaceRandom.GetAround(1f, 0.5f);
            float Change = 0f;
            if (ArrayCrowded[0])
            {
                Change += Share;
            }

            if (ArrayCrowded[1])
            {
                Change += Share;
            }

            if (Change == 0f)
            {
                Change = -Share;
            }

            Swimmer.BattleUrge = Math.Max(0f, Swimmer.BattleUrge + Swimmer.Aggression * Change);
        }

        /// <summary>
        /// Now and then toward the inner lane, else out of the way of the fish ahead, else a battle with the one beside it.
        /// </summary>
        private void ChangeLane(DarkCloud2RaceSwimmer Swimmer, int SwimmerNumber, bool[] ArrayCrowded, int[] ArrayNeighbour, bool IsFishAhead)
        {
            if (RaceRandom.IsChanceMet(InnerLaneChance) && !ArrayCrowded[0])
            {
                Swimmer.Lane = Math.Max(0, Swimmer.Lane - 1);
                return;
            }

            if (IsFishAhead && RaceRandom.IsChanceMet(OvertakeChance))
            {
                int Change = 0;
                if (!ArrayCrowded[0] && !ArrayCrowded[1])
                {
                    Change = -1;
                    if (RaceRandom.IsChanceMet(OuterLaneChance))
                    {
                        Change = 1;
                    }
                }
                else if (!ArrayCrowded[0])
                {
                    Change = -1;
                }
                else if (!ArrayCrowded[1])
                {
                    Change = 1;
                }

                Swimmer.Lane = Math.Min(LaneCount - 1, Math.Max(0, Swimmer.Lane + Change));
                if (Change != 0)
                {
                    return;
                }
            }

            if ((ArrayNeighbour[0] == NoFish && ArrayNeighbour[1] == NoFish) || Swimmer.BattleUrge <= 1f)
            {
                return;
            }

            int Target = ArrayNeighbour[0];
            if ((ArrayCrowded[0] && ArrayCrowded[1] && !RaceRandom.IsChanceMet(50)) || !ArrayCrowded[0])
            {
                Target = ArrayNeighbour[1];
            }

            if (Target != NoFish)
            {
                float Speed = Math.Max(Swimmer.Velocity, ListSwimmer[Target].Velocity);
                StartBattle(Swimmer, Target, Speed);
                StartBattle(ListSwimmer[Target], SwimmerNumber, Speed);
            }
        }

        private static void StartBattle(DarkCloud2RaceSwimmer Swimmer, int Opponent, float Speed)
        {
            Swimmer.IsInBattle = true;
            Swimmer.BattleTarget = Opponent;
            Swimmer.BattleUrge = 0f;
            Swimmer.BattleTime = BattleSteps;
            Swimmer.Velocity = Speed;
        }

        /// <summary>
        /// grGetFishProgress: where a fish is at a time in steps. At the end of what was worked out it stays there.
        /// </summary>
        public DarkCloud2RaceStep GetStep(int Entrant, float Time)
        {
            List<DarkCloud2RaceStep> ListStep = ArrayListStep[Entrant];
            int Index = Math.Min((int)Time, ListStep.Count - 1);
            int NextIndex = Math.Min(Index + 1, ListStep.Count - 1);
            float Share = Time - (int)Time;
            DarkCloud2RaceStep Shown = new DarkCloud2RaceStep();
            Shown.State = ListStep[Index].State;
            Shown.Position = ListStep[Index].Position + Share * (ListStep[NextIndex].Position - ListStep[Index].Position);
            Shown.Lane = ListStep[Index].Lane + Share * (ListStep[NextIndex].Lane - ListStep[Index].Lane);
            return Shown;
        }

        /// <summary>
        /// A fish's place in the race, from 0.
        /// </summary>
        public int GetPlace(int Entrant)
        {
            int Place = 0;
            for (int E = 0; E < ArrayGoalTime.Length; ++E)
            {
                if (ArrayGoalTime[E] < ArrayGoalTime[Entrant] || (ArrayGoalTime[E] == ArrayGoalTime[Entrant] && E < Entrant))
                {
                    ++Place;
                }
            }

            return Place;
        }
    }
}
