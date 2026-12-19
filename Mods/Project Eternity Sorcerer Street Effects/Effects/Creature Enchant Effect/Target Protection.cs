using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TargetProtectionEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Target Protection";
        private const int AISummonScore = 10;
        private const int AITerrainChangeScore = 10;
        private const int AIExchangeScore = 10;

        public TargetProtectionEffect()
            : base(Name, false)
        {
        }

        public TargetProtectionEffect(SorcererStreetBattleParams Params)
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
            ExpectedCreatureState.TargetProtection = true;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).TargetProtection = true;
            return "Cannot be targeted by spells or territory abilities";
        }

        protected override BaseEffect DoCopy()
        {
            TargetProtectionEffect NewEffect = new TargetProtectionEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
