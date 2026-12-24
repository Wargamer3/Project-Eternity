using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One straight stretch of wall, from corner to corner, in the floor's units. The people who see it stand on the side it faces, and its
    // stones stand behind the line from Start to End.
    public sealed class DungeonWallRun
    {
        // From this turn on, in radians, the end of one wall would show past the face of the other.
        const float SquareTurn = 1.5f;

        public readonly int GroupIndex;
        public readonly int RoomId;
        public readonly Vector2 Start;
        public readonly Vector2 End;
        public readonly float Base;
        public readonly float Top;
        // How far the stones go past both ends of the line, or stop short of them when below zero.
        public readonly float StartReach;
        public readonly float EndReach;

        public DungeonWallRun(int GroupIndex, int RoomId, Vector2 Start, Vector2 End, float Base, float Top, float StartReach, float EndReach)
        {
            this.GroupIndex = GroupIndex;
            this.RoomId = RoomId;
            this.Start = Start;
            this.End = End;
            this.Base = Base;
            this.Top = Top;
            this.StartReach = StartReach;
            this.EndReach = EndReach;
        }

        // The stones of two walls that meet stand behind their lines. In the corner of a room the first wall goes on to close the outside, and around a corner that juts out
        // one of them stops short, so that its stones never share a face with the other's. Turn is in radians: above zero in the corner of a room.
        public static float GetEndReach(float Turn, bool IsNextLower)
        {
            if (Turn > 0f)
            {
                return DungeonKit.WallThickness * MathF.Sin(MathF.Min(Turn, MathHelper.PiOver2));
            }

            if (Turn < -SquareTurn && !IsNextLower)
            {
                return -DungeonKit.WallThickness;
            }

            return 0f;
        }

        // The lower wall is the one that stops short: nothing would close the place above it otherwise.
        public static float GetStartReach(float Turn, bool IsPreviousHigher)
        {
            if (Turn < -SquareTurn && IsPreviousHigher)
            {
                return -DungeonKit.WallThickness;
            }

            return 0f;
        }

        // In how many parts about this long the length is shared.
        public static int CountParts(float Length, float PartLength)
        {
            return Math.Max(1, Convert.ToInt32(MathF.Round(Length / PartLength)));
        }

        public float GetLength()
        {
            return Vector2.Distance(Start, End);
        }

        public Vector2 GetDirection()
        {
            return Vector2.Normalize(End - Start);
        }

        public Vector2 GetBuiltStart()
        {
            return Start - GetDirection() * StartReach;
        }

        public Vector2 GetBuiltEnd()
        {
            return End + GetDirection() * EndReach;
        }

        // Where the wall's front looks.
        public Vector2 GetFacing()
        {
            Vector2 Direction = GetDirection();
            return new Vector2(-Direction.Y, Direction.X);
        }
    }
}
