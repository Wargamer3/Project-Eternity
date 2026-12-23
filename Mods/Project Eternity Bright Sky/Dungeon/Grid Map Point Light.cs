using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A point light of the map itself (FUNC_DATA "plight", FUNC_PLIGHT_DATA of type 2) that lights the characters near it, such as the one
    /// that comes down with the Empress. A script shows it and moves it.
    /// </summary>
    public class GridMapPointLight
    {
        /// <summary>
        /// The colour of the file is halved, and the light reaches a quarter of its power times the root of its strongest channel (mapFUNC_PLIGHT_DATA).
        /// </summary>
        private const float ColorRate = 0.5f;
        private const float RangeRate = 0.25f;

        /// <summary>
        /// The share a character takes (CMap::GetCharaLight), full up to the light's power and then less with the square of the distance.
        /// </summary>
        private const float CharacterRate = 0.4f;

        public readonly string Name;
        public readonly float Range;
        private readonly float Power;
        private readonly Vector3 LightColor;
        public bool IsShown;
        public Vector3 Position;

        public GridMapPointLight(string Name, bool IsShown, float Power, Vector3 FileColor)
        {
            this.Name = Name;
            this.IsShown = IsShown;
            this.Power = Power;
            LightColor = FileColor * ColorRate;
            Range = RangeRate * Power * (float)Math.Sqrt(Math.Max(LightColor.X, Math.Max(LightColor.Y, LightColor.Z)));
            Position = Vector3.Zero;
        }

        public Vector3 GetCharacterColor(float Distance)
        {
            float Level = Power / Math.Max(1f, Distance);
            return LightColor * CharacterRate * Math.Min(1f, Level * Level);
        }
    }
}
