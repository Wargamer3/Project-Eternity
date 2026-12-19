using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The blasts the native radar map shows, added by the weapons and the knock outs as they happen.
    /// As in the original, an air blast and a cannon ball's explosion are the same red explosion, sized by the air blast's radius,
    /// and an EMP is a green explosion sized by its own. A smoke screen and a ship's explosion have their own radius and duration from the race scene.
    /// </summary>
    public class RaceMiniMapBlasts
    {
        private const float ExplosionDuration = 1.5f;
        private const float SmokeDuration = 3.1f;
        private const float SmokeRadius = 25000f;
        private const float ShipExplosionDuration = 3f;
        private const float ShipExplosionRadius = 50000f;

        private readonly float AirBlastRadius;
        private readonly float EMPRadius;
        public readonly List<MiniMapBlast> ListBlast;

        public RaceMiniMapBlasts(float AirBlastRadius, float EMPRadius)
        {
            this.AirBlastRadius = AirBlastRadius;
            this.EMPRadius = EMPRadius;

            ListBlast = new List<MiniMapBlast>();
        }

        public void AddAirBlast(Vector3 Location)
        {
            ListBlast.Add(new MiniMapBlast(MiniMapBlast.MiniMapBlastTypes.AirBlast, Location, AirBlastRadius, ExplosionDuration));
        }

        public void AddEMP(Vector3 Location)
        {
            ListBlast.Add(new MiniMapBlast(MiniMapBlast.MiniMapBlastTypes.EMP, Location, EMPRadius, ExplosionDuration));
        }

        public void AddSmoke(Vector3 Location)
        {
            ListBlast.Add(new MiniMapBlast(MiniMapBlast.MiniMapBlastTypes.Smoke, Location, SmokeRadius, SmokeDuration));
        }

        public void AddShipExplosion(Vector3 Location)
        {
            ListBlast.Add(new MiniMapBlast(MiniMapBlast.MiniMapBlastTypes.ShipExplosion, Location, ShipExplosionRadius, ShipExplosionDuration));
        }

        public void Update(float DeltaTime)
        {
            for (int B = ListBlast.Count - 1; B >= 0; --B)
            {
                MiniMapBlast ActiveBlast = ListBlast[B];
                ActiveBlast.TimeElapsed += DeltaTime;
                if (ActiveBlast.IsFinished)
                {
                    ListBlast.RemoveAt(B);
                }
            }
        }
    }
}
