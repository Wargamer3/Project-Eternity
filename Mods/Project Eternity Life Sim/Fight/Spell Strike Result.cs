namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a Strike a spell made came out: its roll, the creature it was made against and its degree, which is to the spell what that of a spell attack is.
    public sealed class SpellStrikeResult
    {
        public readonly StrikeContext Context;
        public readonly PlayerCharacter StruckCreature;
        public readonly StrikeDegree Degree;

        // NeedsDamage: a hit that dealt none is a failure for the spell, as a blow that must wound to frighten.
        public SpellStrikeResult(StrikeContext Context, bool NeedsDamage)
        {
            this.Context = Context;
            StruckCreature = Context.Target;
            Degree = Context.Degree;
            if (NeedsDamage && Context.Roll.Hit && Context.Roll.DamageDealt <= 0)
            {
                Degree = StrikeDegree.Failure;
            }
        }

        // What the Strike does to another creature than the one it was made against, as a spell that goes on to it.
        public SpellStrikeResult(SpellStrikeResult Source, PlayerCharacter ReachedCreature)
        {
            Context = Source.Context;
            StruckCreature = ReachedCreature;
            Degree = Source.Degree;
        }

        public bool IsHit()
        {
            return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
        }
    }
}
