using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RegenerateEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Regenerate";
        private const int AITerrainChangeScore = 10;
        private const int AIExchangeScore = 10;

        public RegenerateEffect()
            : base(Name, false)
        {
        }

        public RegenerateEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.TerrainChangeScore += AITerrainChangeScore;
            ExpectedCreatureState.ExchangeScore += AIExchangeScore;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).Regenerate = true;
            return "Regenerate";
        }

        protected override BaseEffect DoCopy()
        {
            RegenerateEffect NewEffect = new RegenerateEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
