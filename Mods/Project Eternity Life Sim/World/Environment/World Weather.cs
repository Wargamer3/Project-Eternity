using System.Collections.Generic;
using System.IO;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class WorldWeather
    {
        public enum Presets { Sunny, SomeClouds, Cloudy, LightRain, HeavyRain, Thunderstorm, Fog }

        internal static readonly string[] ArrayNames;
        static readonly TimePeriod.WeatherTypes[] ArrayWeather;
        internal readonly List<MapZone> ListZones;
        internal readonly List<TimePeriod> ListForecast;
        internal TimePeriod Override;
        internal int ZoneRevision;

        static WorldWeather()
        {
            ArrayNames = new string[] { "Sunny", "Some clouds", "Cloudy", "Light rain", "Heavy rain", "Thunderstorm", "Fog" };
            ArrayWeather = new TimePeriod.WeatherTypes[] { TimePeriod.WeatherTypes.Regular, TimePeriod.WeatherTypes.SomeClouds, TimePeriod.WeatherTypes.Cloudy,
                TimePeriod.WeatherTypes.SmallRain, TimePeriod.WeatherTypes.HeavyRain, TimePeriod.WeatherTypes.Thunderstorm, TimePeriod.WeatherTypes.Regular };
        }

        internal WorldWeather()
        {
            ListZones = new List<MapZone>();
            ListForecast = new List<TimePeriod>();
            AddPeriod(Presets.Fog, 5);
            AddPeriod(Presets.Sunny, 8);
            AddPeriod(Presets.SomeClouds, 15);
            AddPeriod(Presets.Cloudy, 20);
        }

        void AddPeriod(Presets Preset, int Hour)
        {
            TimePeriod Period = PeriodFor(System.Convert.ToInt32(Preset));
            Period.TimeStart = Hour;
            ListForecast.Add(Period);
        }

        internal static TimePeriod PeriodFor(int Index)
        {
            TimePeriod Period = new TimePeriod(ArrayNames[Index]);
            if (Index == System.Convert.ToInt32(Presets.Fog))
            {
                Period.SetWeather(ArrayWeather[Index], TimePeriod.VisibilityTypes.FogOfWar);
            }
            else
            {
                Period.SetWeather(ArrayWeather[Index], TimePeriod.VisibilityTypes.Regular);
            }
            return Period;
        }

        internal static int IndexOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return -1;
            }
            if (Period.VisibilityType == TimePeriod.VisibilityTypes.FogOfWar)
            {
                return System.Convert.ToInt32(Presets.Fog);
            }
            return System.Array.IndexOf(ArrayWeather, Period.WeatherType);
        }

        internal static string Describe(TimePeriod Period)
        {
            int Index = IndexOf(Period);
            if (Index >= 0)
            {
                return ArrayNames[Index];
            }
            if (Period != null)
            {
                return Period.WeatherType.ToString();
            }
            return "Sunny";
        }

        // Worlds saved before format 21 have no forecast and keep the default one.
        internal void Read(BinaryReader Reader, bool HasForecast)
        {
            if (Reader.ReadBoolean())
            {
                Override = new TimePeriod(Reader);
            }
            int Count = Reader.ReadInt32();
            for (int Z = 0; Z < Count; Z++)
            {
                ListZones.Add(new MapZoneLifeSim(Reader, null));
            }

            if (HasForecast)
            {
                ListForecast.Clear();
                int ForecastCount = Reader.ReadInt32();
                for (int P = 0; P < ForecastCount; P++)
                {
                    ListForecast.Add(new TimePeriod(Reader));
                }
            }
        }

        internal void Save(BinaryWriter Writer)
        {
            Writer.Write(Override != null);
            if (Override != null)
            {
                Override.Save(Writer);
            }
            Writer.Write(ListZones.Count);
            foreach (MapZone Zone in ListZones)
            {
                Zone.Save(Writer);
            }

            Writer.Write(ListForecast.Count);
            foreach (TimePeriod ForecastPeriod in ListForecast)
            {
                ForecastPeriod.Save(Writer);
            }
        }
    }
}

