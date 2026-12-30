using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones that attempt to counteract each spell cast from outside of them whose area or targets come in, as a dispelling globe: once for each spell. Only the part of the spell
    // that would have come in is stopped.
    public static class SpellGlobes
    {
        public static void CheckCast(Skirmish Fight, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListTarget, List<PlayerCharacter> ListReachedCreature)
        {
            TriggeringSpell CastingSpell = SpellCastContext.Outcome.CastingSpell;
            if (SpellToCast.CastSpell.IsAction() || CastingSpell.Counteracted)
            {
                return;
            }

            SpellDamageArea CastArea = SpellToCast.GetCastArea(ListTarget, SpellCastContext);
            foreach (SpellZone GlobeZone in Fight.GetSpellZones())
            {
                ActiveSpell Globe = GlobeZone.SourceSpell;
                if (!Globe.CounteractsOutsideSpells || GlobeZone.Covers(SpellToCast.SpellUser) || !ComesIn(GlobeZone, CastArea, ListReachedCreature))
                {
                    continue;
                }

                if (Stops(Fight, Globe, CastingSpell.SpellName, CastingSpell.CastRank, CastingSpell.DifficultyClass))
                {
                    CastingSpell.ListStoppingGlobe.Add(Globe);
                }
            }
        }

        private static bool ComesIn(SpellZone GlobeZone, SpellDamageArea CastArea, List<PlayerCharacter> ListReachedCreature)
        {
            if (CastArea != null && GlobeZone.Overlaps(CastArea))
            {
                return true;
            }

            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (GlobeZone.Covers(ReachedCreature))
                {
                    return true;
                }
            }

            return false;
        }

        // The spell attempts to counteract something of a rank and a DC, with the check modifier of its user.
        public static bool Stops(Skirmish Fight, ActiveSpell CounteractingSpell, string StoppedName, int StoppedRank, int StoppedDifficulty)
        {
            PlayerCharacter SpellUser = CounteractingSpell.SpellUser;
            StrikeDegree Degree = FightRoll.RollCounteractCheck(SpellUser, SpellUser.Combat.GetBestSpellAttackModifier(), StoppedDifficulty);
            bool IsStopped = CounteractRules.Counteracts(Degree, CounteractingSpell.CastRank + CounteractingSpell.CounteractRankOffset, StoppedRank);
            string ResultText = " fails to stop ";
            if (IsStopped)
            {
                ResultText = " stops ";
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction(CounteractingSpell.CastSpell.Name).AddText(ResultText).AddAction(StoppedName).AddText(": ").AddDegree(Degree).AddText("."));
            return IsStopped;
        }

        // True when the creature stands in one of the globes that stopped the spell.
        public static bool Shields(List<ActiveSpell> ListStoppingGlobe, PlayerCharacter Creature)
        {
            foreach (ActiveSpell Globe in ListStoppingGlobe)
            {
                foreach (SpellZone GlobeZone in Globe.ListZone)
                {
                    if (GlobeZone.Covers(Creature))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when the creature stands in clean air that keeps out the spells of the kind of this one, as a toxic cloud.
        public static bool KeepsOut(Skirmish Fight, ActiveSpell CloudSpell, PlayerCharacter Creature)
        {
            foreach (SpellZone CleanZone in Fight.GetSpellZones())
            {
                foreach (string TraitPath in CleanZone.SourceSpell.ListKeptOutTraitPath)
                {
                    if (CleanZone.SourceSpell != CloudSpell && CloudSpell.CastSpell.HasTrait(TraitPath) && CleanZone.Covers(Creature))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
