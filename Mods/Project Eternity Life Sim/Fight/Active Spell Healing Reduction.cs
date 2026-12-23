namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hit Points an active spell takes from the healing the creatures it affects receive, as a hand's imprint, or half of it, as a touch of undeath.
    public sealed class ActiveSpellHealingReduction
    {
        // The healing it counts for: that with one of these traits, separated by |. Empty for any.
        public readonly string TraitPaths;
        public readonly bool Halves;
        public readonly int Amount;
        // The amount follows the creature's save against the spell: half on a success and double on a critical failure.
        public readonly bool FollowsSave;
        // The spell ends for the creature once it reduced a healing.
        public readonly bool EndsSpell;

        public ActiveSpellHealingReduction(string TraitPaths, bool Halves, int Amount, bool FollowsSave, bool EndsSpell)
        {
            this.TraitPaths = TraitPaths;
            this.Halves = Halves;
            this.Amount = Amount;
            this.FollowsSave = FollowsSave;
            this.EndsSpell = EndsSpell;
        }

        // The Hit Points it takes from the healing of the creature.
        public int GetReduction(ActiveSpell ReducingSpell, PlayerCharacter Creature, int HealAmount)
        {
            int Reduction = Amount;
            if (FollowsSave && ReducingSpell.RemembersSaveDegree(Creature))
            {
                StrikeDegree Degree = ReducingSpell.GetSaveDegree(Creature);
                if (Degree == StrikeDegree.Success)
                {
                    Reduction = Amount / 2;
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Reduction = Amount * 2;
                }
            }

            if (Halves)
            {
                Reduction += HealAmount - HealAmount / 2;
            }

            return Reduction;
        }
    }
}
