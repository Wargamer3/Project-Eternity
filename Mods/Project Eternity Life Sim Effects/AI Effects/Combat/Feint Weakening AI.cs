using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a Feint is worth to the AI: how much better the Strike that follows does against a target that is off-guard to it, less what a critical failure gives the target.
    public static class FeintWeakeningAI
    {
        private const int StrikesPerTurn = 2;

        public static int GetAIWeakening(Skirmish Fight, PlayerCharacter FeintUser, PlayerCharacter Target, AIDegreeOdds Odds)
        {
            Weapon StrikeWeapon = FeintUser.Combat.CombatEncounter.GetAIStrikeWeapon(FeintUser, Target);
            if (StrikeWeapon == null || StrikeWeapon.WeaponType != Weapon.WeaponTypes.Melee || Fight.TargetOffGuard(FeintUser, Target, false)
                || Target.Combat.HasStrikeOpening(FeintUser, StrikeWeapon))
            {
                return 0;
            }

            int StrikesMade = FeintUser.Combat.StrikesThisTurn;
            int StrikesLeft = StrikeValueAI.GetAIStrikeCount(FeintUser, StrikeWeapon, Target, FeintUser.Combat.ActionsLeft - 1);
            if (StrikesLeft <= 0)
            {
                // Mirror fights between rogues went better without a Feint as the last action, which only a critical success makes useful on the next turn.
                return 0;
            }

            double SuccessGain = StrikeValueAI.GetAIOpeningGain(FeintUser, Target, StrikeWeapon, StrikesMade, 1);
            // A critical success opens the target to every melee attack of this turn and the next one.
            double CriticalGain = StrikeValueAI.GetAIOpeningGain(FeintUser, Target, StrikeWeapon, StrikesMade, StrikesLeft)
                + StrikeValueAI.GetAIOpeningGain(FeintUser, Target, StrikeWeapon, 0, StrikesPerTurn);
            double Worth = SuccessGain * Odds.GetNaturals(StrikeDegree.Success) + CriticalGain * Odds.GetNaturals(StrikeDegree.CriticalSuccess)
                - GetAICriticalFailureCost(FeintUser, Target) * Odds.GetNaturals(StrikeDegree.CriticalFailure);
            return Math.Max(0, Convert.ToInt32(Worth / AIDegreeOdds.NaturalCount));
        }

        // The user is then off-guard to the melee attacks of the target for a turn.
        private static double GetAICriticalFailureCost(PlayerCharacter FeintUser, PlayerCharacter Target)
        {
            Weapon TargetWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Target);
            if (TargetWeapon == null || TargetWeapon.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return 0d;
            }

            return StrikeValueAI.GetAIOpeningGain(Target, FeintUser, TargetWeapon, 0, StrikesPerTurn);
        }
    }
}
