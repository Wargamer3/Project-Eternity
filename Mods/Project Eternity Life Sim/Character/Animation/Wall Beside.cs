using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The nearest wall beside a body, at a height of it.
    public sealed class WallBeside
    {
        private const int Directions = 32;

        // From the middle of the body to the wall, on the ground.
        public readonly Vector3 Direction;
        public readonly float Distance;

        private WallBeside(Vector3 Direction, float Distance)
        {
            this.Direction = Direction;
            this.Distance = Distance;
        }

        // Height: above the feet. Null when no wall is closer than the longest way.
        public static WallBeside Find(PlayerCharacter Character, float Height, float LongestWay)
        {
            PhysicsManager Physics = Character.Movement.BodyPhysics;
            if (Physics == null)
            {
                return null;
            }

            WallBeside NearestWall = null;
            float NearestDistance = LongestWay;
            for (int D = 0; D < Directions; D++)
            {
                float Angle = MathHelper.TwoPi * D / Directions;
                Vector3 WallDirection = new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f);
                float WallDistance = Physics.GetRoomAhead(Character, WallDirection, Height, LongestWay);
                if (WallDistance < NearestDistance)
                {
                    NearestDistance = WallDistance;
                    NearestWall = new WallBeside(WallDirection, WallDistance);
                }
            }

            return NearestWall;
        }

        // The body faces the wall.
        public Matrix GetFacingRotation()
        {
            return Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
        }

        // The body has its back to the wall.
        public Matrix GetBackRotation()
        {
            return Matrix.CreateRotationY(MathF.Atan2(-Direction.X, -Direction.Y));
        }
    }
}
