using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DefensiveEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Defensive";
        private const int AISummonScore = 20;
        private const int AIExchangeScore = 10;
        private const int AIHandKeepScore = -40;

        public DefensiveEffect()
            : base(Name, false)
        {
        }

        public DefensiveEffect(SorcererStreetBattleParams Params)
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
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).IsDefensive = true;
            return "Defensive";
        }

        protected override BaseEffect DoCopy()
        {
            DefensiveEffect NewEffect = new DefensiveEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
