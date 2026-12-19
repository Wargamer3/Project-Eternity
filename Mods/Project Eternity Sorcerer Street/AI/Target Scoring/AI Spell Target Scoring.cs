namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class AISpellTargetScoring
    {
        public abstract bool AffectsAllTargets { get; }

        public abstract void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue);

        public abstract decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext);
    }
}
