using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The band across the pause menu and its pop-ups, the original's Fade image with fade_Mat, or with fade_black_Mat behind the race's end messages
    /// and record pop-ups: as wide as the screen, placed by its centre and height in shares of the screen's height, as the scenes' interpolations
    /// move them, and as opaque as the material's Alpha. A negative height draws nothing.
    /// </summary>
    public static class RacingPopupBand
    {
        public static void Draw(CustomSpriteBatch g, RacingMenuArt Art, float CentreShare, float HeightShare, float Alpha)
        {
            Art.UsePopupBand();
            DrawBand(g, Art, CentreShare, HeightShare, Alpha);
        }

        public static void DrawBlack(CustomSpriteBatch g, RacingMenuArt Art, float CentreShare, float HeightShare, float Alpha)
        {
            Art.UsePopupBandBlack();
            DrawBand(g, Art, CentreShare, HeightShare, Alpha);
        }

        private static void DrawBand(CustomSpriteBatch g, RacingMenuArt Art, float CentreShare, float HeightShare, float Alpha)
        {
            float BandHeight = Math.Max(HeightShare, 0f) * RacingMenuArt.ReferenceHeight;
            if (BandHeight <= 0f || Alpha <= 0f)
            {
                return;
            }

            float BandCentre = CentreShare * RacingMenuArt.ReferenceHeight;
            Rectangle SourceRectangle = new Rectangle(0, 0, Art.sprPopupBandEdgeMask.Width, Art.sprPopupBandEdgeMask.Height);
            RacingMenuArt.DrawFaces(g, Art.sprPopupBandEdgeMask, SourceRectangle, 0f, BandCentre - BandHeight / 2f, RacingMenuArt.ReferenceWidth, BandCentre + BandHeight / 2f, 0f, Alpha);
        }
    }
}
