using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish while its race is worked out (RACE_FISH_PARAM): what its entrant's abilities, kind, name and tactics make of it, and its swim step by step.
    /// </summary>
    public class DarkCloud2RaceSwimmer
    {
        /// <summary>
        /// What a kind of fish makes of its abilities, in percents (fish_data): battle, stamina, the three speeds, and the colour that suits it.
        /// </summary>
        private const int KindPower = 1;
        private const int KindStamina = 2;
        private const int KindSpeed = 3;
        private const int KindColor = 6;
        private static readonly int[][] ArrayKind =
            {
                new int[] { 310, 100, 100, 100, 100, 100, 14 }, new int[] { 320, 98, 102, 98, 102, 100, 1 }, new int[] { 321, 104, 100, 100, 98, 98, 2 },
                new int[] { 322, 98, 100, 100, 102, 100, 3 }, new int[] { 323, 102, 102, 96, 102, 100, 4 }, new int[] { 324, 102, 98, 98, 100, 102, 9 },
                new int[] { 325, 100, 104, 100, 100, 102, 18 }, new int[] { 326, 95, 98, 100, 98, 100, 5 }, new int[] { 327, 105, 98, 98, 98, 98, 16 },
                new int[] { 328, 90, 105, 105, 102, 102, 8 }, new int[] { 329, 98, 100, 98, 98, 100, 10 }, new int[] { 330, 96, 100, 105, 95, 98, 11 },
                new int[] { 331, 95, 98, 98, 96, 102, 12 }, new int[] { 332, 105, 98, 102, 98, 100, 13 }, new int[] { 333, 102, 98, 102, 100, 96, 17 },
                new int[] { 334, 100, 102, 98, 96, 102, 15 }, new int[] { 335, 96, 98, 102, 100, 98, 6 }, new int[] { 336, 105, 105, 98, 98, 104, 7 }
            };

        private const int DivisionCount = 5;
        private static readonly float[] ArrayDivisionEnd = { 2f, 6f, 10f, 14f, 16f };
        private static readonly float[] ArrayDivisionLength = { 2f, 4f, 4f, 4f, 2f };
        private const float SuitedRate = 1.1f;

        /// <summary>
        /// The order of the figures in ArrayFigure: stamina, the three speeds, battle, then how readily the fish pushes another.
        /// </summary>
        private const int FigureStamina = 0;
        private const int FigureStart = 1;
        private const int FigureMiddle = 2;
        private const int FigureEnd = 3;
        private const int FigurePower = 4;
        private const int FigureAggression = 5;
        private const int FigureCount = 6;

        private const float NameRange = 0.03f;
        private const uint NameMultiplier = 0x5D588B65;
        private const float NameModulus = 4294967296f;
        private const int NameRounds = 1000;
        private const int NameSamples = 12;
        private const float NoiseShare = 0.25f;
        private const float SmallestNoise = 6.25f;

        /// <summary>
        /// The tactics chosen with the tank the fish was made ready in.
        /// </summary>
        private const int TacticCalm = 0;
        private const int TacticFree = 1;
        private const int TacticStart = 2;
        private const int TacticEnd = 3;
        private const int TacticFierce = 4;
        private const int TacticMiddle = 5;
        public const int TacticCount = 6;

        /// <summary>
        /// The natures of a fish (grCHARA_BONUS_TYPE): faster in front, faster behind, the same anywhere, or at random.
        /// </summary>
        public const int NatureFront = 0;
        public const int NatureBack = 1;
        public const int NatureNone = 2;
        public const int NatureRandom = 3;
        private const float NatureRange = 0.01f;

        private const float BaseSpeed = 0.1f;
        private const float SpeedRate = 0.0002f;
        private const float PullToSpeed = 0.016f;
        private const float BoostRate = 1.25f;
        private const float BoostFade = 0.05f;
        private const float StepRate = 0.0016f;
        private const float LowestVelocity = 0.01f;
        public const float GoalPosition = 16f;

        public readonly DarkCloud2RaceEntrant Entrant;
        private readonly DarkCloud2RaceRandom RaceRandom;
        private readonly float[] ArrayFigure;
        private readonly float[] ArraySpeed;
        private readonly float[] ArrayAcceleration;
        private readonly float[] ArrayRankRate;

        public float Velocity;
        public float Position;
        public int Lane;
        public bool IsInBattle;
        public int BattleTarget;
        public float BattleUrge;
        public float BattleTime;
        public float Boost;
        public bool IsGoalReached;

        /// <summary>
        /// Its place from 1, or 0 before the first step.
        /// </summary>
        public int Rank;

        /// <summary>
        /// SetRaceFishParam. AverageAbility is the average of every entrant's stamina and speeds.
        /// </summary>
        public DarkCloud2RaceSwimmer(DarkCloud2RaceEntrant Entrant, float AverageAbility, int EntrantCount, DarkCloud2RaceRandom RaceRandom)
        {
            this.Entrant = Entrant;
            this.RaceRandom = RaceRandom;
            ArrayFigure = new float[FigureCount];
            ArraySpeed = new float[DivisionCount];
            ArrayAcceleration = new float[DivisionCount];
            ArrayRankRate = new float[EntrantCount];
            SetFigures(AverageAbility);
            SetTactics();
            SetRankRates();

            float HalfMiddle = 0.5f * ArrayFigure[FigureMiddle];
            ArraySpeed[0] = ArrayFigure[FigureStart];
            ArraySpeed[1] = (ArrayFigure[FigureStart] + HalfMiddle) / 1.5f;
            ArraySpeed[2] = ArrayFigure[FigureMiddle];
            ArraySpeed[3] = (ArrayFigure[FigureEnd] + HalfMiddle) / 1.5f;
            ArraySpeed[4] = ArrayFigure[FigureEnd];
            for (int D = 0; D < DivisionCount; ++D)
            {
                ArrayAcceleration[D] = ArrayFigure[FigureStamina] / DivisionCount / (10f * ArrayDivisionLength[D]);
            }

            for (int D = 0; D < DivisionCount; ++D)
            {
                ArraySpeed[D] = Math.Max(0f, ArraySpeed[D] * RaceRandom.GetAround(1f, 0.5f));
                ArrayAcceleration[D] = Math.Max(0f, ArrayAcceleration[D] * RaceRandom.GetAround(1f, 0.5f));
            }

            Velocity = Math.Max(0f, RaceRandom.GetAround(0.02f, 0.02f));
            Position = 0f;
            Lane = Entrant.Lane;
            IsInBattle = false;
            BattleTarget = 0;
            BattleUrge = 0f;
            BattleTime = 0f;
            Boost = 0f;
            Rank = 0;
            IsGoalReached = false;
        }

        public float Power
        {
            get
            {
                return ArrayFigure[FigurePower];
            }
        }

        public float Aggression
        {
            get
            {
                return ArrayFigure[FigureAggression];
            }
        }

        /// <summary>
        /// FishModifyParam: the abilities as the kind, a colour that suits it and the name change them, with some luck.
        /// </summary>
        private void SetFigures(float AverageAbility)
        {
            ArrayFigure[FigureStamina] = Entrant.Stamina;
            for (int S = 0; S < DarkCloud2RaceEntrant.SpeedCount; ++S)
            {
                ArrayFigure[FigureStart + S] = Entrant.ArraySpeed[S];
            }

            ArrayFigure[FigurePower] = Entrant.Power;
            foreach (int[] ActiveKind in ArrayKind)
            {
                if (ActiveKind[0] == Entrant.Slot.ItemNumber)
                {
                    SetKind(ActiveKind);
                }
            }

            uint Seed = GetNameSeed();
            for (int F = 0; F <= FigurePower; ++F)
            {
                float Total = 0f;
                for (int S = 0; S < NameSamples; ++S)
                {
                    Seed = Seed * NameMultiplier + 1;
                    Total += Seed / NameModulus;
                }

                ArrayFigure[F] *= 1f + (Total - NameSamples / 2) * NameRange;
            }

            float Noise = Math.Max(SmallestNoise, NoiseShare * AverageAbility);
            for (int F = 0; F < FigurePower; ++F)
            {
                ArrayFigure[F] = Math.Max(0f, ArrayFigure[F] + Math.Abs(Noise * RaceRandom.GetNormal()));
            }

            ArrayFigure[FigureAggression] = RaceRandom.GetAround(0.5f, 0.5f);
        }

        private void SetKind(int[] Kind)
        {
            ArrayFigure[FigureStamina] *= Kind[KindStamina] / 100f;
            for (int S = 0; S < DarkCloud2RaceEntrant.SpeedCount; ++S)
            {
                ArrayFigure[FigureStart + S] *= Kind[KindSpeed + S] / 100f;
            }

            ArrayFigure[FigurePower] *= Kind[KindPower] / 100f;
            if (Kind[KindColor] == Entrant.Slot.Fish.Color)
            {
                for (int F = 0; F <= FigurePower; ++F)
                {
                    ArrayFigure[F] *= SuitedRate;
                }
            }
        }

        private uint GetNameSeed()
        {
            uint Seed = 1;
            int Shift = 0;
            foreach (char ActiveLetter in Entrant.Name)
            {
                Seed += (uint)ActiveLetter << Shift;
                Shift = (Shift + 4) % 28;
            }

            if (Seed == 0)
            {
                Seed = 1;
            }

            for (int R = 0; R < NameRounds; ++R)
            {
                Seed = Seed * NameMultiplier + 1;
            }

            return Seed;
        }

        private void MultiplySpeeds(float Rate)
        {
            for (int S = 0; S < DarkCloud2RaceEntrant.SpeedCount; ++S)
            {
                ArrayFigure[FigureStart + S] *= Rate;
            }
        }

        /// <summary>
        /// The end of FishModifyParam: what the tactics give to a part of the course they take from the others.
        /// </summary>
        private void SetTactics()
        {
            switch (Entrant.Tactics)
            {
                case TacticCalm:
                    ArrayFigure[FigureAggression] -= 0.5f;
                    MultiplySpeeds(RaceRandom.GetAround(1f, 0.1f));
                    break;

                case TacticFree:
                    MultiplySpeeds(RaceRandom.GetAround(1f, 0.2f));
                    break;

                case TacticStart:
                    ArrayFigure[FigureAggression] -= 0.3f;
                    ArrayFigure[FigureStart] *= RaceRandom.GetAround(1.5f, 0.2f);
                    ArrayFigure[FigureMiddle] *= 0.873f;
                    ArrayFigure[FigureEnd] *= 0.5f;
                    break;

                case TacticEnd:
                    ArrayFigure[FigureAggression] += 0.2f;
                    ArrayFigure[FigureStart] *= 0.8f;
                    ArrayFigure[FigureMiddle] *= 0.8f;
                    ArrayFigure[FigureEnd] *= RaceRandom.GetAround(1.8f, 0.4f);
                    break;

                case TacticFierce:
                    ArrayFigure[FigureAggression] += 0.5f;
                    MultiplySpeeds(RaceRandom.GetAround(1f, 0.2f));
                    break;

                case TacticMiddle:
                    ArrayFigure[FigureAggression] += 0.1f;
                    ArrayFigure[FigureStart] *= 0.8f;
                    ArrayFigure[FigureMiddle] *= RaceRandom.GetAround(1.3f, 0.3f);
                    ArrayFigure[FigureEnd] *= 0.8f;
                    break;
            }

            for (int F = 0; F < FigurePower; ++F)
            {
                ArrayFigure[F] = Math.Max(0f, ArrayFigure[F]);
            }
        }

        /// <summary>
        /// CharacterBonus: how the fish's nature changes its top speed from the first place to the last. The first place itself gains nothing.
        /// </summary>
        private void SetRankRates()
        {
            float Front = 1f;
            float Back = 1f;
            float Amount;
            switch (Entrant.Slot.Fish.Variety)
            {
                case NatureFront:
                    Amount = Math.Abs(RaceRandom.GetAround(0f, NatureRange));
                    Front = 1f + Amount;
                    Back = 1f - Amount;
                    break;

                case NatureBack:
                    Amount = Math.Abs(RaceRandom.GetAround(0f, NatureRange));
                    Front = 1f - 0.2f * Amount;
                    Back = 1f + Amount;
                    break;

                case NatureRandom:
                    Front = RaceRandom.GetAround(1f, NatureRange);
                    Back = RaceRandom.GetAround(1f, NatureRange);
                    break;
            }

            for (int R = 1; R < ArrayRankRate.Length; ++R)
            {
                ArrayRankRate[R] = Front - R / (float)(ArrayRankRate.Length - 1) * (Front - Back);
            }

            ArrayRankRate[0] = 1f;
        }

        private int GetDivision()
        {
            int Division = 0;
            while (Division < DivisionCount && Position >= ArrayDivisionEnd[Division])
            {
                ++Division;
            }

            return Division;
        }

        /// <summary>
        /// StepFish: a step of the swim; past the goal the fish slows down.
        /// </summary>
        public void Step()
        {
            int Division = GetDivision();
            if (Division == DivisionCount)
            {
                Velocity -= 0.01f;
                if (Velocity < 0f)
                {
                    Velocity = LowestVelocity;
                }

                Position += Velocity;
            }
            else
            {
                float TopSpeed = BaseSpeed + SpeedRate * ArraySpeed[Division];
                if (Rank > 0)
                {
                    TopSpeed *= ArrayRankRate[Rank - 1];
                }

                Boost = Math.Min(1f, Math.Max(-1f, Boost));
                float Acceleration = ArrayAcceleration[Division] - (Velocity - TopSpeed) / PullToSpeed + BoostRate * Boost;
                Velocity = Math.Max(LowestVelocity, Velocity + StepRate * Acceleration);
                Position += Velocity;
                if (Boost > 0f)
                {
                    Boost = Math.Max(0f, Boost - BoostFade);
                }
                else if (Boost < 0f)
                {
                    Boost = Math.Min(0f, Boost + BoostFade);
                }
            }

            IsGoalReached = Position >= GoalPosition;
        }

        public DarkCloud2RaceStep GetStep()
        {
            DarkCloud2RaceStep NewStep = new DarkCloud2RaceStep();
            NewStep.Position = Position;
            NewStep.Lane = Lane;
            NewStep.State = DarkCloud2RaceStep.States.Swim;
            if (IsGoalReached)
            {
                NewStep.State = DarkCloud2RaceStep.States.Goal;
            }
            else if (IsInBattle)
            {
                NewStep.State = DarkCloud2RaceStep.States.Battle;
            }

            return NewStep;
        }

        /// <summary>
        /// FishDist: how far ahead of another fish this one will be after the step.
        /// </summary>
        public float GetLead(DarkCloud2RaceSwimmer Other)
        {
            return Position + Velocity - (Other.Position + Other.Velocity);
        }
    }
}
