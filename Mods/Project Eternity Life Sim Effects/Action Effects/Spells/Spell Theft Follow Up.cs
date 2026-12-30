using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user attempts to take its share of a spell that helps the target: once it counteracts it, the spell lasts on both, half as long as it would have.
    public sealed class SpellTheftFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                ActiveSpell HelpfulSpell = GetStrongestEffect(Fight, SpellUser, ReachedCreature);
                if (HelpfulSpell == null)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddText("There is no magic on ").AddCombatant(ReachedCreature).AddText(" to take a share of."));
                    continue;
                }

                StrikeDegree Degree = FightRoll.RollCounteractCheck(SpellUser, SpellCastContext.AttackBonus, HelpfulSpell.DifficultyClass);
                bool IsStolen = CounteractRules.Counteracts(Degree, SpellCastContext.CastRank, HelpfulSpell.CastRank);
                CombatLogLine TheftLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" reaches for ").AddAction(HelpfulSpell.CastSpell.Name).AddText(" on ").AddCombatant(ReachedCreature)
                    .AddText(": ").AddDegree(Degree).AddText(".");
                Fight.ReportOutcome(TheftLine);
                if (IsStolen)
                {
                    HelpfulSpell.HalveDuration();
                    HelpfulSpell.SpellUser.ActiveSpells.AddAffectedCreature(HelpfulSpell, SpellUser);
                    HelpfulSpell.SourceCastableSpell.ShareConditions(HelpfulSpell, SpellUser);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" gains ").AddAction(HelpfulSpell.CastSpell.Name).AddText(" too."));
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // A spell the target or a friend of it cast, that lasts on the target and not on the spell user yet. Null when there is none.
        private static ActiveSpell GetStrongestEffect(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            ActiveSpell StrongestSpell = null;
            foreach (ActiveSpell AffectingSpell in Target.ActiveSpells.GetAffectingSpells())
            {
                bool IsHelpful = !AffectingSpell.CastSpell.IsAction() && !Fight.Relations.IsHostile(AffectingSpell.SpellUser, Target) && !AffectingSpell.ListAffected.Contains(SpellUser);
                if (IsHelpful && (StrongestSpell == null || AffectingSpell.CastRank > StrongestSpell.CastRank))
                {
                    StrongestSpell = AffectingSpell;
                }
            }

            return StrongestSpell;
        }
    }
}
