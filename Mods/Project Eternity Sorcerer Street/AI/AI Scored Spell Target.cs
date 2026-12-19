namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIScoredSpellTarget
    {
        public readonly SpellActivationContext TargetSpellContext;
        public readonly decimal TargetGoldValue;
        public readonly bool IsPreferredEnemy;

        public AIScoredSpellTarget(SpellActivationContext TargetSpellContext, decimal TargetGoldValue, bool IsPreferredEnemy)
        {
            this.TargetSpellContext = TargetSpellContext;
            this.TargetGoldValue = TargetGoldValue;
            this.IsPreferredEnemy = IsPreferredEnemy;
        }
    }
}
