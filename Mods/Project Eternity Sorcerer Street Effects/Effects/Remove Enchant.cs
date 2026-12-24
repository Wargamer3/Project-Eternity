using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class EnchantRemoveEnchantEffect : SorcererStreetEffect
    {
        public static string Name = EnchantHelper.RemoveEnchantEffectName;
        private const int MinimumBeneficiaryCount = 1;
        private const int StrictMinimumBeneficiaryCount = 2;
        private const int StrictEffectiveness = 7;

        private bool _RemoveLandEnchants;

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
            _RemoveLandEnchants = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RemoveLandEnchants);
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
            TerrainSorcererStreet TargetLand = null;
            if (LocalContext.SpellContext != null)
            {
                TargetLand = LocalContext.SpellContext.Terrain;
            }

            if (LocalContext.SelfCreature.Creature != null)
            {
                CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, false, true);
                Target.Enchant = null;
                Target.ClearAbilities();
            }
            else if (TargetLand == null)
            {
                LocalContext.SelfCreature.Owner.Enchant = null;
                LocalContext.SelfCreature.Owner.ClearAbilities();
            }

            if (TargetLand != null)
            {
                TargetLand.Enchant = null;
            }

            if (_RemoveLandEnchants)
            {
                RemoveLandEnchantsFromBoard();
            }

            return "Erase";
        }

        private void RemoveLandEnchantsFromBoard()
        {
            foreach (TerrainSorcererStreet EnchantedLand in EnchantHelper.GetEnchantedLands(Params.Map))
            {
                EnchantedLand.Enchant = null;
            }
        }

        protected override BaseEffect DoCopy()
        {
            EnchantRemoveEnchantEffect NewEffect = new EnchantRemoveEnchantEffect(Params);
            NewEffect._RemoveLandEnchants = _RemoveLandEnchants;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantRemoveEnchantEffect SourceEffect = (EnchantRemoveEnchantEffect)Copy;
            _RemoveLandEnchants = SourceEffect._RemoveLandEnchants;
        }

        #region Properties

        [Category("Effects")]
        [Description("When enabled, the effect also ends the enchantments that wait on every land of the board.")]
        [DefaultValue(false)]
        public bool RemoveLandEnchants
        {
            get
            {
                return _RemoveLandEnchants;
            }
            set
            {
                _RemoveLandEnchants = value;
            }
        }

        #endregion
    }
}
