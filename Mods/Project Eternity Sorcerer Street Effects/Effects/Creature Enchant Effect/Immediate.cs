using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Allow all territory command after taking a land (either vacant or after a battle)
    public sealed class ImmediateEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Immediate";
        private const int AISummonScore = 20;
        private const int AIExchangeScore = 20;
        private const int AIHandKeepScore = 20;

        public ImmediateEffect()
            : base(Name, false)
        {
        }

        public ImmediateEffect(SorcererStreetBattleParams Params)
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
            ExpectedCreatureState.ExchangeScore += AIExchangeScore;
            ExpectedCreatureState.HandKeepScore += AIHandKeepScore;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).Immediate = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ImmediateEffect NewEffect = new ImmediateEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
