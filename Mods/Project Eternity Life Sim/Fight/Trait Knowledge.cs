namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A skill that always tells a creature about those with a trait, as a Lore of war about troops, with the lower DC of a fitting Lore.
    public sealed class TraitKnowledge
    {
        public readonly string SkillPath;
        public readonly string TraitName;
        // How much less the rarity of the creature adds to the DC, down to nothing.
        public readonly int RarityReduction;

        public TraitKnowledge(string SkillPath, string TraitName, int RarityReduction)
        {
            this.SkillPath = SkillPath;
            this.TraitName = TraitName;
            this.RarityReduction = RarityReduction;
        }
    }
}
