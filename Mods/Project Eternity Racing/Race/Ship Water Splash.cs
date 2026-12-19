using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One splash or ripple a water volume started for a ship, in simulation units: the system of the race's effects file it plays, where it lies,
    /// the level direction its X axis follows, none for a splash, which lies along the simulation's axes, its scale and the value of its parameter:
    /// a splash's velocity or a ripple's size.
    /// </summary>
    public class ShipWaterSplash
    {
        public enum WaterSplashTypes { Splash, Ripple }

        public readonly WaterSplashTypes SplashType;
        public readonly string SystemName;
        public readonly Vector3 Location;
        public readonly Vector3 Forward;
        public readonly float Scale;
        public readonly Vector3 ParameterValue;

        public ShipWaterSplash(WaterSplashTypes SplashType, string SystemName, Vector3 Location, Vector3 Forward, float Scale, Vector3 ParameterValue)
        {
            this.SplashType = SplashType;
            this.SystemName = SystemName;
            this.Location = Location;
            this.Forward = Forward;
            this.Scale = Scale;
            this.ParameterValue = ParameterValue;
        }
    }
}
