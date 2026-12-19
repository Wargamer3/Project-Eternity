namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One effect on a creature that a counteract check can end: a spell, or what a creature imposed without a spell, with its counteract rank and DC.
    public sealed class CounteractTarget
    {
        // Null for an effect that is not a spell.
        public readonly ActiveSpell TargetSpell;
        public readonly PlayerCharacter OriginCreature;
        public readonly string Name;
        public readonly int Rank;
        public readonly int Difficulty;

        public CounteractTarget(ActiveSpell TargetSpell)
        {
            this.TargetSpell = TargetSpell;
            OriginCreature = TargetSpell.SpellUser;
            Name = TargetSpell.CastSpell.Name;
            Rank = TargetSpell.CastRank;
            Difficulty = TargetSpell.DifficultyClass;
            if (Difficulty <= 0)
            {
                Difficulty = CounteractRules.GetLevelDifficulty(TargetSpell.SpellUser.Level);
            }
        }

        public CounteractTarget(PlayerCharacter OriginCreature, string Name)
        {
            this.OriginCreature = OriginCreature;
            this.Name = Name;
            Rank = CounteractRules.GetCreatureCounteractRank(OriginCreature.Level);
            Difficulty = CounteractRules.GetLevelDifficulty(OriginCreature.Level);
        }
    }
}
