namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIAllTargetsScoring : AISpellTargetScoring
    {
        private decimal TotalTargetGoldValue;

        public override bool AffectsAllTargets
        {
            get
            {
                return true;
            }
        }

        public override void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue)
        {
            TotalTargetGoldValue += TargetGoldValue;
        }

        public override decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext)
        {
            AISelectedSpellContext = SpellContext;
            return TotalTargetGoldValue;
        }
    }
}
