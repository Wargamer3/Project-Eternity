using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Dismiss whose cost is paid: the spell ends for every creature it affects, once it acted on them a last time when it does so.
    public sealed class EncounterSpellDismissal : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell DismissedSpell;

        public EncounterSpellDismissal(Skirmish Fight, ActiveSpell DismissedSpell)
        {
            this.Fight = Fight;
            this.DismissedSpell = DismissedSpell;
        }

        public override void PlayStages()
        {
            if (DismissedSpell.ActsOnDismiss)
            {
                foreach (PlayerCharacter AffectedCreature in new List<PlayerCharacter>(DismissedSpell.ListAffected))
                {
                    DismissedSpell.SourceCastableSpell.ApplyMoment(Fight, DismissedSpell, AffectedCreature, LifeSimRequirement.SpellDismissRequirementName, true);
                }
            }

            DismissedSpell.SpellUser.ActiveSpells.EndSpell(DismissedSpell);
            Fight.Report(new CombatLogLine().AddCombatant(DismissedSpell.SpellUser).AddText(" dismissed ").AddAction(DismissedSpell.CastSpell.Name).AddText("."));
            IsComplete = true;
        }
    }
}
