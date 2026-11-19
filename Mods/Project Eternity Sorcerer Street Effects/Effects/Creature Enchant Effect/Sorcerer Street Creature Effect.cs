namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Shares the AI preview setup for effects that need creature values to score a spell.
    public abstract class SorcererStreetCreatureEffect : SorcererStreetEffect
    {
        protected SorcererStreetCreatureEffect(string EffectTypeName, bool IsPassive)
            : base(EffectTypeName, IsPassive)
        {
        }

        protected SorcererStreetCreatureEffect(string EffectTypeName, bool IsPassive, SorcererStreetBattleParams Params)
            : base(EffectTypeName, IsPassive, Params)
        {
        }

        public sealed override bool PreviewForAI()
        {
            if (Params.AISpellPreview.ExpectedCreatureState == null)
            {
                return false;
            }

            return PreviewCreatureForAI();
        }

        protected abstract bool PreviewCreatureForAI();
    }
}
