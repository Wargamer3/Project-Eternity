using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground of a place people come to on an open floor, all at one height with the walls around it. The land rolls again past it.
    public sealed class LevelGround
    {
        // Past the walls of a ruin.
        const float WallCells = 1.6f;
        // The land takes this many meters to go back to its own height: the next place is further.
        const float RollReach = 8f;

        public readonly float Level;
        // Whether people beat its ground bare.
        public readonly bool IsBeaten;
        // Two corners, in the floor's units.
        readonly Vector2 Start;
        readonly Vector2 End;

        public LevelGround(Rectangle Room, float Level, bool IsBeaten)
        {
            this.Level = Level;
            this.IsBeaten = IsBeaten;
            Start = (Room.Location.ToVector2() - new Vector2(WallCells)) * DungeonKit.CellSize;
            End = ((Room.Location + Room.Size).ToVector2() + new Vector2(WallCells)) * DungeonKit.CellSize;
        }

        // How much the ground at the point keeps the height of the land: 0 on the place, 1 away from it.
        public float GetLandShare(float X, float Y)
        {
            Vector2 Point = new Vector2(X, Y);
            float Distance = Vector2.Distance(Point, Vector2.Clamp(Point, Start, End)) / PracticeMath.UnitsPerMeter;
            if (Distance >= RollReach)
            {
                return 1f;
            }

            return MathHelper.SmoothStep(0f, 1f, Distance / RollReach);
        }

        // From 0 in the middle of the place to 1 on its sides and past them.
        public float GetOffCenter(float X, float Y)
        {
            Vector2 Offset = (new Vector2(X, Y) - (Start + End) * 0.5f) / ((End - Start) * 0.5f);
            return MathF.Min(1f, Offset.Length());
        }
    }
}
