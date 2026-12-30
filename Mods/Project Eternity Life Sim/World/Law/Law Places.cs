using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a witness goes to tell what they saw: to the nearest guard on duty, or else to the village hall, or else to a neighbor's door.
    public static class LawPlaces
    {
        private const string HallName = "Hall";
        // A witness gets away from what they saw before they tell a neighbor.
        private const float SafeMeters = 12f;

        // The guard on duty in the witness's town that is the nearest, or null.
        public static PlayerCharacter GetNearestGuard(PlayerCharacter Witness)
        {
            int Town = WorkSchedule.GetPerson(Witness).Town;
            PlayerCharacter NearestGuard = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                TownPerson Person = TownLife.Book.Find(Resident.TownPersonId);
                if (Resident == Witness || Person.Town != Town || Person.Job != TownPerson.Jobs.Guard || !Person.IsOnShift(WorkSchedule.GetHour(Resident)) || Resident.CurrentHP <= 0)
                {
                    continue;
                }

                float Distance = Vector2.Distance(TownLife.GetPlace(Person), TownLife.GetPlace(WorkSchedule.GetPerson(Witness)));
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestGuard = Resident;
                }
            }

            return NearestGuard;
        }

        // Null when the town has no other building with a door.
        public static BuildingZone GetNearestHall(PlayerCharacter Witness)
        {
            TownPerson Person = WorkSchedule.GetPerson(Witness);
            Vector2 Here = TownLife.GetPlace(Person);
            BuildingZone NearestPlace = null;
            float NearestDistance = float.MaxValue;
            bool FoundHall = false;
            foreach (BuildingZone Building in WorldStream.Lots.Lots)
            {
                if (Building.Town != Person.Town || Building.Id == Person.HomeLotId || Building.Door == Vector3.Zero)
                {
                    continue;
                }

                bool IsHall = Building.Name != null && Building.Name.Contains(HallName, StringComparison.Ordinal);
                float Distance = Vector2.Distance(Here, new Vector2(Convert.ToSingle(Building.OriginX), Convert.ToSingle(Building.OriginY)));
                if (!IsHall && Distance < SafeMeters * PracticeMath.UnitsPerMeter)
                {
                    continue;
                }

                if ((IsHall && !FoundHall) || (IsHall == FoundHall && Distance < NearestDistance))
                {
                    FoundHall = IsHall;
                    NearestDistance = Distance;
                    NearestPlace = Building;
                }
            }

            return NearestPlace;
        }
    }
}
