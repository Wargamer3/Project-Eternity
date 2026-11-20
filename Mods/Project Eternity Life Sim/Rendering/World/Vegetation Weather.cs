using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class VegetationWeather
    {
        private static readonly Stopwatch WindClock;

        public static float Seconds
        {
            get { return System.Convert.ToSingle(WindClock.Elapsed.TotalSeconds); }
        }

        static VegetationWeather()
        {
            WindClock = Stopwatch.StartNew();
        }

        public static Vector2 GetWindDirection()
        {
            Vector2 Wind = Climate.Now.Wind;
            if (Wind.LengthSquared() < 0.01f)
            {
                Wind = new Vector2(1f, 0.2f);
            }
            return Vector2.Normalize(Wind);
        }
    }
}
