namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>How the values of a spell's targets add up to the value of the spell. The spell's target type picks it.</summary>
    public abstract class AISpellTargetScoring
    {
        // True when the spell is cast on every target at once, so no target can be left out.
        public abstract bool AffectsAllTargets { get; }

        public abstract void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue);

        // The spell's value before its costs. AISelectedSpellContext is what the AI casts it on, or null when no target is worth it.
        public abstract decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext);
    }
}
