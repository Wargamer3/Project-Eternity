namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell is cast on every target at once: it is worth their total.</summary>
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
