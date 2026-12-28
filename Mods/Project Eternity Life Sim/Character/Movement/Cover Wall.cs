using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wall a body hides behind, as it is where the body stands now: which way it faces, how far and how high it is, and how far it goes on to each side.
    public sealed class CoverWall
    {
        // The lowest one hides a body that sits, and a higher one than the highest hides any.
        public const float LowestHeight = .72f * PracticeMath.UnitsPerMeter;
        public const float HighestHeight = 2f * PracticeMath.UnitsPerMeter;
        // Where its face is looked for, above the feet.
        private const float FaceHeight = .5f * PracticeMath.UnitsPerMeter;
        // How far behind its face its top is looked for: a fence is thin, and the top of a rock is not at its edge.
        private const float NearTopDepth = .06f * PracticeMath.UnitsPerMeter;
        private const float FarTopDepth = .2f * PracticeMath.UnitsPerMeter;
        // How far it is followed to each side, and how much farther than beside the body its face can be there.
        private const float LongestSide = .9f * PracticeMath.UnitsPerMeter;
        private const float FaceDepth = .2f * PracticeMath.UnitsPerMeter;
        private const int SideChecks = 6;
        private const int Directions = 32;

        // Away from the wall, on the map.
        public readonly Vector3 Normal;
        // From the middle of the body.
        public readonly float Distance;
        public readonly float Height;
        // From the middle of the body to where the wall ends, or as far as it is followed. Left and right are those of a body with its back to it.
        public readonly float LeftRoom;
        public readonly float RightRoom;

        private CoverWall(PlayerCharacter Character, Vector3 Normal, float Distance, float Height)
        {
            this.Normal = Normal;
            this.Distance = Distance;
            this.Height = Height;
            LeftRoom = GetRoom(Character, GetLeft());
            RightRoom = GetRoom(Character, -GetLeft());
        }

        // Null when nothing high enough to hide behind is that way.
        public static CoverWall Look(PlayerCharacter Character, Vector3 Direction, float LongestWay)
        {
            PhysicsManager Physics = Character.Movement.BodyPhysics;
            float SeenDistance;
            Vector3 SeenNormal;
            if (Physics == null || !Physics.GetWallAhead(Character, Vector3.Zero, FaceHeight, Direction, LongestWay, out SeenDistance, out SeenNormal))
            {
                return null;
            }

            // Straight to its face from the body, which may have looked at it from an angle.
            float StraightDistance;
            Vector3 StraightNormal;
            if (!Physics.GetWallAhead(Character, Vector3.Zero, FaceHeight, -SeenNormal, LongestWay, out StraightDistance, out StraightNormal))
            {
                return null;
            }

            float SeenHeight = GetHeight(Character, Vector3.Zero, StraightNormal, StraightDistance);
            if (SeenHeight < LowestHeight)
            {
                return null;
            }

            return new CoverWall(Character, StraightNormal, StraightDistance, SeenHeight);
        }

        // The nearest one on any side.
        public static CoverWall FindNearest(PlayerCharacter Character, float LongestWay)
        {
            PhysicsManager Physics = Character.Movement.BodyPhysics;
            if (Physics == null)
            {
                return null;
            }

            Vector3 NearestDirection = Vector3.Zero;
            float NearestDistance = LongestWay;
            for (int D = 0; D < Directions; D++)
            {
                float Angle = MathHelper.TwoPi * D / Directions;
                Vector3 Direction = new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f);
                float SeenDistance;
                Vector3 SeenNormal;
                bool HasFace = Physics.GetWallAhead(Character, Vector3.Zero, FaceHeight, Direction, NearestDistance, out SeenDistance, out SeenNormal);
                if (HasFace && GetHeight(Character, Vector3.Zero, SeenNormal, SeenDistance) >= LowestHeight)
                {
                    NearestDirection = Direction;
                    NearestDistance = SeenDistance;
                }
            }

            if (NearestDirection == Vector3.Zero)
            {
                return null;
            }

            return Look(Character, NearestDirection, LongestWay);
        }

        // Of a body with its back to the wall.
        public Vector3 GetLeft()
        {
            return new Vector3(Normal.Y, -Normal.X, 0f);
        }

        public float GetBackYaw()
        {
            return MathF.Atan2(Normal.X, Normal.Y);
        }

        private static float GetHeight(PlayerCharacter Character, Vector3 Aside, Vector3 FaceNormal, float FaceDistance)
        {
            PhysicsManager Physics = Character.Movement.BodyPhysics;
            float NearTop = Physics.GetTopHeight(Character, Aside - FaceNormal * (FaceDistance + NearTopDepth), HighestHeight);
            float FarTop = Physics.GetTopHeight(Character, Aside - FaceNormal * (FaceDistance + FarTopDepth), HighestHeight);
            return Math.Max(NearTop, FarTop);
        }

        private float GetRoom(PlayerCharacter Character, Vector3 Side)
        {
            if (HidesAt(Character, Side * LongestSide))
            {
                return LongestSide;
            }

            float Hidden = 0f;
            float Open = LongestSide;
            for (int C = 0; C < SideChecks; C++)
            {
                float Middle = (Hidden + Open) * .5f;
                if (HidesAt(Character, Side * Middle))
                {
                    Hidden = Middle;
                }
                else
                {
                    Open = Middle;
                }
            }

            return Hidden;
        }

        private bool HidesAt(PlayerCharacter Character, Vector3 Aside)
        {
            float SideDistance;
            Vector3 SideNormal;
            bool HasFace = Character.Movement.BodyPhysics.GetWallAhead(Character, Aside, FaceHeight, -Normal, Distance + FaceDepth, out SideDistance, out SideNormal);
            return HasFace && GetHeight(Character, Aside, SideNormal, SideDistance) >= LowestHeight;
        }
    }
}
