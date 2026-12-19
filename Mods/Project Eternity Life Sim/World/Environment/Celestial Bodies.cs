using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the sun and the moon stand at an hour of the world's clock, for the sky that draws them and the rules that light the world by them.
    public static class CelestialBodies
    {
        // The moon goes round once every LunarDays days: it rises with the sun when new, and at sunset when full.
        public const float LunarDays = 8f;
        // The first night of a new world has a waxing moon three days old.
        public const float FirstMoonAge = 3f;

        // The direction of the sun. It turns around the sky at 15 degrees per hour, starting from the east at six.
        public static Vector3 GetSunDirection(double Hour)
        {
            double Wrapped = Hour % 24d;
            if (Wrapped < 0d)
            {
                Wrapped += 24d;
            }

            float Angle = (float)((Wrapped - 6d) / 12d * Math.PI);
            float Elev = (float)Math.Sin(Angle) * 0.92f;
            float Horizontal = (float)Math.Sqrt(Math.Max(0f, 1f - Elev * Elev));
            Vector3 Sun = new Vector3((float)Math.Cos(Angle) * Horizontal, Elev, (float)Math.Sin(Angle) * Horizontal);
            if (Sun.LengthSquared() < 0.0001f)
            {
                return Vector3.Up;
            }

            Sun.Normalize();
            return Sun;
        }

        // The part of its round the moon has gone through, from 0 when new to 1 when new again.
        public static double GetMoonAge(int DayIndex, double Hour)
        {
            double Age = (DayIndex + Hour / 24d + FirstMoonAge) / LunarDays;
            return Age - Math.Floor(Age);
        }

        // The moon follows the sun's path, behind it by its age: a new moon is beside the sun and a full moon across the sky from it.
        public static Vector3 GetMoonDirection(int DayIndex, double Hour)
        {
            return GetSunDirection(Hour - GetMoonAge(DayIndex, Hour) * 24d);
        }

        // The lit part of the moon's face, from 0 when new to 1 when full.
        public static float GetMoonFullness(int DayIndex, double Hour)
        {
            return (1f - (float)Math.Cos(GetMoonAge(DayIndex, Hour) * Math.PI * 2d)) * 0.5f;
        }
    }
}
