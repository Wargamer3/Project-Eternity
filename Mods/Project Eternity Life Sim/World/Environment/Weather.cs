using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct Outlook
    {
        public TimePeriod Period;
        public TimePeriod Dying;
        public float Strength;
        public MapZone Zone;
    }

    // Crossfades each weather zone from the period it showed to the one it shows now. The world's global zone and the authored
    // weather zones fade for at least WeatherBlendSeconds, so the global override and the forecast no longer snap.
    [FirstUpdateMethods(nameof(Advance))]
    public static class SkyFade
    {
        public const float WeatherBlendSeconds = 20f;

        class Slot
        {
            public bool Seen;
            public int Signature;
            public TimePeriod Shown;
            public TimePeriod Dying;
            public float Left;
            public float Length;
        }

        static readonly Dictionary<MapZone, Slot> Slots;

        static SkyFade()
        {
            Slots = new Dictionary<MapZone, Slot>();
        }


        public static void Reset()
        {
            Slots.Clear();
        }

        public static void Advance(NavMapGameManager World, double Seconds)
        {
            if (World == null || World.Clock == null)
            {
                return;
            }

            float Step;
            if (Seconds > 0d)
            {
                Step = (float)Seconds;
            }
            else
            {
                Step = 0f;
            }
            EnvironmentManager Root = RootClock(World);
            if (Root != null && Root.GlobalZone != null)
            {
                TimePeriod GlobalNow = Forecast.PickFor(World.Clock, Root.GlobalZone);
                if (World.Clock.Weather != null && World.Clock.Weather.Override != null)
                {
                    GlobalNow = World.Clock.Weather.Override;
                }
                AdvanceZone(Root.GlobalZone, GlobalNow, Step, WeatherBlendSeconds);
            }
            if (World.Clock.Weather != null)
            {
                foreach (MapZone AuthoredZone in World.Clock.Weather.ListZones)
                {
                    AdvanceZone(AuthoredZone, Forecast.PickFor(World.Clock, AuthoredZone), Step, WeatherBlendSeconds);
                }
            }

            IList<MapInfo> ListMaps = World.UpdatedMaps;
            if (ListMaps == null)
            {
                return;
            }

            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Info = ListMaps[M];
                LifeSimMap Map;
                if (Info == null || Info.MapMapContainer == null)
                {
                    Map = null;
                }
                else
                {
                    Map = Info.MapMapContainer.ActiveMap as LifeSimMap;
                }
                if (Map == null || Map.MapEnvironment == null || Map.MapEnvironment.ListMapZone == null)
                {
                    continue;
                }

                for (int Z = 0; Z < Map.MapEnvironment.ListMapZone.Count; Z++)
                {
                    MapZone Zone = Map.MapEnvironment.ListMapZone[Z];
                    if (Zone == null)
                    {
                        continue;
                    }

                    AdvanceZone(Zone, Forecast.PickFor(World.Clock, Zone), Step, 0f);
                }
            }
        }

        // A change of period fades over the dying period's crossfade length, or over MinimumSeconds when that is longer.
        public static void AdvanceZone(MapZone Zone, TimePeriod Now, float Seconds, float MinimumSeconds)
        {
            if (Zone == null)
            {
                return;
            }

            Slot Slot;
            if (!Slots.TryGetValue(Zone, out Slot))
            {
                Slot = new Slot();
                Slots[Zone] = Slot;
            }

            int Signature = SignatureOf(Now);
            if (!Slot.Seen)
            {
                Slot.Seen = true;
                Slot.Signature = Signature;
                Slot.Shown = Copy(Now);
                return;
            }

            if (Signature != Slot.Signature)
            {
                Slot.Dying = Slot.Shown;
                if (Slot.Shown == null)
                {
                    Slot.Left = 0f;
                }
                else
                {
                    Slot.Left = Math.Max(Slot.Shown.CrossfadeLength, MinimumSeconds);
                }
                Slot.Length = Slot.Left;
                Slot.Signature = Signature;
                if (Slot.Left <= 0f)
                {
                    Slot.Dying = null;
                    Slot.Left = 0f;
                }
            }

            Slot.Shown = Copy(Now);
            if (Slot.Left > 0f)
            {
                Slot.Left -= Seconds;
                if (Slot.Left <= 0f)
                {
                    Slot.Left = 0f;
                    Slot.Dying = null;
                }
            }
        }

        public static void Read(MapZone Zone, out TimePeriod Dying, out float Strength)
        {
            Dying = null;
            Strength = 0f;
            Slot Slot;
            if (Zone == null || !Slots.TryGetValue(Zone, out Slot) || Slot.Dying == null || Slot.Left <= 0f || Slot.Length <= 0f)
            {
                return;
            }

            Dying = Slot.Dying;
            Strength = Slot.Left / Slot.Length;
            if (Strength > 1f)
            {
                Strength = 1f;
            }
        }

        static EnvironmentManager RootClock(NavMapGameManager World)
        {
            if (World.RootMapContainer == null || World.RootMapContainer.MapMapContainer == null)
            {
                return null;
            }

            LifeSimMap Root = World.RootMapContainer.MapMapContainer.ActiveMap as LifeSimMap;
            if (Root == null)
            {
                return null;
            }
            else
            {
                return Root.MapEnvironment;
            }
        }

        static TimePeriod Copy(TimePeriod Period)
        {
            if (Period == null)
            {
                return null;
            }
            else
            {
                return new TimePeriod(Period);
            }
        }

        static int SignatureOf(TimePeriod Period)
        {
            if (Period == null)
            {
                return -1;
            }

            // A period starting at another hour fades in even with the same weather; editing a period's values shows at once.
            return ((int)(Period.TimeStart * 4d) << 16) | ((int)Period.WeatherType << 8) | (int)Period.VisibilityType;
        }
    }

    public static class Forecast
    {

        public static TimePeriod Pick(IList<TimePeriod> Periods, double Hour, int Day)
        {
            if (Periods == null || Periods.Count == 0)
            {
                return null;
            }

            TimePeriod Best = null;
            TimePeriod Latest = null;
            for (int P = 0; P < Periods.Count; P++)
            {
                TimePeriod Period = Periods[P];
                if (Period == null || !OnDay(Period, Day))
                {
                    continue;
                }

                if (Latest == null || Period.TimeStart >= Latest.TimeStart)
                {
                    Latest = Period;
                }

                if (Period.TimeStart <= Hour && (Best == null || Period.TimeStart >= Best.TimeStart))
                {
                    Best = Period;
                }
            }

            if (Best != null)
            {
                return Best;
            }

            if (Latest != null)
            {
                return Latest;
            }
            else
            {
                return Periods[0];
            }
        }

        public static MapZone Smallest(IList<MapZone> Zones, float LocalX, float LocalY, float SpanX, float SpanY)
        {
            MapZone Best = null;
            float BestArea = float.MaxValue;
            if (Zones == null)
            {
                return null;
            }

            for (int Z = 0; Z < Zones.Count; Z++)
            {
                MapZone Zone = Zones[Z];
                if (Zone == null || Zone.Shape == null || !Contains(Zone.Shape, LocalX, LocalY, SpanX, SpanY))
                {
                    continue;
                }

                float Area = AreaOf(Zone.Shape, SpanX, SpanY);
                if (Area < BestArea)
                {
                    Best = Zone;
                    BestArea = Area;
                }
            }

            return Best;
        }

        public static TimePeriod At(NavMapGameManager World, float WorldX, float WorldY)
        {
            return Look(World, WorldX, WorldY).Period;
        }

        public static TimePeriod At(WorldClock Clock, MapInfo Root, float WorldX, float WorldY)
        {
            return Look(Clock, Root, WorldX, WorldY).Period;
        }

        public static Outlook Look(NavMapGameManager World, float WorldX, float WorldY)
        {
            if (World == null)
            {
                return new Outlook();
            }

            return Look(World.Clock, World.RootMapContainer, WorldX, WorldY);
        }

        public static Outlook Look(WorldClock Clock, MapInfo Root, float WorldX, float WorldY)
        {
            Outlook Result = new Outlook();
            if (Clock == null)
            {
                return Result;
            }
            if (Clock.PlaytestWeather != null)
            {
                Result.Period = Clock.PlaytestWeather;
                return Result;
            }

            MapInfo Chunk = ChunkCross.At(WorldX, WorldY);
            MapZone Local = null;
            if (Chunk != null && Chunk.MapMapContainer != null)
            {
                float SpanX = Chunk.MapMapContainer.SpanX;
                float SpanY = Chunk.MapMapContainer.SpanY;
                Local = Smallest(ZonesOf(Chunk), WorldX - Chunk.MapMapContainer.OffsetX, WorldY - Chunk.MapMapContainer.OffsetY, SpanX, SpanY);
            }

            if (Clock.Weather != null)
            {
                MapZone Authored = Smallest(Clock.Weather.ListZones, WorldX, WorldY, 0f, 0f);
                if (Authored != null && (Local == null || AreaOf(Authored.Shape, 0f, 0f) <= AreaOf(Local.Shape, Chunk.MapMapContainer.SpanX, Chunk.MapMapContainer.SpanY)))
                {
                    Local = Authored;
                }
                if (Local == null && Clock.Weather.Override != null)
                {
                    Result.Zone = GlobalZone(Root);
                    Result.Period = Clock.Weather.Override;
                    SkyFade.Read(Result.Zone, out Result.Dying, out Result.Strength);
                    return Result;
                }
            }
            if (Local != null)
            {
                Result.Zone = Local;
            }
            else
            {
                Result.Zone = GlobalZone(Root);
            }
            Result.Period = PickFor(Clock, Result.Zone);
            SkyFade.Read(Result.Zone, out Result.Dying, out Result.Strength);
            return Result;
        }

        // The period a zone shows at the clock's hour. A zone without periods, or no zone, follows the world forecast.
        public static TimePeriod PickFor(WorldClock Clock, MapZone Zone)
        {
            IList<TimePeriod> ListPeriods;
            if (Zone == null)
            {
                ListPeriods = null;
            }
            else
            {
                ListPeriods = Zone.ListTimePeriod;
            }
            if ((ListPeriods == null || ListPeriods.Count == 0) && Clock.Weather != null)
            {
                ListPeriods = Clock.Weather.ListForecast;
            }
            return Pick(ListPeriods, Clock.Hour, Clock.Day);
        }

        public static void SetGlobal(NavMapGameManager World, TimePeriod.WeatherTypes Weather, TimePeriod.VisibilityTypes Visibility)
        {
            if (World == null || World.Clock == null)
            {
                return;
            }
            if (World.Clock.Weather == null)
            {
                World.Clock.Weather = new WorldWeather();
            }
            TimePeriod Period = new TimePeriod("Weather");
            Period.SetWeather(Weather, Visibility);
            World.Clock.Weather.Override = Period;
        }

        public static int Influence(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0;
            }

            int Value = FromWeather(Period.WeatherType);
            if (Period.VisibilityType == TimePeriod.VisibilityTypes.FogOfWar && Value > -4)
            {
                Value = -4;
            }

            return Value;
        }

        public static int Apply(int Points, TimePeriod Period, bool Sheltered)
        {
            if (!Sheltered)
            {
                Points += Influence(Period);
            }

            return Points;
        }

        public static int Blended(TimePeriod Period, TimePeriod Dying, float Strength)
        {
            int Now = Influence(Period);
            if (Dying == null || Strength <= 0f)
            {
                return Now;
            }

            int Was = Influence(Dying);
            return (int)Math.Round(Was * Strength + Now * (1f - Strength));
        }

        public static int Apply(int Points, Outlook Sky, bool Sheltered)
        {
            if (Sheltered)
            {
                return Points;
            }

            return Points + Blended(Sky.Period, Sky.Dying, Sky.Strength);
        }

        public static bool Falls(TimePeriod Period, bool Sheltered)
        {
            if (Sheltered || Period == null)
            {
                return false;
            }

            return Period.Rain > 0f;
        }

        public static bool Cloudy(TimePeriod Period)
        {
            if (Period == null)
            {
                return false;
            }

            return Period.WeatherType == TimePeriod.WeatherTypes.SomeClouds || Period.WeatherType == TimePeriod.WeatherTypes.Cloudy || Period.WeatherType == TimePeriod.WeatherTypes.Thunderstorm;
        }

        static int FromWeather(TimePeriod.WeatherTypes Weather)
        {
            if (Weather == TimePeriod.WeatherTypes.SomeClouds || Weather == TimePeriod.WeatherTypes.Cloudy)
            {
                return -2;
            }

            if (Weather == TimePeriod.WeatherTypes.SmallRain)
            {
                return -6;
            }

            if (Weather == TimePeriod.WeatherTypes.HeavyRain)
            {
                return -8;
            }

            if (Weather == TimePeriod.WeatherTypes.Thunderstorm)
            {
                return -12;
            }

            return 0;
        }

        static bool OnDay(TimePeriod Period, int Day)
        {
            int Start = (int)Period.DayStart;
            return Start == 0 || Start == Day;
        }

        public static bool Contains(ZoneShape Shape, float LocalX, float LocalY, float SpanX, float SpanY)
        {
            if (Shape == null)
            {
                return false;
            }

            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Full)
            {
                return LocalX >= 0f && LocalY >= 0f && (SpanX <= 0f || LocalX < SpanX) && (SpanY <= 0f || LocalY < SpanY);
            }

            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
            {
                float DX = LocalX - Shape.Position.X;
                float DY = LocalY - Shape.Position.Y;
                return DX * DX + DY * DY <= Shape.Radius * Shape.Radius;
            }

            return LocalX >= Shape.Position.X && LocalY >= Shape.Position.Y && LocalX < Shape.Position.X + Shape.Size.X && LocalY < Shape.Position.Y + Shape.Size.Y;
        }

        public static float AreaOf(ZoneShape Shape, float SpanX, float SpanY)
        {
            if (Shape == null)
            {
                return float.MaxValue;
            }

            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Full)
            {
                float Wide;
                if (SpanX > 0f)
                {
                    Wide = SpanX;
                }
                else
                {
                    Wide = 100000f;
                }
                float Deep;
                if (SpanY > 0f)
                {
                    Deep = SpanY;
                }
                else
                {
                    Deep = Wide;
                }
                return Wide * Deep;
            }

            if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
            {
                return Shape.Radius * Shape.Radius * 3.14159f;
            }

            return Shape.Size.X * Shape.Size.Y;
        }

        static IList<MapZone> ZonesOf(MapInfo Chunk)
        {
            LifeSimMap Map = Chunk.MapMapContainer.ActiveMap as LifeSimMap;
            if (Map == null || Map.MapEnvironment == null)
            {
                return null;
            }

            return Map.MapEnvironment.ListMapZone;
        }

        static MapZone GlobalZone(MapInfo RootChunk)
        {
            if (RootChunk == null || RootChunk.MapMapContainer == null)
            {
                return null;
            }

            LifeSimMap Root = RootChunk.MapMapContainer.ActiveMap as LifeSimMap;
            if (Root == null || Root.MapEnvironment == null)
            {
                return null;
            }

            return Root.MapEnvironment.GlobalZone;
        }
    }
}
