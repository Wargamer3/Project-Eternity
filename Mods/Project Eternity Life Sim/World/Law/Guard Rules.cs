using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who guards a town, and whom they look for.
    public static class GuardRules
    {
        // What a household everyone wants gone owes at least.
        public const int HuntedFine = 100;
        // Someone who runs from the guards gets away once they are this far.
        private const float LostMeters = 40f;

        public static bool IsGuardOnDuty(PlayerCharacter Resident)
        {
            TownPerson Person = WorkSchedule.GetPerson(Resident);
            return Person != null && Person.Job == TownPerson.Jobs.Guard && Person.IsOnShift(WorkSchedule.GetHour(Resident)) && Resident.CurrentHP > 0;
        }

        public static TownRecord GetTown(PlayerCharacter Guard)
        {
            return TownLife.Book.Towns[WorkSchedule.GetPerson(Guard).Town];
        }

        // What the guard wants from the suspect, who may pass for a stranger.
        public static int GetFine(PlayerCharacter Guard, PlayerCharacter Suspect)
        {
            return GetFine(GetTown(Guard), Suspect.Disguise.Hides(Guard));
        }

        // What the household owes the town: its fine, or more when the town wants it gone. A stranger owes what was done with that face.
        public static int GetFine(TownRecord Town, bool IsStranger)
        {
            if (IsStranger)
            {
                return Town.Law.StrangerFine;
            }

            if (Town.Reputation.GetTier() == ReputationTier.Tiers.Hunted && Town.Law.PardonHours == 0d)
            {
                return Math.Max(HuntedFine, Town.Law.Fine);
            }

            return Town.Law.Fine;
        }

        // The player's character the guard goes after: the nearest one of a household that owes something, in sight or pointed out. Null for none.
        public static PlayerCharacter GetWantedPerson(PlayerCharacter Guard)
        {
            TownRecord Town = GetTown(Guard);
            if (!TownLife.Game.HasCrimes || (GetFine(Town, false) == 0 && Town.Law.StrangerFine == 0))
            {
                return null;
            }

            PlayerCharacter NearestPerson = null;
            float NearestDistance = LostMeters * PracticeMath.UnitsPerMeter;
            foreach (PlayerCharacter Suspect in GetPlayerCharacters())
            {
                float Distance = GetDistance(Guard, Suspect);
                if (Suspect.CurrentHP > 0 && Distance < NearestDistance && GetFine(Guard, Suspect) > 0 && (Town.Law.AlertHours > 0d || WitnessSight.CanWitness(Guard, Suspect)))
                {
                    NearestDistance = Distance;
                    NearestPerson = Suspect;
                }
            }

            return NearestPerson;
        }

        public static List<PlayerCharacter> GetPlayerCharacters()
        {
            List<PlayerCharacter> ListCharacter = new List<PlayerCharacter>();
            foreach (PlayerOverseer LocalPlayer in TownLife.Game.ListLocalPlayer)
            {
                foreach (PlayerCharacter LedCharacter in LocalPlayer.ListControlledCharacter)
                {
                    if (LedCharacter.SharedMapContex.CurrentMapInfo != null)
                    {
                        ListCharacter.Add(LedCharacter);
                    }
                }
            }

            return ListCharacter;
        }

        public static float GetDistance(PlayerCharacter Guard, PlayerCharacter Suspect)
        {
            return Vector3.Distance(Guard.Position, ChunkOrigin.Rebase(Suspect.Position, Suspect.SharedMapContex.CurrentMapInfo, Guard.SharedMapContex.CurrentMapInfo));
        }

        // The guards of the town on duty near the suspect.
        public static List<PlayerCharacter> GetGuards(TownRecord Town, PlayerCharacter Suspect)
        {
            List<PlayerCharacter> ListGuard = new List<PlayerCharacter>();
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                if (IsGuardOnDuty(Resident) && GetTown(Resident) == Town && GetDistance(Resident, Suspect) <= LostMeters * PracticeMath.UnitsPerMeter)
                {
                    ListGuard.Add(Resident);
                }
            }

            return ListGuard;
        }
    }
}
