namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell is cast on one target the AI chooses: it is worth its best target.</summary>
    public sealed class AIBestTargetScoring : AISpellTargetScoring
    {
        private decimal BestTargetGoldValue;
        private SpellActivationContext BestTargetSpellContext;

        public override bool AffectsAllTargets
        {
            get
            {
                return false;
            }
        }

        public override void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue)
        {
            if (TargetGoldValue > BestTargetGoldValue)
            {
                BestTargetGoldValue = TargetGoldValue;
                BestTargetSpellContext = TargetSpellContext;
            }
        }

        public override decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext)
        {
            AISelectedSpellContext = BestTargetSpellContext;
            return BestTargetGoldValue;
        }
    }
}
