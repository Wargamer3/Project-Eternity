using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The weather chosen for a match: the one of its board, none, or another one every few rounds.
    /// </summary>
    public class MatchWeather
    {
        public enum WeatherChoices { Board, None, Random }

        private const int RandomWeatherRoundCount = 8;
        private const float RandomWeatherFadeInSeconds = 20f;

        private readonly Random WeatherRandom;
        private readonly TimePeriod ClearWeather;
        private readonly List<TimePeriod> ListRandomWeather;
        private int RandomWeatherIndex;
        private int RemainingRounds;
        public WeatherChoices WeatherChoice;

        public MatchWeather()
        {
            WeatherRandom = new Random();
            ClearWeather = new TimePeriod("Clear");
            ListRandomWeather = new List<TimePeriod>();
            AddRandomWeather(TimePeriod.WeatherTypes.Regular, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.Windy, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.Cloudy, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.SmallRain, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.HeavyRain, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.Thunderstorm, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.LightSnow, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.HeavySnow, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.Regular, TimePeriod.VisibilityTypes.FogOfWar);
            AddRandomWeather(TimePeriod.WeatherTypes.Sandstorm, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.CherryBlosom, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.FallingLeaves, TimePeriod.VisibilityTypes.Regular);
            AddRandomWeather(TimePeriod.WeatherTypes.Fireflies, TimePeriod.VisibilityTypes.Regular);
            RandomWeatherIndex = WeatherRandom.Next(ListRandomWeather.Count);
            RemainingRounds = RandomWeatherRoundCount;
        }

        private void AddRandomWeather(TimePeriod.WeatherTypes WeatherType, TimePeriod.VisibilityTypes VisibilityType)
        {
            TimePeriod NewWeather = new TimePeriod(WeatherType.ToString());
            NewWeather.SetWeather(WeatherType, VisibilityType);
            NewWeather.CrossfadeLength = RandomWeatherFadeInSeconds;
            ListRandomWeather.Add(NewWeather);
        }

        /// <summary>
        /// The random weather needs a sky, so a board without one keeps its own.
        /// </summary>
        public bool IsBoardWeatherUsed(TimePeriod BoardTimePeriod)
        {
            if (WeatherChoice == WeatherChoices.Random)
            {
                return BoardTimePeriod.SkyType == TimePeriod.SkyTypes.Disabled;
            }

            return WeatherChoice == WeatherChoices.Board;
        }

        public TimePeriod GetWeather(TimePeriod BoardTimePeriod)
        {
            if (IsBoardWeatherUsed(BoardTimePeriod))
            {
                return BoardTimePeriod;
            }
            if (WeatherChoice == WeatherChoices.Random)
            {
                return ListRandomWeather[RandomWeatherIndex];
            }

            return ClearWeather;
        }

        /// <summary>
        /// Every weather the match can show on this board.
        /// </summary>
        public List<TimePeriod> GetPossibleWeathers(MapZone BoardZone)
        {
            if (IsBoardWeatherUsed(BoardZone.GetCurrentTimePeriod()))
            {
                return BoardZone.ListTimePeriod;
            }
            if (WeatherChoice == WeatherChoices.Random)
            {
                return ListRandomWeather;
            }

            return new List<TimePeriod> { ClearWeather };
        }

        public void StartRound()
        {
            --RemainingRounds;
            if (RemainingRounds <= 0)
            {
                RemainingRounds = RandomWeatherRoundCount;
                // Never the same weather twice in a row.
                int SkippedWeathers = 1 + WeatherRandom.Next(ListRandomWeather.Count - 1);
                RandomWeatherIndex = (RandomWeatherIndex + SkippedWeathers) % ListRandomWeather.Count;
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((byte)WeatherChoice);
            BW.Write(RandomWeatherIndex);
            BW.Write(RemainingRounds);
        }

        public void Load(BinaryReader BR)
        {
            WeatherChoice = (WeatherChoices)BR.ReadByte();
            RandomWeatherIndex = BR.ReadInt32();
            RemainingRounds = BR.ReadInt32();
        }
    }
}
