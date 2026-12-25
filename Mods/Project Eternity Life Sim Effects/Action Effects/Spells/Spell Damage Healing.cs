using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell chooses the creature that regains Hit Points from the damage of the spell.
    public sealed class SpellDamageHealing : ChosenCreatureSequence
    {
        private readonly Skirmish Fight;
        private readonly int HealAmount;

        public SpellDamageHealing(Skirmish Fight, SpellTargetChoice Choice, int HealAmount)
            : base(Fight, Choice)
        {
            this.Fight = Fight;
            this.HealAmount = HealAmount;
        }

        protected override EncounterSequence CreateSequenceFor(PlayerCharacter ChosenCreature)
        {
            Fight.Spells.HealCreature(ChosenCreature, HealAmount, false);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(ChosenCreature).AddText(" regains ").AddNumber(HealAmount).AddText(" Hit Points."));
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
