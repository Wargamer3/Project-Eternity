using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A place near the user of a spell where something can stand: flat, dry and empty.
    public sealed class SpellBuildingSite
    {
        private const float StepFeet = 6f;
        private const float ClearanceFeet = 6f;
        // How much higher the ground can be on one side than on the other.
        public const float UnevenFeet = 2f;
        private const int DirectionCount = 16;
        private const int SampleCount = 4;
        // Grass and flowers don't bar the place.
        private const float LowPlantUnits = 40f;

        // The middle of the ground, in the world.
        public readonly Vector2 Middle;
        // The door faces the user of the spell.
        public readonly float Angle;
        public readonly float Level;

        private SpellBuildingSite(Vector2 Middle, float Angle, float Level)
        {
            this.Middle = Middle;
            this.Angle = Angle;
            this.Level = Level;
        }

        // The nearest one, ahead of its user first. Null for none within the range.
        public static SpellBuildingSite Find(PlayerCharacter SpellUser, Vector2 Half, float RangeFeet)
        {
            Vector3 UserPoint = ArenaGround.GetWorldPosition(SpellUser);
            Vector2 UserMiddle = new Vector2(UserPoint.X, UserPoint.Y);
            float Facing = MathHelper.PiOver2 - ThirdPersonRig.YawOf(SpellUser.RotationMatrix);
            float LeastDistance = Half.Y + PracticeMath.ToUnits(ClearanceFeet);
            for (float Distance = LeastDistance; Distance <= LeastDistance + PracticeMath.ToUnits(RangeFeet); Distance += PracticeMath.ToUnits(StepFeet))
            {
                for (int D = 0; D < DirectionCount; D++)
                {
                    // To the right and to the left in turn, farther and farther from what is ahead.
                    float Turn = MathHelper.TwoPi / DirectionCount * ((D + 1) / 2);
                    if (D % 2 == 1)
                    {
                        Turn = -Turn;
                    }

                    Vector2 Inward = new Vector2(MathF.Cos(Facing + Turn), MathF.Sin(Facing + Turn));
                    float Angle = Facing + Turn - MathHelper.PiOver2;
                    Vector2 Middle = UserMiddle + Inward * Distance;
                    float Level;
                    if (IsLevel(Middle, Half, Angle, out Level) && IsEmpty(Middle, Half, Angle, Level))
                    {
                        return new SpellBuildingSite(Middle, Angle, Level);
                    }
                }
            }

            return null;
        }

        private static Vector2 GetPoint(Vector2 Middle, float Angle, Vector2 LocalPoint)
        {
            Vector2 Along = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
            return Middle + Along * LocalPoint.X + new Vector2(-Along.Y, Along.X) * LocalPoint.Y;
        }

        // Level: the highest ground.
        private static bool IsLevel(Vector2 Middle, Vector2 Half, float Angle, out float Level)
        {
            Level = float.MinValue;
            float LowestGround = float.MaxValue;
            float LowestEntrance = float.MaxValue;
            for (int X = 0; X <= SampleCount; X++)
            {
                for (int Y = 0; Y <= SampleCount; Y++)
                {
                    Vector2 LocalPoint = new Vector2(Half.X * (2f * X / SampleCount - 1f), Half.Y * (2f * Y / SampleCount - 1f));
                    Vector2 Point = GetPoint(Middle, Angle, LocalPoint);
                    MapInfo Chunk = ChunkCross.At(Point.X, Point.Y);
                    if (Chunk == null || Chunk.Heights == null)
                    {
                        return false;
                    }

                    Vector3 Corner = ChunkOrigin.Shift(Chunk);
                    float LocalX = Point.X - Corner.X;
                    float LocalY = Point.Y - Corner.Z;
                    float Ground;
                    float SlopeX;
                    float SlopeY;
                    if (!Chunk.Heights.Sample(LocalX, LocalY, out Ground, out SlopeX, out SlopeY) || OpenGround.IsUnderWater(Chunk, new Vector3(LocalX, LocalY, Ground)))
                    {
                        return false;
                    }

                    Level = Math.Max(Level, Ground);
                    LowestGround = Math.Min(LowestGround, Ground);
                    if (Y == 0)
                    {
                        LowestEntrance = Math.Min(LowestEntrance, Ground);
                    }
                }
            }

            // One walks in without a jump.
            return Level - LowestGround <= PracticeMath.ToUnits(UnevenFeet) && Level - LowestEntrance <= PhysicsManager.CharacterStepHeight - 1f;
        }

        // Nobody, no building, no tree and nothing loose stands there.
        private static bool IsEmpty(Vector2 Middle, Vector2 Half, float Angle, float Level)
        {
            float Reach = Half.Length();
            List<Structure> ListStructure = new List<Structure>();
            WorldStream.Structures.Overlapping(Middle.X - Reach, Middle.Y - Reach, Middle.X + Reach, Middle.Y + Reach, ListStructure);
            if (ListStructure.Count > 0)
            {
                return false;
            }

            foreach (MapInfo Chunk in ChunkCross.Maps)
            {
                Vector3 Shift = ChunkOrigin.Shift(Chunk);
                Vector2 LocalMiddle = Middle - new Vector2(Shift.X, Shift.Z);
                float ChunkSize = WorldStream.Slot.ChunkSize;
                bool IsNear = LocalMiddle.X > -Reach && LocalMiddle.Y > -Reach && LocalMiddle.X < ChunkSize + Reach && LocalMiddle.Y < ChunkSize + Reach;
                if (IsNear && HoldsSomething(Chunk, LocalMiddle, Half, Angle))
                {
                    return false;
                }
            }

            return true;
        }

        // LocalMiddle: in the frame of the chunk.
        private static bool HoldsSomething(MapInfo Chunk, Vector2 LocalMiddle, Vector2 Half, float Angle)
        {
            if (Chunk.Scatter != null)
            {
                foreach (ScatterSpot Plant in Chunk.Scatter)
                {
                    if (Plant.Height > LowPlantUnits && IsInside(Plant.Position, LocalMiddle, Half, Angle))
                    {
                        return true;
                    }
                }
            }

            foreach (PlayerCharacter Person in Chunk.People)
            {
                if (IsInside(Person.Position, LocalMiddle, Half, Angle))
                {
                    return true;
                }
            }

            foreach (FurnitureItem LoosePiece in Chunk.LooseFurniture)
            {
                if (IsInside(LoosePiece.Position, LocalMiddle, Half, Angle))
                {
                    return true;
                }
            }

            foreach (BuildingItem LoosePiece in Chunk.LooseBuildings)
            {
                if (IsInside(LoosePiece.Position, LocalMiddle, Half, Angle))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsInside(Vector3 Point, Vector2 Middle, Vector2 Half, float Angle)
        {
            Vector2 Offset = new Vector2(Point.X, Point.Y) - Middle;
            Vector2 Along = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
            return Math.Abs(Vector2.Dot(Offset, Along)) <= Half.X && Math.Abs(Vector2.Dot(Offset, new Vector2(-Along.Y, Along.X))) <= Half.Y;
        }
    }
}
