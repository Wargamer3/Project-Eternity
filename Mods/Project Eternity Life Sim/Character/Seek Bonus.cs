using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A circumstance bonus of a character with sharp senses to Seek the creatures near it.
    public sealed class SeekBonus
    {
        public readonly int Bonus;
        public readonly int DistanceFeet;
        // It comes from its ears, so a deafened character loses it.
        public readonly bool NeedsHearing;
        // The traits of the creatures it counts for. Empty for all of them.
        private readonly List<string> ListTraitPath;

        public SeekBonus(int Bonus, int DistanceFeet, bool NeedsHearing)
            : this(Bonus, DistanceFeet, NeedsHearing, new List<string>())
        {
        }

        public SeekBonus(int Bonus, int DistanceFeet, bool NeedsHearing, List<string> ListTraitPath)
        {
            this.ListTraitPath = ListTraitPath;
            this.Bonus = Bonus;
            this.DistanceFeet = DistanceFeet;
            this.NeedsHearing = NeedsHearing;
        }

        public bool CountsFor(PlayerCharacter SoughtCreature)
        {
            if (ListTraitPath.Count == 0)
            {
                return true;
            }

            foreach (string TraitPath in ListTraitPath)
            {
                if (SoughtCreature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
