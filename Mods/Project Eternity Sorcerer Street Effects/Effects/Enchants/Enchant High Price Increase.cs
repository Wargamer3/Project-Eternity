using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player collects 130% of their tolls.
    public sealed class EnchantHighPriceIncreaseEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant High Price Increase";

        private int _Turns = 1;

        public EnchantHighPriceIncreaseEffect()
            : base(Name, false)
        {
        }

        public EnchantHighPriceIncreaseEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Turns);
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
            long AddedToll = SpellBoardValue.GetReceivableToll(Params.Map, SpellContext.Target) * 3 / 10 * _Turns;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, AddedToll));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetCollectedTollEffect NewCollectedTollEffect = new SetCollectedTollEffect(Params, 1.3f);
            NewCollectedTollEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewCollectedTollEffect.Lifetime[0].LifetimeTypeValue = _Turns;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCollectedTollEffect }, IconHolder.Icons.sprPlayerHighPriceIncrease);
            return "High Price Increase";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantHighPriceIncreaseEffect NewEffect = new EnchantHighPriceIncreaseEffect(Params);
            NewEffect._Turns = _Turns;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantHighPriceIncreaseEffect SourceEffect = (EnchantHighPriceIncreaseEffect)Copy;
            _Turns = SourceEffect._Turns;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(1)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
