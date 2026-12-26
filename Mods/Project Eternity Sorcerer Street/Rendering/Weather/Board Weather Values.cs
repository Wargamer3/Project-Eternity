using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The weather shown at one moment, which can be halfway between two periods.
    /// </summary>
    public struct BoardWeatherValues
    {
        private const float LightestGustSpeed = 4f;
        private const float StrongestGustSpeed = 8f;
        // A sandstorm hides the scenery like this much fog.
        private const float SandFog = 0.8f;

        private static readonly Vector3 FogColor = new Vector3(0.86f, 0.9f, 0.95f);
        private static readonly Vector3 SandColor = new Vector3(0.85f, 0.66f, 0.42f);

        public float Rain;
        public float Snow;
        public float Sand;
        public float Petals;
        public float Leaves;
        public float Fireflies;
        public float Fog;
        public float CloudCover;
        public float CloudDarkness;
        public float StrikesPerMinute;
        public Vector2 Wind;

        public BoardWeatherValues(TimePeriod ActiveTimePeriod)
        {
            float WindAngle = MathHelper.ToRadians(ActiveTimePeriod.WindDirection);

            Rain = ActiveTimePeriod.Rain;
            Snow = ActiveTimePeriod.Snow;
            Sand = 0f;
            Petals = 0f;
            Leaves = 0f;
            Fireflies = 0f;
            Fog = ActiveTimePeriod.FogDensity;
            CloudCover = ActiveTimePeriod.CloudCover;
            CloudDarkness = ActiveTimePeriod.CloudDarkness;
            StrikesPerMinute = ActiveTimePeriod.LightningRate;
            Wind = new Vector2(MathF.Cos(WindAngle), MathF.Sin(WindAngle)) * ActiveTimePeriod.WindSpeed;

            switch (ActiveTimePeriod.WeatherType)
            {
                case TimePeriod.WeatherTypes.Sandstorm:
                    Sand = 1f;
                    break;

                case TimePeriod.WeatherTypes.CherryBlosom:
                    Petals = 1f;
                    break;

                case TimePeriod.WeatherTypes.FallingLeaves:
                    Leaves = 1f;
                    break;

                case TimePeriod.WeatherTypes.Fireflies:
                    Fireflies = 1f;
                    break;
            }
        }

        public bool IsVisible()
        {
            return HasParticles() || Fog > 0 || GetGustStrength() > 0;
        }

        public bool HasParticles()
        {
            return Rain > 0 || Snow > 0 || Sand > 0 || Petals > 0 || Leaves > 0 || Fireflies > 0;
        }

        /// <summary>
        /// The fog, or the dust of a sandstorm, from 0 to 1.
        /// </summary>
        public float GetFogStrength()
        {
            return Math.Max(Fog, Sand * SandFog);
        }

        public Vector3 GetFogColor()
        {
            return Vector3.Lerp(FogColor, SandColor, Sand);
        }

        public Vector3 GetGustColor()
        {
            return Vector3.Lerp(Vector3.One, SandColor, Sand);
        }

        /// <summary>
        /// Only a strong wind can be seen, from 0 to 1.
        /// </summary>
        public float GetGustStrength()
        {
            return MathHelper.Clamp((Wind.Length() - LightestGustSpeed) / (StrongestGustSpeed - LightestGustSpeed), 0f, 1f);
        }

        public static BoardWeatherValues Lerp(BoardWeatherValues Start, BoardWeatherValues End, float Progress)
        {
            BoardWeatherValues Blend = End;
            Blend.Rain = MathHelper.Lerp(Start.Rain, End.Rain, Progress);
            Blend.Snow = MathHelper.Lerp(Start.Snow, End.Snow, Progress);
            Blend.Sand = MathHelper.Lerp(Start.Sand, End.Sand, Progress);
            Blend.Petals = MathHelper.Lerp(Start.Petals, End.Petals, Progress);
            Blend.Leaves = MathHelper.Lerp(Start.Leaves, End.Leaves, Progress);
            Blend.Fireflies = MathHelper.Lerp(Start.Fireflies, End.Fireflies, Progress);
            Blend.Fog = MathHelper.Lerp(Start.Fog, End.Fog, Progress);
            Blend.CloudCover = MathHelper.Lerp(Start.CloudCover, End.CloudCover, Progress);
            Blend.CloudDarkness = MathHelper.Lerp(Start.CloudDarkness, End.CloudDarkness, Progress);
            Blend.StrikesPerMinute = MathHelper.Lerp(Start.StrikesPerMinute, End.StrikesPerMinute, Progress);
            Blend.Wind = Vector2.Lerp(Start.Wind, End.Wind, Progress);

            return Blend;
        }
    }
}
