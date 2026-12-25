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

        public float Rain;
        public float Snow;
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
            Fog = ActiveTimePeriod.FogDensity;
            CloudCover = ActiveTimePeriod.CloudCover;
            CloudDarkness = ActiveTimePeriod.CloudDarkness;
            StrikesPerMinute = ActiveTimePeriod.LightningRate;
            Wind = new Vector2(MathF.Cos(WindAngle), MathF.Sin(WindAngle)) * ActiveTimePeriod.WindSpeed;
        }

        public bool IsVisible()
        {
            return Rain > 0 || Snow > 0 || Fog > 0 || GetGustStrength() > 0;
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
            Blend.Fog = MathHelper.Lerp(Start.Fog, End.Fog, Progress);
            Blend.CloudCover = MathHelper.Lerp(Start.CloudCover, End.CloudCover, Progress);
            Blend.CloudDarkness = MathHelper.Lerp(Start.CloudDarkness, End.CloudDarkness, Progress);
            Blend.StrikesPerMinute = MathHelper.Lerp(Start.StrikesPerMinute, End.StrikesPerMinute, Progress);
            Blend.Wind = Vector2.Lerp(Start.Wind, End.Wind, Progress);

            return Blend;
        }
    }
}
