using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race draws its scene linear and raises it to 1 / DisplayGamma once it is whole. A color picked for the display is raised to DisplayGamma
    /// to be drawn there and come out as picked.
    /// </summary>
    public static class LinearColor
    {
        public const float DisplayGamma = 2.2f;

        public static Vector3 FromDisplay(Vector3 DisplayColor)
        {
            return new Vector3(FromDisplay(DisplayColor.X), FromDisplay(DisplayColor.Y), FromDisplay(DisplayColor.Z));
        }

        /// <summary>
        /// Keeps the color's opacity, so a color premultiplied by it stays premultiplied only when it is opaque or black.
        /// </summary>
        public static Color FromDisplay(Color DisplayColor)
        {
            return new Color(new Vector4(FromDisplay(DisplayColor.ToVector3()), DisplayColor.A / 255f));
        }

        /// <summary>
        /// A color premultiplied by its opacity keeps it, with the color under it made linear. Without opacity, the color is added as it is.
        /// </summary>
        public static Color FromDisplayPremultiplied(Color DisplayColor)
        {
            Vector3 PremultipliedColor = DisplayColor.ToVector3();
            if (DisplayColor.A == 0)
            {
                return new Color(new Vector4(FromDisplay(PremultipliedColor), 0f));
            }

            float Opacity = DisplayColor.A / 255f;
            return new Color(new Vector4(FromDisplay(PremultipliedColor / Opacity) * Opacity, Opacity));
        }

        public static float FromDisplay(float DisplayValue)
        {
            return Convert.ToSingle(Math.Pow(Math.Max(DisplayValue, 0f), DisplayGamma));
        }
    }
}
