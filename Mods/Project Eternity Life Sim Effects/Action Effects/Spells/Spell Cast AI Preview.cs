using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The estimate the AI makes of a spell, shared by the effects that cast one, such as Cast Spell and Cast Item Spell.
    public static class SpellCastAIPreview
    {
        /// <summary>
        /// Tells the AI, for a spell cast with the actions given, the average damage the spell deals to hostile creatures, or the Hit Points it restores to its target, up to the Hit Points the target is missing.
        /// A spell that would also damage a creature that is not hostile is worth nothing.
        /// A spell that only gives conditions counts its hostile target, as any maneuver does. A spell that only gives what lasts, such as a bonus, is worth nothing.
        /// </summary>
        public static bool PreviewSpellCastAI(LifeSimCharacterParams Params, CastableSpell SpellToCast, CastSpellManeuver Maneuver, int ActionCost)
        {
            PlayerCharacter SpellUser = Params.Owner;
            PlayerCharacter AimTarget = Params.ActivationContext.Target;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (!Maneuver.CanUse(SpellUser) || (Maneuver.NeedsTarget && !Encounter.IsManeuverTarget(SpellUser, AimTarget, Maneuver)))
            {
                return true;
            }

            // The targets first: checking each one prepares the cast again.
            List<PlayerCharacter> ListAITarget = Maneuver.GetAITargets(Encounter.Fight, SpellUser, AimTarget);
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, AimTarget);
            int AverageHealing = CastableSpell.GetAverageHealing(SpellCastContext);
            int AverageDamage = CastableSpell.GetAverageDamage(SpellCastContext);
            bool GivesConditions = SpellCastContext.ListCondition.Count > 0;
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            if (PreviewSpell.ListZone.Count > 0)
            {
                // A zone hurts the creatures in it as their turns start. The estimate counts one of those turns.
                AverageDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneTurnStartRequirementName));
            }

            if (AverageHealing > 0)
            {
                Params.AIActionPreview.ExpectedHealing = Math.Min(AimTarget.MaxHP - AimTarget.CurrentHP, AverageHealing);
                return true;
            }

            if (AverageDamage <= 0)
            {
                // A spell that only gives what lasts, such as a bonus, helps the creatures it affects: it is worth nothing aimed at a hostile creature,
                // and no AI behavior casts it on allies yet.
                if (!GivesConditions && PreviewSpell.HasLastingEffects())
                {
                    return true;
                }

                return EncounterManeuverAI.PreviewAIManeuver(Params, Maneuver);
            }

            List<PlayerCharacter> ListAffected = SpellToCast.GetAffectedCreatures(Encounter.Fight, ListAITarget, SpellCastContext);
            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                if (!Encounter.Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                {
                    return true;
                }
            }

            Params.AIActionPreview.ExpectedHostileTargetCount = ListAffected.Count;
            Params.AIActionPreview.ExpectedDamage = ListAffected.Count * AverageDamage;
            return true;
        }
    }
}
