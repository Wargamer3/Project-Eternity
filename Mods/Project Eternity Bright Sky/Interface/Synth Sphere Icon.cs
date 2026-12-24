using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The icon of a Synth Sphere (DrawOneItem, MENU_ICON_MODE_SPECTRUM): the icon of what it was made of, faint and added over the cell, then again
    /// line by line, each swaying and in the next colour of the rainbow.
    /// </summary>
    public class SynthSphereIcon
    {
        private const int LineCount = 32;
        private const float BaseStrength = 0.25f;
        private const float LineStrength = 1f / 3f;
        private const int SwayPeriod = 151;
        private const float SwayRowStep = 0.0418879f;
        private const float SwayLineStep = 0.15707964f;
        private const float SwayReach = 3f;
        private const float HueStep = MathHelper.Pi / 180f;
        private const float HueLineStep = 0.049087387f;
        private const float ColorShift = MathHelper.TwoPi / 3f;

        /// <summary>
        /// spectol_y_addtbl: how many lines of the screen each line of the icon takes.
        /// </summary>
        private const int TallLinePeriod = 5;
        private const int TallLine = 2;

        /// <summary>
        /// The colours are bytes: the lower half of a wave comes back from the top.
        /// </summary>
        private static float GetWave(float Angle)
        {
            return ((int)(255f * Math.Sin(Angle)) & 0xFF) / 128f;
        }

        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, DarkCloud2ItemInfo Source, int X, int Y, int Time, float Opacity)
        {
            if (Source == null || Source.IconNumber < 0)
            {
                return;
            }

            Texture2D Sheet = Interface.ItemIconSheet;
            if (Source.IconTexture == 0)
            {
                Sheet = Interface.WeaponIconSheet;
            }

            Rectangle Cell = BrightSky2Interface.GetIconCell(Source.IconNumber);
            Color BaseColor = Color.White * (BaseStrength * Opacity);
            BaseColor.A = 0;
            g.Draw(Sheet, new Rectangle(X, Y, BrightSky2Interface.ItemIconWidth, BrightSky2Interface.ItemIconHeight), Cell, BaseColor);
            int SwayRow = Time % SwayPeriod;
            float Hue = HueStep * Time;
            int LineY = Y;
            for (int L = 0; L < LineCount; ++L)
            {
                int Height = 1;
                if (L % TallLinePeriod == TallLine)
                {
                    Height = 2;
                }

                int LineX = X + (int)(SwayReach * Math.Sin(SwayRowStep * SwayRow + SwayLineStep * L));
                Vector3 Shine = new Vector3(GetWave(Hue), GetWave(ColorShift + Hue), GetWave(2f * ColorShift + Hue)) * LineStrength * Opacity;
                Color LineColor = new Color(Shine);
                LineColor.A = 0;
                g.Draw(Sheet, new Rectangle(LineX, LineY, BrightSky2Interface.ItemIconWidth, Height), new Rectangle(Cell.X, Cell.Y + L, Cell.Width, 1), LineColor);
                LineY += Height;
                Hue += HueLineStep;
            }
        }
    }
}
