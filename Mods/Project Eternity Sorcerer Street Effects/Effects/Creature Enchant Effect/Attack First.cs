using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AttackFirstEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Attack First";
        private const int AISummonScore = 10;
        private const int AITerrainChangeScore = 20;
        private const int AIExchangeScore = 20;

        public AttackFirstEffect()
            : base(Name, false)
        {
        }

        public AttackFirstEffect(SorcererStreetBattleParams Params)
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
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            // A creature attacks first or last, never both: the latest ability replaces the other.
            CardAbilities SelfAbilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            SelfAbilities.AttackFirst = true;
            SelfAbilities.AttackLast = false;
            return "Attacks First";
        }

        protected override BaseEffect DoCopy()
        {
            AttackFirstEffect NewEffect = new AttackFirstEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
