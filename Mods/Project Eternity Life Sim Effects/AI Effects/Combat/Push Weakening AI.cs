using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a push is worth to the AI: a creature that fights in melee has to walk back to its foes when it leaves none of them within its reach. Only as the last action of a
    // turn: before that, the one that pushes it would have to walk after it.
    public static class PushWeakeningAI
    {
        private const int StepFeet = 5;

        // Steps: how many steps of 5 feet a success pushes the target, twice as many for a critical one.
        public static int GetAIWeakening(Skirmish Fight, PlayerCharacter Pusher, PlayerCharacter Target, AIDegreeOdds Odds, int Steps)
        {
            if (Pusher.Combat.ActionsLeft > 1)
            {
                return 0;
            }

            WeakenedCreatureAI PushedTarget = new WeakenedCreatureAI(Fight, Pusher, Target);
            AddPush(PushedTarget, Fight, Target, Steps);
            PushedTarget.AddDegree(Odds.GetNaturals(StrikeDegree.Success));
            AddPush(PushedTarget, Fight, Target, Steps * 2);
            PushedTarget.AddDegree(Odds.GetNaturals(StrikeDegree.CriticalSuccess));
            return Math.Max(0, PushedTarget.GetWorth() - ManeuverWeakeningAI.GetAIFallCost(Fight, Pusher, Target, Odds));
        }

        private static void AddPush(WeakenedCreatureAI PushedTarget, Skirmish Fight, PlayerCharacter Target, int Steps)
        {
            if (LeavesItsFoes(Fight, Target, PracticeMath.ToUnits(StepFeet * Steps)))
            {
                PushedTarget.AddWalkBack();
            }
        }

        private static bool LeavesItsFoes(Skirmish Fight, PlayerCharacter Target, float PushUnits)
        {
            Weapon TargetWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Target);
            if (TargetWeapon == null || TargetWeapon.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Combatant, Target)
                    && CombatFrame.Distance(Target, Combatant) + PushUnits <= OverworldEncounter.GetMeleeReachUnits(Target, Combatant, TargetWeapon))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
