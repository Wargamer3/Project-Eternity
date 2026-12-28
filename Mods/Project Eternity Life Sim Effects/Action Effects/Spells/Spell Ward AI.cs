using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI expects from a spell that hurts whoever attacks the creatures it protects, as spirits around an ally: its answer to one Strike of the likely attacker of one of
    // them. The likely attacker is the enemy the spell also targets, or else the hostile nearest to the protected creature.
    public static class SpellWardAI
    {
        // ListAffected: the creatures the cast would affect. 0 when it protects none, or only creatures such a cast protects already.
        public static int GetAIAnswerDamage(Skirmish Fight, CastableSpell SpellToCast, ActiveSpell PreviewSpell, List<PlayerCharacter> ListAffected)
        {
            bool AnswersAttack = SpellToCast.HasSkillsForMoment(LifeSimRequirement.TargetedByHostileActionRequirementName);
            bool AnswersDamage = SpellToCast.HasSkillsForMoment(LifeSimRequirement.TookDamageRequirementName);
            if (!AnswersAttack && !AnswersDamage)
            {
                return 0;
            }

            PlayerCharacter ProtectedCreature = GetAIProtectedCreature(Fight, SpellToCast, ListAffected);
            if (ProtectedCreature == null)
            {
                return 0;
            }

            PlayerCharacter LikelyAttacker = GetAILikelyAttacker(Fight, ProtectedCreature, ListAffected);
            if (LikelyAttacker == null)
            {
                return 0;
            }

            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(LikelyAttacker);
            if (StrikeWeapon == null)
            {
                return 0;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PreviewSpell.ListAffected.AddRange(ListAffected);
            CreatureAction LikelyStrike = CreatureAction.CreateStrike(Fight, LikelyAttacker, ProtectedCreature, StrikeWeapon, CreatureAction.Scopes.Whole);
            LikelyStrike.BeginsHostility = true;
            Params.SpellCasts.BeginNestedCast();
            Params.BattleContext.TriggeringAction = LikelyStrike;
            Params.BattleContext.ThreatenedCreature = ProtectedCreature;
            Params.DamageContext.Kind = LifeSimDamageContext.DamageKinds.Strike;
            Params.DamageContext.DicDamageTakenByType = new Dictionary<string, int>();
            Params.DamageContext.DicDamageTakenByType.Add(StrikeWeapon.DamageType, WeaponStrikeEstimate.GetAverageHitDamage(LikelyAttacker, StrikeWeapon, 0));
            int Damage = 0;
            if (AnswersAttack)
            {
                Damage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, LikelyAttacker, LifeSimRequirement.TargetedByHostileActionRequirementName));
            }

            if (AnswersDamage)
            {
                Damage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, LikelyAttacker, LifeSimRequirement.TookDamageRequirementName));
            }

            Params.SpellCasts.EndNestedCast();
            PreviewSpell.ListAffected.Clear();
            return Damage;
        }

        private static PlayerCharacter GetAIProtectedCreature(Skirmish Fight, CastableSpell SpellToCast, List<PlayerCharacter> ListAffected)
        {
            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                if (!Fight.Relations.IsHostile(SpellToCast.SpellUser, AffectedCreature) && !AffectedCreature.ActiveSpells.IsAffectedBy(SpellToCast.CastSpell.RelativePath))
                {
                    return AffectedCreature;
                }
            }

            return null;
        }

        private static PlayerCharacter GetAILikelyAttacker(Skirmish Fight, PlayerCharacter ProtectedCreature, List<PlayerCharacter> ListAffected)
        {
            PlayerCharacter NearestHostile = null;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || !Fight.Relations.IsHostile(ProtectedCreature, Combatant))
                {
                    continue;
                }

                if (ListAffected.Contains(Combatant))
                {
                    return Combatant;
                }

                if (NearestHostile == null || CombatFrame.Distance(ProtectedCreature, Combatant) < CombatFrame.Distance(ProtectedCreature, NearestHostile))
                {
                    NearestHostile = Combatant;
                }
            }

            return NearestHostile;
        }
    }
}
