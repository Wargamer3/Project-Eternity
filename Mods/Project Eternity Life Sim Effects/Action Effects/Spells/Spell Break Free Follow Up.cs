using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell slips out of the grip of each creature whose result fits.
    public sealed class SpellBreakFreeFollowUp : SpellFollowUp
    {
        private readonly string When;

        public SpellBreakFreeFollowUp(string When)
        {
            this.When = When;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    LastingSpell.SpellUser.Combat.ReleaseGrapple(ReachedCreature);
                    LastingSpell.SpellUser.Combat.ReleaseFrom(ReachedCreature);
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(LastingSpell.SpellUser).AddText(" breaks free from ").AddCombatant(ReachedCreature).AddText("."));
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
