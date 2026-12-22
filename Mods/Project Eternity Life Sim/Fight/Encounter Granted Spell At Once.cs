using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell a reaction grants, cast at once as part of the reaction once the damage that triggered it is dealt, as a bottled storm released at once: its user
    /// chooses another creature the spell can target, the nearest first, and the spell is cast at it without actions. It does nothing when no creature can be chosen.
    /// </summary>
    public sealed class EncounterGrantedSpellAtOnce : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CastableSpell GrantedSpell;
        private SpellTargetChoice TargetChoice;

        public EncounterGrantedSpellAtOnce(Skirmish Fight, CastableSpell GrantedSpell)
        {
            this.Fight = Fight;
            this.GrantedSpell = GrantedSpell;
        }

        public override void PlayStages()
        {
            if (TargetChoice == null)
            {
                List<PlayerCharacter> ListTarget = GrantedSpell.GetReactionTargets(Fight, new ReactionTrigger(GrantedSpell.SpellUser));
                ListTarget.Remove(GrantedSpell.SpellUser);
                if (ListTarget.Count == 0 || !GrantedSpell.CanCast())
                {
                    IsComplete = true;
                    return;
                }

                TargetChoice = Fight.AskSpellTarget(GrantedSpell.SpellUser, "Release " + GrantedSpell.CastSpell.Name + " at once?", GrantedSpell, ListTarget,
                    GrantedSpell.CastSpell.Defense != Spell.Defenses.None);
            }

            if (!TargetChoice.Answered)
            {
                return;
            }

            if (TargetChoice.ChosenTarget != null && GrantedSpell.CanCast())
            {
                GrantedSpell.Cast(Fight, TargetChoice.ChosenTarget, 0, RandomHelper.Next(20) + 1);
            }

            IsComplete = true;
        }
    }
}
