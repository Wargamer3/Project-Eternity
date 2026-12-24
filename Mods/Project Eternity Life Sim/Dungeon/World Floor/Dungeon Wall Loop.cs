using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The line of the walls all around an open space, or around the rock that stands inside one. The people who see the walls stand on their facing side: seen from there,
    // the corners follow each other from left to right.
    public sealed class DungeonWallLoop
    {
        public readonly List<DungeonWallCorner> ListCorner;

        public DungeonWallLoop()
        {
            ListCorner = new List<DungeonWallCorner>();
        }

        // Any index: the line has no end.
        public DungeonWallCorner GetCorner(int CornerIndex)
        {
            return ListCorner[GetWrapped(CornerIndex)];
        }

        public int GetWrapped(int CornerIndex)
        {
            return (CornerIndex + ListCorner.Count) % ListCorner.Count;
        }

        // From the corner to the next one.
        public Vector2 GetSpan(int CornerIndex)
        {
            return GetCorner(CornerIndex + 1).Position - GetCorner(CornerIndex).Position;
        }

        // Where the front of the wall that starts at the corner looks.
        public Vector2 GetFacing(int CornerIndex)
        {
            return GetFacing(GetCorner(CornerIndex).Position, GetCorner(CornerIndex + 1).Position);
        }

        public static Vector2 GetFacing(Vector2 Start, Vector2 End)
        {
            Vector2 Direction = Vector2.Normalize(End - Start);
            return new Vector2(-Direction.Y, Direction.X);
        }

        // How much the line turns at the corner, in radians: above zero into the corner of a room, below zero around a corner that juts into it.
        public float GetTurn(int CornerIndex)
        {
            Vector2 Before = GetSpan(CornerIndex - 1);
            Vector2 After = GetSpan(CornerIndex);
            return MathF.Atan2(Before.X * After.Y - Before.Y * After.X, Vector2.Dot(Before, After));
        }
    }
}
