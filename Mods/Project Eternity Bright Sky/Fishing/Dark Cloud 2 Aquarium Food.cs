using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The bait dropped into the first tank (CFishFood in menu/menuaqua.cpp): held over the water, falling, then sinking from side to side until it
    /// lies on an ornament or on the ground. The table is esa_info: what each bait does to the fish that eats it.
    /// </summary>
    public class DarkCloud2AquariumFood
    {
        /// <summary>
        /// FISH_FOOD: Enter is the frame it reaches the water, when the fish look at it.
        /// </summary>
        public enum States { Hold, Drop, Enter, Sink }

        public class FoodRow
        {
            public readonly int ItemNumber;
            public readonly int Growth;
            public readonly int Stamina;
            public readonly int Boost;
            public readonly int Endurance;
            public readonly int Tenacity;

            public FoodRow(int ItemNumber, int Growth, int Stamina, int Boost, int Endurance, int Tenacity)
            {
                this.ItemNumber = ItemNumber;
                this.Growth = Growth;
                this.Stamina = Stamina;
                this.Boost = Boost;
                this.Endurance = Endurance;
                this.Tenacity = Tenacity;
            }
        }

        public const int ItemCarrot = 315;
        public const int ItemElectricWorm = 360;

        /// <summary>
        /// A meal keeps a fish from the next one for two minutes of play, in 60ths of a second.
        /// </summary>
        public const int MealTime = 7200;
        public const float WaterHeight = 48f;
        public const float Scale = 0.6f;

        /// <summary>
        /// Under this height a sunk bait can be taken away.
        /// </summary>
        public const float SunkHeight = 21.6f;
        private const float HoldHeight = 61f;
        private const float WallDistance = 1.3f;
        private const float SwayStep = MathHelper.Pi / 30f;
        private const float SpinStart = MathHelper.Pi / 200f;

        public static readonly FoodRow[] ArrayFood =
            {
                new FoodRow(312, 1, 0, 0, 0, 1),
                new FoodRow(313, 0, 0, 0, 1, 0),
                new FoodRow(314, 1, 1, 0, 0, 0),
                new FoodRow(ItemCarrot, 2, 0, 1, 0, 0),
                new FoodRow(316, 1, 1, 0, 0, 0),
                new FoodRow(317, 1, 0, 1, 0, 0),
                new FoodRow(318, 1, 0, 0, 0, 1),
                new FoodRow(319, 1, 0, 0, 1, 0),
                new FoodRow(ItemElectricWorm, 2, 0, 0, 0, 0)
            };

        public readonly FoodRow Row;
        public States State;
        public Vector3 Position;
        public float Pitch;
        public float Roll;
        private int FallTime;
        private float Sway;
        private float SwayPhase;
        private float PitchSpin;
        private float RollSpin;

        public DarkCloud2AquariumFood(FoodRow Row)
        {
            this.Row = Row;
            State = States.Hold;
            Position = new Vector3(0f, HoldHeight, 0f);
            Pitch = 0f;
            Roll = 0f;
            FallTime = 0;
            Sway = 0f;
            SwayPhase = 0f;
            PitchSpin = 0f;
            RollSpin = 0f;
        }

        /// <summary>
        /// The held bait over the tank, kept inside its walls.
        /// </summary>
        public void Carry(float MoveX, float MoveZ)
        {
            Position = new Vector3(Position.X + MoveX, HoldHeight, Position.Z + MoveZ);
            bool IsOnWall;
            Position = DarkCloud2Aquarium.KeepInside(Position, 0f, false, 0f, out IsOnWall);
        }

        public void Drop(Random FoodRandom)
        {
            State = States.Drop;
            Sway = 2.5f + (float)FoodRandom.NextDouble() * 1.6f;
            SwayPhase = 0f;
            FallTime = 0;
            PitchSpin = SpinStart + (float)FoodRandom.NextDouble() * MathHelper.Pi / 34f;
            RollSpin = SpinStart + (float)FoodRandom.NextDouble() * MathHelper.Pi / 34f;
        }

        /// <summary>
        /// Position is where the bait hangs from; the sway is added to where it is seen only.
        /// </summary>
        public Vector3 ShownPosition
        {
            get
            {
                if (State != States.Enter && State != States.Sink)
                {
                    return Position;
                }

                float Side = Sway * (float)Math.Sin(SwayPhase) - 0.5f * Sway;
                bool IsOnWall;
                return DarkCloud2Aquarium.KeepInside(Position + new Vector3(Side, 0f, Side), WallDistance, true, 0f, out IsOnWall);
            }
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationZ(Roll) * Matrix.CreateTranslation(ShownPosition);
        }

        public void Step(Vector4[] ArrayOrnament)
        {
            if (State == States.Hold)
            {
                return;
            }

            if (Position.Y > WaterHeight)
            {
                ++FallTime;
                Position.Y -= 0.25f * FallTime;
                Pitch = MathHelper.WrapAngle(Pitch + PitchSpin);
                Roll = MathHelper.WrapAngle(Roll + RollSpin);
            }
            else if (Position.Y >= DarkCloud2Aquarium.GroundHeight)
            {
                Sink(ArrayOrnament);
            }

            if (Position.Y > WaterHeight)
            {
                return;
            }

            if (State == States.Drop)
            {
                State = States.Enter;
            }
            else
            {
                State = States.Sink;
            }
        }

        private void Sink(Vector4[] ArrayOrnament)
        {
            Position.Y -= 0.15f;
            PitchSpin = Math.Max(0f, PitchSpin - 0.001f);
            RollSpin = Math.Max(0f, RollSpin - 0.001f);
            Pitch = MathHelper.WrapAngle(Pitch + PitchSpin);
            Roll = MathHelper.WrapAngle(Roll + RollSpin);
            Sway = Math.Max(0f, Sway - 0.017f);
            SwayPhase = MathHelper.WrapAngle(SwayPhase + SwayStep);
            float Side = Sway * (float)Math.Sin(SwayPhase) - 0.5f * Sway;
            Vector3 Shown = Position + new Vector3(Side, 0f, Side);
            foreach (Vector4 ActiveOrnament in ArrayOrnament)
            {
                Vector3 Center = new Vector3(ActiveOrnament.X, ActiveOrnament.Y, ActiveOrnament.Z);
                Vector3 Away = Shown - Center;
                if (Away.Length() < ActiveOrnament.W)
                {
                    Position = Center + Vector3.Normalize(Away) * ActiveOrnament.W;
                    Sway = 0f;
                    return;
                }
            }
        }
    }
}
