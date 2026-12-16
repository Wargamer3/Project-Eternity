namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell is cast on one target picked at random: it is worth the average of its targets.</summary>
    public sealed class AIRandomTargetScoring : AISpellTargetScoring
    {
        private readonly int TargetCount;
        private decimal TotalTargetGoldValue;

        public override bool AffectsAllTargets
        {
            get
            {
                return false;
            }
        }

        public AIRandomTargetScoring(int TargetCount)
        {
            this.TargetCount = TargetCount;
        }

        public override void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue)
        {
            TotalTargetGoldValue += TargetGoldValue;
        }

        public override decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext)
        {
            AISelectedSpellContext = SpellContext;
            return TotalTargetGoldValue / TargetCount;
        }
    }
}
