using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell does to one affliction of some types a creature has, the most serious of them, or to each: it lowers its stage, or has the creature attempt its next save
    // against it at once with a status modifier. Gathered from the effects of a moment of the spell.
    public sealed class SpellAfflictionChange
    {
        public enum Changes : byte { LowersStage, SavesNow }

        public readonly string When;
        // Curse, Disease or Poison, separated by |.
        public readonly string AfflictionTypes;
        public readonly Changes Change;
        // The status bonus to the save, or penalty when negative.
        public readonly int StatusModifier;
        public readonly bool ChangesEach;

        public SpellAfflictionChange(string When, string AfflictionTypes, Changes Change, int StatusModifier, bool ChangesEach)
        {
            this.When = When;
            this.AfflictionTypes = AfflictionTypes;
            this.Change = Change;
            this.StatusModifier = StatusModifier;
            this.ChangesEach = ChangesEach;
        }

        public void ApplyTo(PlayerCharacter Creature, Skirmish Fight)
        {
            List<ActiveAffliction> ListChangedAffliction = Creature.Afflictions.GetAfflictions(AfflictionTypes);
            foreach (ActiveAffliction ChangedAffliction in ListChangedAffliction)
            {
                if (Change == Changes.SavesNow)
                {
                    Creature.Afflictions.SaveNow(ChangedAffliction, StatusModifier, Fight);
                }
                else
                {
                    Creature.Afflictions.LowerStageOnce(ChangedAffliction, Fight);
                }

                if (!ChangesEach)
                {
                    return;
                }
            }
        }
    }
}
