using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SupportEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Support";
        private const int AISummonScore = 10;
        private const int AITerrainChangeScore = 10;
        private const int AIExchangeScore = 10;
        private const int AIHandKeepScore = 15;

        public SupportEffect()
            : base(Name, false)
        {
        }

        public SupportEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SummonScore += AISummonScore;
            ExpectedCreatureState.TerrainChangeScore += AITerrainChangeScore;
            ExpectedCreatureState.ExchangeScore += AIExchangeScore;
            ExpectedCreatureState.HandKeepScore += AIHandKeepScore;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).SupportCreature = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SupportEffect NewEffect = new SupportEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
