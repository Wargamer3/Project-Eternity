using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish of a race on the screen (GYORACE_FISH_INF): where it is in the pool, its motion and its place so far.
    /// </summary>
    public class DarkCloud2RaceFish
    {
        private const string SwimMotion = "通常";
        private const string BattleMotion = "バトル（元気）";
        private const float StartDepth = 4.5f;
        private const float SwimDepth = -15f;
        private const float LaneWidth = 15f;
        private const float InnerRadius = 190f;
        private const float HalfStraight = 345f;
        public const float LapLength = 8f;
        private const float TurnStep = 0.034906585f;
        private const float LargestScale = 2f;

        public const float RestRate = 0.3f;

        public readonly DarkCloud2RaceEntrant Entrant;
        private readonly ActionMotion Motion;
        private readonly float Scale;
        public Vector3 Position;
        private float Facing;

        /// <summary>
        /// Its place so far, from 0.
        /// </summary>
        public int Place;
        public DarkCloud2RaceStep Step;

        /// <summary>
        /// Its laps and times in 60ths of a second.
        /// </summary>
        public int Lap;
        public float TotalTime;
        public readonly float[] ArrayLapTime;
        private float LapStart;

        public DarkCloud2RaceFish(DarkCloud2RaceEntrant Entrant, DarkCloud2RaceStep Step, List<string> ListLoadError)
        {
            this.Entrant = Entrant;
            this.Step = Step;
            DarkCloud2FishKind Kind = DarkCloud2FishTable.GetKindOfItem(Entrant.Slot.ItemNumber);
            StoryEventPack Pack = new StoryEventPack();
            Pack.Read(DarkCloud2AquariumContent.GetFishScriptPath(Kind.FileName, false), ListLoadError);
            Motion = new ActionMotion(Pack.ListMotion, Pack.ListMotionName);
            Scale = Math.Min(LargestScale, Entrant.Slot.Fish.Size / (float)Kind.BreedSize);
            Position = new Vector3(InnerRadius + LaneWidth * Entrant.Lane, SwimDepth, StartDepth);
            Facing = MathHelper.Pi;
            Place = 0;
            Lap = 0;
            TotalTime = 0f;
            ArrayLapTime = new float[DarkCloud2FishRace.LapCount];
            LapStart = 0f;
            Rest();
        }

        /// <summary>
        /// Now is the time of the race and NewTotalTime the fish's, which stops at the goal.
        /// </summary>
        public void UpdateTimes(float Now, float NewTotalTime)
        {
            if (Lap == 0 && Step.Position >= LapLength)
            {
                Lap = 1;
                LapStart = Now;
            }

            TotalTime = NewTotalTime;
            ArrayLapTime[Lap] = TotalTime - LapStart;
        }

        public void Rest()
        {
            Motion.SetMotion(SwimMotion, 0);
            Motion.StepRate = RestRate;
        }

        public void StepMotion()
        {
            Motion.NormalDrive();
        }

        public void Pose(CharacterModel FishModel)
        {
            Motion.Pose(FishModel);
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// A place of the pool: two straights of two quarters of a length each, and a half turn at both ends.
        /// </summary>
        private static Vector3 GetPoolPosition(float Distance, float Lane)
        {
            float Radius = InnerRadius + LaneWidth * Lane;
            Distance %= LapLength;
            if (Distance < 1f)
            {
                return new Vector3(Radius, SwimDepth, -HalfStraight * Distance);
            }

            if (Distance < 3f)
            {
                float Turn = MathHelper.PiOver2 * (Distance - 1f);
                return new Vector3(Radius * (float)Math.Cos(Turn), SwimDepth, -HalfStraight - Radius * (float)Math.Sin(Turn));
            }

            if (Distance < 5f)
            {
                return new Vector3(-Radius, SwimDepth, HalfStraight * (Distance - 4f));
            }

            if (Distance < 7f)
            {
                float Turn = MathHelper.PiOver2 * (Distance - 5f);
                return new Vector3(-Radius * (float)Math.Cos(Turn), SwimDepth, HalfStraight + Radius * (float)Math.Sin(Turn));
            }

            return new Vector3(Radius, SwimDepth, HalfStraight * (LapLength - Distance));
        }

        /// <summary>
        /// Moves the fish to its step, and gives back how it moved.
        /// </summary>
        public Vector3 Move()
        {
            Vector3 NewPosition = GetPoolPosition(Step.Position, Step.Lane);
            Vector3 Move = NewPosition - Position;
            Position = NewPosition;
            if (Move != Vector3.Zero)
            {
                float Difference = MathHelper.WrapAngle((float)Math.Atan2(Move.X, Move.Z) - Facing);
                Facing = MathHelper.WrapAngle(Facing + MathHelper.Clamp(Difference, -TurnStep, TurnStep));
            }

            string MotionName = SwimMotion;
            if (Step.State == DarkCloud2RaceStep.States.Battle)
            {
                MotionName = BattleMotion;
            }

            Motion.SetMotion(MotionName, 0);
            Motion.StepRate = RestRate + Move.Length() / 3f;
            return Move;
        }
    }
}
