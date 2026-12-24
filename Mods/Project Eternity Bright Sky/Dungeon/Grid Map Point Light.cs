using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A light of a map (FUNC_DATA "plight", FUNC_PLIGHT_DATA): one of the map itself, such as the one that comes down with the Empress, or a lamp
    /// of one of its parts, which only lights its own part and the characters near it. A script shows it and moves it.
    /// </summary>
    public class GridMapPointLight
    {
        /// <summary>
        /// What the light changes (FUNC_PLIGHT_TYPE): a light from far away, the ambient itself, a light from its place, or more ambient.
        /// </summary>
        public enum LightModes { Directional, Ambient, Point, AddedAmbient }

        /// <summary>
        /// How the light trembles (FUNC_PLIGHT_FLICKER): not at all, at random, as a wave, or fading and starting again.
        /// </summary>
        public enum FlickerModes { None, Random, Sine, Saw }

        /// <summary>
        /// The colour of the file is halved, and the light reaches a quarter of its power times the root of its strongest channel (mapFUNC_PLIGHT_DATA).
        /// </summary>
        private const float ColorRate = 0.5f;
        private const float RangeRate = 0.25f;

        /// <summary>
        /// The share a character takes (CMap::GetCharaLight), full up to the light's power and then less with the square of the distance.
        /// </summary>
        private const float CharacterRate = 0.4f;

        /// <summary>
        /// The light a fire or a flare throws on the characters (CFuncPointMngr::GetLight).
        /// </summary>
        private const float FirePower = 60f;
        private const float FireRange = 300f;
        private const float FireFlicker = 0.2f;

        public readonly string Name;
        public readonly LightModes LightMode;
        public readonly float Power;
        public readonly float Range;
        public readonly Vector3 LightColor;

        /// <summary>
        /// Whether the characters near it take it, and whether the map's own parts do.
        /// </summary>
        public readonly bool IsLightingCharacters;
        public readonly bool IsLightingMap;
        private readonly FlickerModes FlickerMode;
        private readonly float FlickerDepth;
        private readonly int FlickerPeriod;

        /// <summary>
        /// FUNC_FLAG: the hours the light is on, always when they are the same.
        /// </summary>
        private readonly float StartHour;
        private readonly float EndHour;
        public bool IsShown;
        public Vector3 Position;

        public GridMapPointLight(string Name, bool IsShown, float StartHour, float EndHour, GridMapStatement Statement)
        {
            this.Name = Name;
            this.IsShown = IsShown;
            this.StartHour = StartHour;
            this.EndHour = EndHour;
            Power = Statement.GetNumber(0);
            LightColor = new Vector3(Statement.GetNumber(1), Statement.GetNumber(2), Statement.GetNumber(3)) * ColorRate;
            LightMode = (LightModes)Statement.GetInteger(4);
            IsLightingCharacters = Statement.GetInteger(5) != 0;
            IsLightingMap = Statement.GetInteger(8) == 0;
            FlickerMode = (FlickerModes)Statement.GetInteger(9);
            FlickerDepth = Statement.GetNumber(10);
            FlickerPeriod = (int)Statement.GetNumber(11);
            Range = RangeRate * GetReach();
            Position = Vector3.Zero;
        }

        /// <summary>
        /// The light a fire of the map throws on the characters.
        /// </summary>
        public GridMapPointLight(GridMapFire Fire)
        {
            Name = Fire.Name;
            IsShown = Fire.IsShown;
            StartHour = Fire.StartHour;
            EndHour = Fire.EndHour;
            Power = FirePower * Fire.Scale.Y;
            LightColor = Fire.FireColor;
            LightMode = LightModes.Point;
            IsLightingCharacters = true;
            IsLightingMap = false;
            FlickerMode = FlickerModes.Random;
            FlickerDepth = FireFlicker;
            FlickerPeriod = 0;
            Range = FireRange;
            Position = Fire.Position;
        }

        /// <summary>
        /// The lamp of a part placed on the map, on its own from there on.
        /// </summary>
        public GridMapPointLight(GridMapPointLight Other)
        {
            Name = Other.Name;
            LightMode = Other.LightMode;
            Power = Other.Power;
            Range = Other.Range;
            LightColor = Other.LightColor;
            IsLightingCharacters = Other.IsLightingCharacters;
            IsLightingMap = Other.IsLightingMap;
            FlickerMode = Other.FlickerMode;
            FlickerDepth = Other.FlickerDepth;
            FlickerPeriod = Other.FlickerPeriod;
            StartHour = Other.StartHour;
            EndHour = Other.EndHour;
            IsShown = Other.IsShown;
            Position = Other.Position;
        }

        /// <summary>
        /// The distance at which the light's strongest channel is down to one.
        /// </summary>
        public float GetReach()
        {
            return Power * (float)Math.Sqrt(Math.Max(LightColor.X, Math.Max(LightColor.Y, LightColor.Z)));
        }

        public bool IsOn(float Hour)
        {
            return IsShown && GridMapPiece.IsInHours(Hour, StartHour, EndHour);
        }

        /// <summary>
        /// GetLightAnimeWeight: how strong the light is at that tick.
        /// </summary>
        public float GetFlicker(int Tick, Random Dice)
        {
            if (FlickerMode == FlickerModes.Random)
            {
                return 1f - FlickerDepth + FlickerDepth * (float)Dice.NextDouble();
            }

            if (FlickerMode == FlickerModes.None || FlickerPeriod <= 0)
            {
                return 1f;
            }

            float Phase = (float)(Tick % FlickerPeriod) / FlickerPeriod;
            if (FlickerMode == FlickerModes.Sine)
            {
                return 1f - 0.5f * FlickerDepth * (1f + (float)Math.Sin(MathHelper.TwoPi * Phase));
            }

            return 1f - FlickerDepth * Phase;
        }

        public Vector3 GetCharacterColor(float Distance)
        {
            float Level = Power / Math.Max(1f, Distance);
            return LightColor * CharacterRate * Math.Min(1f, Level * Level);
        }
    }
}
