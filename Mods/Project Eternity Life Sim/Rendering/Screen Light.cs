using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Goes from what the screen shows to the amount of light that shows it, and back. The lights that reach a surface are added as amounts, as they add up in the world: added as the
    /// screen shows them, each shade counts more than twice and the shadows turn black. Screen Light.fxh does the same in the shaders.
    /// </summary>
    public static class ScreenLight
    {
        private const float Exponent = 2.2f;

        public static float FromScreen(float Shown)
        {
            return MathF.Pow(Math.Max(Shown, 0f), Exponent);
        }

        public static Vector3 FromScreen(Vector3 Shown)
        {
            return new Vector3(FromScreen(Shown.X), FromScreen(Shown.Y), FromScreen(Shown.Z));
        }

        public static float ToScreen(float Light)
        {
            return MathF.Pow(Math.Max(Light, 0f), 1f / Exponent);
        }

        public static Vector3 ToScreen(Vector3 Light)
        {
            return new Vector3(ToScreen(Light.X), ToScreen(Light.Y), ToScreen(Light.Z));
        }

        // How bright the eye finds an amount of colored light.
        public static float GetStrength(Vector3 Light)
        {
            return Vector3.Dot(Light, new Vector3(0.2126f, 0.7152f, 0.0722f));
        }

        // The light that makes a surface which shows Shown show that much more.
        public static Vector3 GetLightOver(Vector3 Shown, Vector3 ShownMore)
        {
            return FromScreen(Shown + ShownMore) - FromScreen(Shown);
        }
    }
}
