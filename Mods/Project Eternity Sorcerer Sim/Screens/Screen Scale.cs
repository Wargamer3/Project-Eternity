using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The size of the screens of this game, which are measured on a screen 1080 pixels high.
    /// </summary>
    public sealed class ScreenScale
    {
        private const float MeasuredHeight = 1080f;

        private readonly float Ratio;

        public ScreenScale()
        {
            Ratio = Constants.Height / MeasuredHeight;
        }

        public int GetLength(int Length)
        {
            return Convert.ToInt32(Length * Ratio);
        }

        public Vector2 GetPoint(int X, int Y)
        {
            return new Vector2(GetLength(X), GetLength(Y));
        }

        public Rectangle GetBounds(int X, int Y, int Width, int Height)
        {
            return new Rectangle(GetLength(X), GetLength(Y), GetLength(Width), GetLength(Height));
        }

        // Where a panel of this width starts to be in the middle of the screen.
        public int GetCenteredX(int Width)
        {
            return (Constants.Width - GetLength(Width)) / 2;
        }
    }
}
