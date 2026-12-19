using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One blast shown on the mini map where it happened, in simulation units, until its duration runs out.
    /// </summary>
    public class MiniMapBlast
    {
        public enum MiniMapBlastTypes { AirBlast, EMP, Smoke, ShipExplosion }

        public readonly MiniMapBlastTypes BlastType;
        public readonly Vector3 Location;
        public readonly float Radius;
        public readonly float Duration;
        public float TimeElapsed;

        public bool IsFinished
        {
            get
            {
                return TimeElapsed >= Duration;
            }
        }

        public MiniMapBlast(MiniMapBlastTypes BlastType, Vector3 Location, float Radius, float Duration)
        {
            this.BlastType = BlastType;
            this.Location = Location;
            this.Radius = Radius;
            this.Duration = Duration;

            TimeElapsed = 0f;
        }
    }
}
