using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far people and creatures notice each other outside the dungeons.
    public static class OutdoorSight
    {
        private const float DayMeters = 12f;
        private const float NightMeters = 5f;

        // NearRange: how far the viewer notices what is around them in every case, as someone asleep does.
        public static float GetRange(PlayerCharacter Viewer, float NearRange)
        {
            NavMapGameManager Manager = Viewer.SharedMapContex.RootMapContainer;
            if (Manager == null || !Manager.HasWideSight || Viewer.Movement.BedRest.Active)
            {
                return NearRange;
            }

            float Meters = NightMeters;
            if (DayLight.IsDay(Manager.Clock.Hour))
            {
                Meters = DayMeters;
            }

            return Math.Max(NearRange, Meters * PracticeMath.UnitsPerMeter);
        }
    }
}
