using System;
using System.Drawing;
using Vector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Takes the color of a light apart: its hue, whose largest part is 1, and its strength. A cue holds the two multiplied.
    /// </summary>
    public static class SceneLightColor
    {
        public static float GetStrength(Vector3 LightColor)
        {
            return MathF.Max(0, MathF.Max(LightColor.X, MathF.Max(LightColor.Y, LightColor.Z)));
        }

        /// <summary>
        /// White for a light that is off.
        /// </summary>
        public static Vector3 GetHue(Vector3 LightColor)
        {
            float Strength = GetStrength(LightColor);
            if (Strength == 0)
            {
                return Vector3.One;
            }

            return Vector3.Max(LightColor, Vector3.Zero) / Strength;
        }

        public static Vector3 ReadHue(Color ChosenColor)
        {
            return GetHue(new Vector3(ChosenColor.R, ChosenColor.G, ChosenColor.B));
        }

        public static Color GetScreenColor(Vector3 LightColor)
        {
            Vector3 ShownColor = Vector3.Clamp(LightColor, Vector3.Zero, Vector3.One) * 255;
            return Color.FromArgb(Convert.ToInt32(ShownColor.X), Convert.ToInt32(ShownColor.Y), Convert.ToInt32(ShownColor.Z));
        }
    }
}
