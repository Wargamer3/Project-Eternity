using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct FieldSample
    {
        public Vector2 Wind;
        public float Strength;
        public float Rain;
        public float Snow;
        public float WetGround;
    }

    [FirstUpdateMethods(nameof(Advance), nameof(SampleSky), nameof(Drench))]
    public static class Climate
    {
        public static FieldSample Now;
        public static Vector2 MeadowWindOffset { get; private set; }

        public static void Advance(NavMapGameManager World, float Dt)
        {
            if (Dt < 0f)
            {
                Dt = 0f;
            }

            if (Dt > 0.1f)
            {
                Dt = 0.1f;
            }

            FieldSample Next = Now;
            Outlook Sky = SampleSky(World);
            Next.Strength = StrengthOf(Sky);
            Next.Rain = RainOf(Sky);
            Next.Snow = SnowOf(Sky);
            SnowCover.Advance(Dt, Next.Snow, Next.Rain);
            // The periods give the wind's direction; it veers a little either side of it over the day.
            float Veer = 0f;
            if (World != null && World.Clock != null)
            {
                Veer = (float)System.Math.Sin(World.Clock.Day * 1.7 + World.Clock.Hour * 0.8) * 0.3f;
            }

            Vector2 Blown = WindOf(Sky);
            float Cos = (float)System.Math.Cos(Veer);
            float Sin = (float)System.Math.Sin(Veer);
            Next.Wind = new Vector2(Blown.X * Cos - Blown.Y * Sin, Blown.X * Sin + Blown.Y * Cos);
            // Accumulate travel so a change in wind direction never relocates a gust.
            Vector2 Offset = MeadowWindOffset + Next.Wind * (26f * Dt);
            MeadowWindOffset = new Vector2(Offset.X % 8192f, Offset.Y % 16384f);
            if (Next.Rain > 0.05f)
            {
                Next.WetGround += Dt * Next.Rain * 0.14f;
                if (Next.WetGround > 1f)
                {
                    Next.WetGround = 1f;
                }
            }
            else if (Next.WetGround > 0f)
            {
                Next.WetGround -= Dt * 0.02f;
                if (Next.WetGround < 0f)
                {
                    Next.WetGround = 0f;
                }
            }

            Now = Next;
        }

        public static void Drench(NavMapGameManager World, float Dt)
        {
            if (World == null || World.UpdatedMaps == null)
            {
                return;
            }

            IList<MapInfo> ListMaps = World.UpdatedMaps;
            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Info = ListMaps[M];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Info.People.Count; P++)
                {
                    PlayerCharacter Person = Info.People[P];
                    if (Person != null)
                    {
                        Vector3 Shift = ChunkOrigin.Shift(Info);
                        float Rain = RainOf(Forecast.Look(World, Shift.X + Person.Position.X, Shift.Z + Person.Position.Y));
                        Drench(Person, Dt, Rain);
                    }
                }
            }
        }

        public static void Drench(PlayerCharacter Who, float Dt)
        {
            Drench(Who, Dt, Now.Rain);
        }

        static void Drench(PlayerCharacter Who, float Dt, float Rain)
        {
            if (Who == null || Who.Movement.WasInWater || Dt <= 0f)
            {
                return;
            }

            if (Rain > 0.05f && !Roof(Who))
            {
                float Through = 1f;
                if (Who.SharedMapContex != null && Who.SharedMapContex.CurrentMapInfo != null)
                {
                    Vector3 Shift = ChunkOrigin.Shift(Who.SharedMapContex.CurrentMapInfo);
                    Through = ForestScatter.Shade(Who.Position.X + Shift.X, Who.Position.Y + Shift.Z);
                }

                float Cap = 0.22f + 0.33f * Through;
                if (Who.Movement.WetAmount < Cap)
                {
                    Who.Movement.WetAmount += Dt * Rain * 0.28f * Through;
                    if (Who.Movement.WetAmount > Cap)
                    {
                        Who.Movement.WetAmount = Cap;
                    }
                }

                return;
            }

            if (Who.Movement.WetAmount <= 0f)
            {
                return;
            }

            Who.Movement.WetAmount -= Dt / WaterPlace.DrySeconds;
            if (Who.Movement.WetAmount < 0f)
            {
                Who.Movement.WetAmount = 0f;
                Who.Movement.WetLine = 0f;
            }
        }

        public static bool Roof(PlayerCharacter Who)
        {
            if (Who == null || Who.SharedMapContex == null)
            {
                return false;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return false;
            }

            if (Motives.Sheltered(Here, Who.Position.X, Who.Position.Y, BuildFloor.Index(Who.Position.Z)))
            {
                return true;
            }
            return RockCover.IsUnderRock(Here, Who.Position.X, Who.Position.Y, Who.Position.Z + ListenerShelter.CeilingClearance);
        }

        static Outlook SampleSky(NavMapGameManager World)
        {
            if (World == null)
            {
                return new Outlook();
            }

            if (World.ListLocalPlayer != null)
            {
                foreach (PlayerOverseer Player in World.ListLocalPlayer)
                {
                    if (Player != null && Player.Camera != null)
                    {
                        Vector3 Focus = Player.Camera.LookAtTarget;
                        return Forecast.Look(World, Focus.X, Focus.Z);
                    }
                }
            }

            float X = 0f;
            float Z = 0f;
            IList<MapInfo> ListMaps = World.UpdatedMaps;
            if (ListMaps != null)
            {
                for (int M = 0; M < ListMaps.Count; M++)
                {
                    MapInfo Info = ListMaps[M];
                    if (Info == null || Info.People == null || Info.People.Count == 0 || Info.People[0] == null)
                    {
                        continue;
                    }

                    Vector3 Shift = ChunkOrigin.Shift(Info);
                    X = Info.People[0].Position.X + Shift.X;
                    Z = Info.People[0].Position.Y + Shift.Z;
                    break;
                }
            }

            return Forecast.Look(World, X, Z);
        }

        // The wind a period blows, along its direction at its speed, blended with the fading period's.
        static Vector2 WindOf(Outlook Sky)
        {
            Vector2 Now = OneWind(Sky.Period);
            if (Sky.Dying == null || Sky.Strength <= 0f)
            {
                return Now;
            }

            return Vector2.Lerp(Now, OneWind(Sky.Dying), Sky.Strength);
        }

        static Vector2 OneWind(TimePeriod Period)
        {
            float Angle = 0.4f;
            float Speed = 2.2f;
            if (Period != null)
            {
                Angle = MathHelper.ToRadians(Period.WindDirection);
                Speed = Period.WindSpeed;
            }

            return new Vector2((float)System.Math.Cos(Angle), (float)System.Math.Sin(Angle)) * Speed;
        }

        static float StrengthOf(Outlook Sky)
        {
            float Now = OneStrength(Sky.Period);
            if (Sky.Dying == null || Sky.Strength <= 0f)
            {
                return Now;
            }

            float Was = OneStrength(Sky.Dying);
            return Now + (Was - Now) * Sky.Strength;
        }

        internal static float RainOf(Outlook Sky)
        {
            float Now = OneRain(Sky.Period);
            if (Sky.Dying == null || Sky.Strength <= 0f)
            {
                return Now;
            }

            float Was = OneRain(Sky.Dying);
            return Now + (Was - Now) * Sky.Strength;
        }

        static float SnowOf(Outlook Sky)
        {
            float Snow = Snowfall(Sky.Period);
            if (Sky.Dying != null && Sky.Strength > 0f)
            {
                Snow = MathHelper.Lerp(Snow, Snowfall(Sky.Dying), Sky.Strength);
            }
            return Snow;
        }

        public static float Snowfall(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0f;
            }

            return Period.Snow;
        }

        static float OneStrength(TimePeriod Period)
        {
            if (Period == null)
            {
                return 2.2f;
            }

            return Period.WindSpeed;
        }

        static float OneRain(TimePeriod Period)
        {
            if (Period == null)
            {
                return 0f;
            }

            return Period.Rain;
        }
    }
}
