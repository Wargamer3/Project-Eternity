using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI expects from a spell that hurts its target when it acts, as lungs that freeze whoever casts with them: one action of the target, the one that hurts it the
    // most among a Strike and a spell when it has any, after a failed save.
    public static class SpellTriggerAI
    {
        public static int GetAITriggeredDamage(Skirmish Fight, CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget)
        {
            if (!SpellToCast.HasSkillsForMoment(LifeSimRequirement.UsesAnActionRequirementName))
            {
                return 0;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            PreviewSpell.RememberSaveDegree(AimTarget, StrikeDegree.Failure);
            int MostDamage = 0;
            foreach (CreatureAction LikelyAction in GetAILikelyActions(Fight, SpellToCast.SpellUser, AimTarget))
            {
                LikelyAction.BeginsHostility = LikelyAction.ListFoe.Count > 0;
                Params.SpellCasts.BeginNestedCast();
                Params.BattleContext.TriggeringAction = LikelyAction;
                LifeSimSpellCastContext MomentContext = SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.UsesAnActionRequirementName);
                MostDamage = Math.Max(MostDamage, CastableSpell.GetAverageDamage(MomentContext));
                Params.SpellCasts.EndNestedCast();
            }

            return MostDamage;
        }

        private static List<CreatureAction> GetAILikelyActions(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter AimTarget)
        {
            List<CreatureAction> ListLikelyAction = new List<CreatureAction>();
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(AimTarget);
            if (StrikeWeapon != null)
            {
                ListLikelyAction.Add(CreatureAction.CreateStrike(Fight, AimTarget, SpellUser, StrikeWeapon, CreatureAction.Scopes.Whole));
            }

            foreach (Spell OwnedSpell in AimTarget.GetKnownAndPreparedSpells())
            {
                if (!OwnedSpell.IsAction() && OwnedSpell.CastingTime != Spell.CastingTimes.Reaction)
                {
                    ListLikelyAction.Add(new CastableSpell(AimTarget, OwnedSpell).CreateCastActionWithoutFoe());
                }
            }

            return ListLikelyAction;
        }
    }
}
