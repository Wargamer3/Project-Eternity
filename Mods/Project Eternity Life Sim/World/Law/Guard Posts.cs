using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every village has guards: one of its residents by day, and another by night once enough people live there. Their post is the village hall, or else a building
    // where nobody lives, such as the smithy.
    public static class GuardPosts
    {
        private const string HallName = "Hall";
        private const float DayStart = 8f;
        private const float DayEnd = 20f;
        private const int ResidentsForDayGuard = 3;
        private const int ResidentsForNightGuard = 6;

        // Returns whether someone was appointed.
        public static bool Seed(TownBook Book, LotWorld Lots)
        {
            bool HasAppointed = false;
            for (int T = 0; T < Book.Towns.Count; T++)
            {
                List<TownPerson> ListResident = Book.Group(T);
                BuildingZone Post = GetPost(Lots, T, ListResident);
                if (Post == null || ListResident.Count < ResidentsForDayGuard || HasGuard(ListResident))
                {
                    continue;
                }

                HasAppointed |= Appoint(ListResident, Post, DayStart, DayEnd);
                if (ListResident.Count >= ResidentsForNightGuard)
                {
                    HasAppointed |= Appoint(ListResident, Post, DayEnd, DayStart);
                }
            }

            return HasAppointed;
        }

        private static BuildingZone GetPost(LotWorld Lots, int Town, List<TownPerson> ListResident)
        {
            BuildingZone Workplace = null;
            foreach (BuildingZone Building in Lots.Lots)
            {
                if (Building.Town != Town || Building.Door == Vector3.Zero || IsHome(Building, ListResident))
                {
                    continue;
                }

                if (Building.Name != null && Building.Name.Contains(HallName, StringComparison.Ordinal))
                {
                    return Building;
                }

                if (Workplace == null)
                {
                    Workplace = Building;
                }
            }

            return Workplace;
        }

        private static bool IsHome(BuildingZone Building, List<TownPerson> ListResident)
        {
            foreach (TownPerson Resident in ListResident)
            {
                if (Resident.HomeLotId == Building.Id)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasGuard(List<TownPerson> ListResident)
        {
            foreach (TownPerson Resident in ListResident)
            {
                if (Resident.Job == TownPerson.Jobs.Guard)
                {
                    return true;
                }
            }

            return false;
        }

        // The first resident with a home and no work.
        private static bool Appoint(List<TownPerson> ListResident, BuildingZone Post, float ShiftStart, float ShiftEnd)
        {
            foreach (TownPerson Resident in ListResident)
            {
                if (Resident.Job == TownPerson.Jobs.None && Resident.HomeLotId != 0)
                {
                    Resident.Job = TownPerson.Jobs.Guard;
                    Resident.WorkLotId = Post.Id;
                    Resident.ShiftStart = ShiftStart;
                    Resident.ShiftEnd = ShiftEnd;
                    return true;
                }
            }

            return false;
        }
    }
}
