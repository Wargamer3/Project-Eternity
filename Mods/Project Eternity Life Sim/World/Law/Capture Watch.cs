namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone the guards knocked down is theirs: once the fight is over, they wake up in a cell.
    public sealed class CaptureWatch
    {
        private const double SecondsBetween = 1d;

        private double SecondsLeft;

        public void Advance(NavMapGameManager Manager, double Seconds)
        {
            SecondsLeft -= Seconds;
            if (SecondsLeft > 0d || !Manager.HasCrimes)
            {
                return;
            }

            SecondsLeft = SecondsBetween;
            foreach (PlayerCharacter Suspect in GuardRules.GetPlayerCharacters())
            {
                if (Suspect.CurrentHP <= 0 && !Suspect.Combat.Dead && !FightsOn(Suspect))
                {
                    PlayerCharacter Captor = GetCaptor(Suspect);
                    if (Captor != null)
                    {
                        Arrest.Jail(Suspect, Captor);
                        return;
                    }
                }
            }
        }

        // Someone of the household still stands in the same fight.
        private static bool FightsOn(PlayerCharacter Suspect)
        {
            if (Suspect.Combat.CombatEncounter == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Suspect.Combat.CombatEncounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && AttitudeRules.IsOfHousehold(Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        // A guard on duty who fought them, and still stands. Null for none.
        private static PlayerCharacter GetCaptor(PlayerCharacter Suspect)
        {
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                CharacterRelationship Bond;
                if (GuardRules.IsGuardOnDuty(Resident) && Resident.DicRelationshipByCharacter.TryGetValue(Suspect, out Bond) && Bond.IsEnemy(Resident.SimHour))
                {
                    return Resident;
                }
            }

            return null;
        }
    }
}
