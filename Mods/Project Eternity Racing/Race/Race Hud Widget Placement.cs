using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Where a widget of the original's race HUD sits in a player's view, from its m_PositioningInfo, one for a full screen and one for a screen
    /// split in two, top and bottom (EFISSS_Regular and EFISSS_2P_Horizontal), as FIHudWidget lays itself out (0x82cf0828 in default.xex):
    /// the widget's left and top are its location's shares of the view's width and height, its width its width share of the view's width,
    /// widened or narrowed by the square root of 16:9 over the screen's shape, the shape of the whole screen when it is split, and its left is moved
    /// back so that its right stays within 0.925 of the view's width. Its height is its width times m_fWidthToHeight, and its texts scale with the
    /// square root of its area, so that everything in the widget scales with its width.
    /// The HUD draws each widget where the full screen places it; in a split view it is moved and scaled from that place to the split one.
    /// </summary>
    public class RaceHudWidgetPlacement
    {
        private const float ReferenceAspectRatio = 16f / 9f;
        private const float RightLimitShare = 0.925f;

        private readonly float FullWidthShare;
        private readonly float FullLeftShare;
        private readonly float FullTopShare;
        private readonly float SplitWidthShare;
        private readonly float SplitLeftShare;
        private readonly float SplitTopShare;

        public RaceHudWidgetPlacement(float FullWidthShare, float FullLeftShare, float FullTopShare, float SplitWidthShare, float SplitLeftShare, float SplitTopShare)
        {
            this.FullWidthShare = FullWidthShare;
            this.FullLeftShare = FullLeftShare;
            this.FullTopShare = FullTopShare;
            this.SplitWidthShare = SplitWidthShare;
            this.SplitLeftShare = SplitLeftShare;
            this.SplitTopShare = SplitTopShare;
        }

        /// <summary>
        /// Moves what is drawn where the full screen places the widget to where the split view places it, scaling it by the ratio of its widths.
        /// The bounds are in screen pixels; the split view is one of ViewCount views stacked down the screen.
        /// </summary>
        public Matrix GetSplitTransform(Rectangle ScreenBounds, Rectangle ViewBounds, int ViewCount)
        {
            float FullWidth = GetWidth(FullWidthShare, ScreenBounds, 1);
            Vector2 FullTopLeft = GetTopLeft(FullWidthShare, FullLeftShare, FullTopShare, ScreenBounds, 1);
            float SplitWidth = GetWidth(SplitWidthShare, ViewBounds, ViewCount);
            Vector2 SplitTopLeft = GetTopLeft(SplitWidthShare, SplitLeftShare, SplitTopShare, ViewBounds, ViewCount);

            return Matrix.CreateTranslation(-FullTopLeft.X, -FullTopLeft.Y, 0f) * Matrix.CreateScale(SplitWidth / FullWidth, SplitWidth / FullWidth, 1f)
                * Matrix.CreateTranslation(SplitTopLeft.X, SplitTopLeft.Y, 0f);
        }

        private static float GetScaledWidthShare(float WidthShare, Rectangle Bounds, int ViewCount)
        {
            float ScreenAspectRatio = Bounds.Width / (float)(Bounds.Height * ViewCount);
            return WidthShare * MathF.Sqrt(ReferenceAspectRatio / ScreenAspectRatio);
        }

        private static float GetWidth(float WidthShare, Rectangle Bounds, int ViewCount)
        {
            return Bounds.Width * GetScaledWidthShare(WidthShare, Bounds, ViewCount);
        }

        private static Vector2 GetTopLeft(float WidthShare, float LeftShare, float TopShare, Rectangle Bounds, int ViewCount)
        {
            float ScaledWidthShare = GetScaledWidthShare(WidthShare, Bounds, ViewCount);
            float PlacedLeftShare = LeftShare;
            if (PlacedLeftShare + ScaledWidthShare > RightLimitShare)
            {
                PlacedLeftShare = RightLimitShare - ScaledWidthShare;
            }

            return new Vector2(Bounds.X + Bounds.Width * PlacedLeftShare, Bounds.Y + Bounds.Height * TopShare);
        }
    }
}
