using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the Strikes of a creature with a weapon are worth to it this turn, to compare its weapons and to weigh a Strike against another action.
    public static class StrikeValueAI
    {
        // The average damage of the Strikes the striker can make against the target with that many actions, once it is within reach, or 0 when it can't get there first.
        public static int GetAITurnDamage(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon, int Actions)
        {
            if (StrikeWeapon == null)
            {
                return 0;
            }

            int Strikes = CountAITurnStrikes(Striker, Target, StrikeWeapon, Actions);
            if (Strikes <= 0)
            {
                return 0;
            }

            return Strikes * GetAIHitDamage(Striker, Target, StrikeWeapon, StrikeChoiceAI.GetAIStrikeType(Striker, StrikeWeapon, Target));
        }

        // How many Strikes the striker makes with that many actions once it has walked within reach of the target.
        public static int CountAITurnStrikes(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon, int Actions)
        {
            if (!Striker.Combat.AllowsStrike(StrikeWeapon))
            {
                return 0;
            }

            int StrikeActions = Math.Max(0, Actions - CountAIStrides(Striker, Target, StrikeWeapon, Actions));
            bool CanBeReloaded = WeaponLoading.HasHandToReload(Striker.Combat.CombatEncounter.Fight, Striker, StrikeWeapon);
            return Math.Min(GetAIStrikeCount(Striker, StrikeWeapon, Target, StrikeActions), StrikeWeapon.Load.CountShots(StrikeActions, CanBeReloaded));
        }

        // The average damage of one Strike of that type that hits, past the defenses of the target, less what the spells on the striker whose trigger it knows would deal it.
        public static int GetAIHitDamage(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon, string DamageType)
        {
            int HitDamage = WeaponStrikeEstimate.GetAverageHitDamage(Striker, StrikeWeapon, 0);
            HitDamage = LifeSimCombatOperations.GetDamageAfterResistance(Target, DamageType, HitDamage, WeaponStrikeEstimate.CreateHitRoll(Striker, StrikeWeapon));
            Skirmish Fight = Striker.Combat.CombatEncounter.Fight;
            return Math.Max(0, FlatCheckAI.ScaleAIEstimate(Fight, Striker, Target, HitDamage) - GetAIAnswerDamage(Fight, Striker, Target, StrikeWeapon));
        }

        // True when such a spell would hurt the striker for a Strike as much as the Strike hurts the target.
        public static bool AvoidsStrikeAI(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon)
        {
            return GetAIAnswerDamage(Striker.Combat.CombatEncounter.Fight, Striker, Target, StrikeWeapon) > 0
                && GetAIHitDamage(Striker, Target, StrikeWeapon, StrikeChoiceAI.GetAIStrikeType(Striker, StrikeWeapon, Target)) <= 0;
        }

        private static int GetAIAnswerDamage(Skirmish Fight, PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon)
        {
            return KnownSpellTriggers.GetAnswerDamage(Fight, CreatureAction.CreateStrike(Fight, Striker, Target, StrikeWeapon, CreatureAction.Scopes.Whole));
        }

        // How many of the actions given the striker spends on Strikes: up to the second Strike of the turn, or all of them when a third Strike is worth it.
        public static int GetAIStrikeCount(PlayerCharacter Striker, Weapon StrikeWeapon, PlayerCharacter Target, int Actions)
        {
            if (IsThirdStrikeWorthAI(Striker, StrikeWeapon, Target))
            {
                return Actions;
            }

            return Math.Max(0, Math.Min(Actions, 2 - Striker.Combat.StrikesThisTurn));
        }

        // A Strike after the second of the turn is worth it with a weapon that lowers the multiple attack penalty, such as an agile one, or against a target nearly down.
        public static bool IsThirdStrikeWorthAI(PlayerCharacter Striker, Weapon StrikeWeapon, PlayerCharacter Target)
        {
            return IsNearlyDown(Target) || (Target != null && GetAIStrikePenalty(Striker, StrikeWeapon, Target, 2) < PracticeMath.MapPenalty(2));
        }

        // The Strides that bring the striker where it Strikes from: within its reach, or within the first range increment of a ranged weapon. All the actions when it can't
        // walk there.
        private static int CountAIStrides(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeWeapon, int Actions)
        {
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            float ReachUnits = Encounter.GetStrikeReachUnits(Striker, Target, StrikeWeapon);
            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                ReachUnits = Encounter.Fight.GetRangeIncrement(Striker, StrikeWeapon);
            }

            float DistanceLeft = CombatFrame.Distance(Striker, Target) - ReachUnits;
            if (DistanceLeft <= 0f && Encounter.IsStrikeTarget(Striker, Target, StrikeWeapon))
            {
                return 0;
            }

            if (!Encounter.CanUseStride(Striker) || Striker.Combat.Tactics.Posture == CombatTactics.Postures.Defensive)
            {
                return Actions;
            }

            float StrideUnits = PracticeMath.ToUnits(PracticeMath.LandSpeedFeet(Striker));
            return Math.Max(1, (int)Math.Ceiling(DistanceLeft / StrideUnits));
        }

        // The multiple attack penalty of the striker's next Strike with the weapon at the target, after the weapon's traits, such as agile, and its own features lower it.
        private static int GetAIStrikePenalty(PlayerCharacter Striker, Weapon StrikeWeapon, PlayerCharacter Target, int StrikesMade)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Striker, StrikeWeapon, StrikesMade, StrikesMade, false, CombatFrame.Distance(Striker, Target));
            Roll.Attacker = Striker;
            LifeSimCombatOperations.PlayStrikeMoment(Striker.Combat.CombatEncounter.Fight, Target, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            return Roll.UntypedPenalty;
        }

        // A quarter of its Hit Points or less.
        private static bool IsNearlyDown(PlayerCharacter Target)
        {
            return Target != null && Target.CurrentHP * 4 <= Target.MaxHP;
        }
    }
}
