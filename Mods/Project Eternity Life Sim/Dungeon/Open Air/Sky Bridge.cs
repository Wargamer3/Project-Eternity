using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bridge between two islands of a dungeon floor, straight along the rows or the columns of its cells. It hangs a little in its middle.
    public sealed class SkyBridge
    {
        // In cells.
        public const int Width = 2;
        // How low it hangs, as a share of its length.
        const float SagShare = 0.035f;

        public readonly SkyIsland First;
        public readonly SkyIsland Second;
        // Its cells, those of its two ends on the islands included.
        public readonly Rectangle Cells;
        public readonly bool GoesAlongX;

        public SkyBridge(SkyIsland First, SkyIsland Second, Rectangle Cells, bool GoesAlongX)
        {
            this.First = First;
            this.Second = Second;
            this.Cells = Cells;
            this.GoesAlongX = GoesAlongX;
        }

        public float GetLength()
        {
            if (GoesAlongX)
            {
                return Cells.Width;
            }

            return Cells.Height;
        }

        public bool Contains(Vector2 Point)
        {
            return Point.X >= Cells.Left && Point.X <= Cells.Right && Point.Y >= Cells.Top && Point.Y <= Cells.Bottom;
        }

        // How far a point on it is from the nearest of its two sides.
        public float GetSideDistance(Vector2 Point)
        {
            if (GoesAlongX)
            {
                return MathF.Min(Point.Y - Cells.Top, Cells.Bottom - Point.Y);
            }

            return MathF.Min(Point.X - Cells.Left, Cells.Right - Point.X);
        }

        // How far along it a point is, from 0 at its end with the lower number to 1 at the other one.
        public float GetShare(Vector2 Point)
        {
            if (GoesAlongX)
            {
                return MathHelper.Clamp((Point.X - Cells.Left) / Cells.Width, 0f, 1f);
            }

            return MathHelper.Clamp((Point.Y - Cells.Top) / Cells.Height, 0f, 1f);
        }

        // How far under the straight line between its two ends it hangs there, in cells.
        public float GetSag(float Share)
        {
            return 4f * Share * (1f - Share) * SagShare * GetLength();
        }
    }
}
