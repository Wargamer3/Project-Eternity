using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The residents who look on while others fight: only the friends of the household, its companions and the guards on duty join it. A creature that attacks a resident fights them anyway.
    public static class Bystanders
    {
        private const float HelpMeters = 15f;

        public static bool StaysOut(PlayerCharacter Resident, List<PlayerCharacter> ListCombatant)
        {
            if (TownLife.Game == null || !TownLife.Game.HasCrimes || WorkSchedule.GetPerson(Resident) == null || AttitudeRules.IsOfHousehold(Resident)
                || Resident.Agreement.IsBoundToAnything() || GuardRules.IsGuardOnDuty(Resident))
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in ListCombatant)
            {
                if (AttitudeRules.IsOfHousehold(Combatant) && AttitudeRules.GetAttitude(Resident, Combatant) >= Attitudes.Friendly)
                {
                    return false;
                }

            }

            return true;
        }

        // Whether someone who isn't attacked comes to the side of one of the household: those who follow it, its friends and the guards on duty do, when they see it.
        public static bool ComesToHelp(PlayerCharacter Resident, PlayerCharacter Combatant)
        {
            if (TownLife.Game == null || !TownLife.Game.HasCrimes || WorkSchedule.GetPerson(Resident) == null || Resident.Movement.BedRest.Active || !AttitudeRules.IsOfHousehold(Combatant)
                || !IsWithin(Resident, Combatant, HelpMeters))
            {
                return false;
            }

            bool Cares = Resident.Agreement.IsOwedTo(Combatant) || Companions.IsHired(Resident) || GuardRules.IsGuardOnDuty(Resident)
                || AttitudeRules.GetAttitude(Resident, Combatant) >= Attitudes.Friendly;
            return Cares && ConditionRules.SeesCreature(Resident, Combatant);
        }

        public static bool ComesToHelpAnyone(PlayerCharacter Resident, List<PlayerCharacter> ListCombatant)
        {
            foreach (PlayerCharacter Combatant in ListCombatant)
            {
                if (Combatant.CurrentHP > 0 && ComesToHelp(Resident, Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsWithin(PlayerCharacter Resident, PlayerCharacter Combatant, float LongestMeters)
        {
            Vector3 Place = ChunkOrigin.Rebase(Combatant.Position, Combatant.SharedMapContex.CurrentMapInfo, Resident.SharedMapContex.CurrentMapInfo);
            return Vector3.Distance(Resident.Position, Place) <= LongestMeters * PracticeMath.UnitsPerMeter;
        }
    }
}
