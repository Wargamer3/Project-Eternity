using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next check of the user of the action uses the d20 the spell that grants the action keeps for it.
    public sealed class SpellKeptRollFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            SpellKeptRoll KeptRoll = SpellCastContext.LastingSpell.SourceCastableSpell.GrantingSpell.KeptRoll;
            KeptRoll.IsArmed = true;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellCastContext.LastingSpell.SpellUser).AddText(" will use its ").AddNumber(KeptRoll.Natural)
                .AddText(" for its next check."));
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
