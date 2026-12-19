using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantRemoveEnchantEffect : SorcererStreetEffect
    {
        public static string Name = EnchantHelper.RemoveEnchantEffectName;
        private const int MinimumBeneficiaryCount = 1;
        private const int StrictMinimumBeneficiaryCount = 2;
        private const int StrictEffectiveness = 7;

        public EnchantRemoveEnchantEffect()
            : base(Name, false)
        {
        }

        public EnchantRemoveEnchantEffect(SorcererStreetBattleParams Params)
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
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Preview.SpellContext;
            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (ExpectedCreatureState != null)
            {
                long CurrentEnchantmentGoldEstimate = ExpectedCreatureState.GetCurrentEnchantmentGoldEstimate(Params.Map, SpellContext);
                bool IsAlliedCreature = ExpectedCreatureState.Owner.TeamIndex == SpellContext.SpellUser.TeamIndex;
                if ((IsAlliedCreature && CurrentEnchantmentGoldEstimate < 0) || (!IsAlliedCreature && CurrentEnchantmentGoldEstimate > 0))
                {
                    Preview.SpellWideEstimates.AddTargetPoints(1);
                }

                RequireBeneficiariesAI(Preview);
                ExpectedCreatureState.SetEnchantmentGoldEstimate(string.Empty, 0);
                return true;
            }

            if (SpellContext.Terrain != null)
            {
                return false;
            }

            long EnchantmentGoldValue = SpellBoardValue.GetPlayerEnchantValue(Params.Map, SpellContext);
            Preview.ResourceEstimates.AddBoardGoldEstimate(-EnchantmentGoldValue);
            if (EnchantmentGoldValue < 0)
            {
                Preview.SpellWideEstimates.AddTargetPoints(1);
            }

            RequireBeneficiariesAI(Preview);
            return true;
        }

        private static void RequireBeneficiariesAI(AIEffectPreview Preview)
        {
            int MinimumBeneficiaries = MinimumBeneficiaryCount;
            if (Preview.SpellUserPreferences.SpellEffectiveness >= StrictEffectiveness)
            {
                MinimumBeneficiaries = StrictMinimumBeneficiaryCount;
            }

            Preview.SpellWideEstimates.RequireTargetPoints(MinimumBeneficiaries);
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (LocalContext.SelfCreature.Creature != null)
            {
                LocalContext.SelfCreature.Creature.Enchant = null;
                LocalContext.SelfCreature.Creature.ClearAbilities();
            }
            else
            {
                LocalContext.SelfCreature.Owner.Enchant = null;
                LocalContext.SelfCreature.Owner.ClearAbilities();
            }

            return "Remove Enchant";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantRemoveEnchantEffect NewEffect = new EnchantRemoveEnchantEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
