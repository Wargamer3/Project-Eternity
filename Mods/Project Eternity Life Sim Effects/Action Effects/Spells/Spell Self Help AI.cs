using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell or an action its user casts on itself is worth to the AI besides damage and healing: the damage it keeps away and, for an action, which uses up nothing,
    // what its user strikes better with.
    public static class SpellSelfHelpAI
    {
        private const int StrikesPerTurn = 2;
        // Each point of an attack bonus turns a miss into a hit or a hit into a critical hit once in 10 rolls, about.
        private const int StrikesPerBonusPoint = 10;
        private const int FlatCheckFaces = 20;

        public static void PreviewSelfHelpAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter SpellUser = Params.Owner;
            // A shape that can do nothing against its foes, as a vapor, keeps the harm away but loses the fight. One that fades in the light is no help where it is bright.
            if (!StopsFightingAI(SpellCastContext) && !SuffersFromLightAI(Encounter.Fight, SpellUser, SpellCastContext.LastingSpell))
            {
                Params.AIActionPreview.ExpectedDamageAvoided = GetAIDamageAvoided(Encounter, SpellUser, SpellCastContext.LastingSpell);
            }

            if (SpellToCast.CastSpell.IsAction())
            {
                Params.AIActionPreview.ExpectedAddedStrikeDamage = GetAIAddedStrikeDamage(Encounter.Fight, SpellUser, SpellCastContext);
            }
        }

        // True when its user can't Strike while the spell lasts, and gets no action of the spell to use instead.
        private static bool StopsFightingAI(LifeSimSpellCastContext SpellCastContext)
        {
            return SpellCastAIPreview.GivesFlagAI(SpellCastContext, ConditionRules.CannotStrikeFlag) && SpellCastContext.LastingSpell.ListGrantedAction.Count == 0;
        }

        private static bool SuffersFromLightAI(Skirmish Fight, PlayerCharacter SpellUser, ActiveSpell PreviewSpell)
        {
            foreach (LightCondition GivenCondition in PreviewSpell.ListLightCondition)
            {
                if (GivenCondition.IsLitEnough(Fight, SpellUser))
                {
                    return true;
                }
            }

            return false;
        }

        // The damage the Strikes of the hostile deal the creature this round, when two of them hit, or 0 when it can't get within reach.
        public static int GetAIIncomingDamage(OverworldEncounter Encounter, PlayerCharacter Hostile, PlayerCharacter Creature)
        {
            Skirmish Fight = Encounter.Fight;
            Weapon HostileWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Hostile);
            if (Hostile.CurrentHP <= 0 || HostileWeapon == null || !Fight.Relations.IsHostile(Hostile, Creature) || !EncounterAwareness.CanTarget(Fight, Hostile, Creature))
            {
                return 0;
            }

            if (CombatFrame.Distance(Hostile, Creature) > Encounter.GetStrikeReachUnits(Hostile, Creature, HostileWeapon) + PracticeMath.StrideUnits(Hostile))
            {
                return 0;
            }

            return StrikesPerTurn * WeaponStrikeEstimate.GetAverageHitDamage(Hostile, HostileWeapon, 0);
        }

        // The temporary Hit Points the spell adds take the damage of this round first, and an attack that needs a flat check misses as often as the check fails.
        private static int GetAIDamageAvoided(OverworldEncounter Encounter, PlayerCharacter SpellUser, ActiveSpell PreviewSpell)
        {
            int AddedHitPoints = PreviewSpell.TemporaryHitPoints;
            if (!PreviewSpell.AddsTemporaryHitPoints)
            {
                AddedHitPoints = Math.Max(0, PreviewSpell.TemporaryHitPoints - SpellUser.Combat.TempHP);
            }

            int IncomingDamage = 0;
            int MissedDamage = 0;
            foreach (PlayerCharacter Hostile in Encounter.Fight.Bodies)
            {
                int HostileDamage = GetAIIncomingDamage(Encounter, Hostile, SpellUser);
                if (HostileDamage <= 0)
                {
                    continue;
                }

                int Difficulty = PreviewSpell.MeleeAttackFlatCheck;
                if (OverworldEncounter.GetEncounterStrikeWeapon(Hostile).WeaponType == Weapon.WeaponTypes.Range)
                {
                    Difficulty = PreviewSpell.RangedAttackFlatCheck;
                }

                IncomingDamage += HostileDamage;
                MissedDamage += HostileDamage * Math.Max(0, Difficulty - 1) / FlatCheckFaces;
                MissedDamage += GetAIResistedDamage(PreviewSpell, OverworldEncounter.GetEncounterStrikeWeapon(Hostile).DamageType, HostileDamage);
            }

            return Math.Min(IncomingDamage, MissedDamage + AddedHitPoints);
        }

        // The part of the damage of the Strikes that the immunities or the best resistance of the spell keep away.
        private static int GetAIResistedDamage(ActiveSpell PreviewSpell, string DamageType, int HostileDamage)
        {
            foreach (string GivenImmunity in PreviewSpell.ListImmunity)
            {
                if (DamageTypeGroups.CoversAny(GivenImmunity, DamageType))
                {
                    return HostileDamage;
                }
            }

            int BestResistance = 0;
            foreach (ActiveSpellResistance GivenResistance in PreviewSpell.ListResistance)
            {
                foreach (string ResistedType in GivenResistance.ListDamageType)
                {
                    if (DamageTypeGroups.CoversAny(ResistedType, DamageType))
                    {
                        BestResistance = Math.Max(BestResistance, GivenResistance.Amount);
                    }
                }
            }

            return Math.Min(HostileDamage, BestResistance * StrikesPerTurn);
        }

        // What the action adds to the Strikes of its user this turn and the next while it lasts: the attacks of the form it takes, a bonus to hit, or a condition that hinders
        // them made better. A longer reach is worth a little, for an action its user has no better use for.
        private static int GetAIAddedStrikeDamage(Skirmish Fight, PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            PlayerCharacter NearestFoe = Fight.NearestHostile(SpellUser);
            Weapon StrikeWeapon = SpellStrikeEstimate.GetAIStrongestAttack(Fight, SpellUser, OverworldEncounter.GetEncounterStrikeWeapon(SpellUser), NearestFoe);
            if (NearestFoe == null || StrikeWeapon == null)
            {
                return 0;
            }

            int Turns = Math.Max(1, Math.Min(2, PreviewSpell.RoundsLeft));
            int FormDamage = Math.Max(0, SpellStrikeEstimate.GetAIFormAttackDamage(Fight, PreviewSpell, SpellUser, StrikeWeapon, NearestFoe));
            if (PreviewSpell.Form != null && PreviewSpell.Form.MergesCompanion)
            {
                FormDamage = 0;
            }

            int AttackBonus = GetAIAttackBonus(PreviewSpell) + CountAIEasedConditions(SpellUser, SpellCastContext.Outcome);
            int HitDamage = WeaponStrikeEstimate.GetAverageHitDamage(SpellUser, StrikeWeapon, 0);
            int AddedDamage = Turns * (FormDamage + StrikesPerTurn * AttackBonus * HitDamage / StrikesPerBonusPoint);
            bool ReachesFarther = PreviewSpell.ListReach.Count > 0 || PreviewSpell.MinimumReachFeet > 0;
            if (AttackBonus > 0 || ReachesFarther)
            {
                AddedDamage = Math.Max(1, AddedDamage);
            }

            return AddedDamage;
        }

        private static int GetAIAttackBonus(ActiveSpell PreviewSpell)
        {
            int AttackBonus = 0;
            foreach (ActiveSpellModifier GivenModifier in PreviewSpell.ListModifier)
            {
                if (BattleCondition.Listed(GivenModifier.Rolls, "Attack"))
                {
                    AttackBonus += GivenModifier.Value;
                }
            }

            return AttackBonus;
        }

        // By how much the action lowers the conditions its user has, with a save to recover from one taken as a success.
        private static int CountAIEasedConditions(PlayerCharacter SpellUser, SpellOutcomeRules Outcome)
        {
            int EasedCount = 0;
            foreach (SpellConditionIncrease ConditionChange in Outcome.ListConditionIncrease)
            {
                ActiveCondition HeldCondition = SpellUser.Combat.FindCondition(ConditionChange.ConditionName);
                if (ConditionChange.Increase < 0 && HeldCondition != null)
                {
                    EasedCount += Math.Min(HeldCondition.Value, -ConditionChange.Increase);
                }
            }

            foreach (SpellConditionRecovery GivenRecovery in Outcome.TimedOutcome.ListConditionRecovery)
            {
                if (GivenRecovery.CanHelp(SpellUser))
                {
                    EasedCount += GivenRecovery.SuccessAmount;
                }
            }

            return EasedCount;
        }
    }
}
