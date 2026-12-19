using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target enemy Player cannot claim tolls for 2 rounds.
    public sealed class EnchantBlackoutEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Blackout";

        private int _Duration = 2;

        public EnchantBlackoutEffect()
            : base(Name, false)
        {
        }

        public EnchantBlackoutEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Duration = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Duration);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            int Effectiveness = Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness;
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex && SpellContext.Target.GetHandCardCount(CreatureCard.CreatureCardType) <= Effectiveness / 2)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -_Duration * SpellBoardValue.GetReceivableToll(Params.Map, SpellContext.Target));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            TollCollectionLimitEffect TollLimit = new TollCollectionLimitEffect(Params);
            TollLimit.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            TollLimit.Lifetime[0].LifetimeTypeValue = _Duration;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, TollLimit, IconHolder.Icons.sprPlayerToll);
            return "Blackout";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantBlackoutEffect NewEffect = new EnchantBlackoutEffect(Params);
            NewEffect._Duration = _Duration;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantBlackoutEffect SourceEffect = (EnchantBlackoutEffect)Copy;
            _Duration = SourceEffect._Duration;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Number of turns the target cannot collect tolls.")]
        [DefaultValue(2)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        #endregion
    }
}
