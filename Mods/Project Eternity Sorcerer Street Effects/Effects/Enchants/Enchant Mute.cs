using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The player cannot use spells.
    /// </summary>
    public sealed class EnchantMuteEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mute";

        private int _Turns = 1;

        public EnchantMuteEffect()
            : this(null)
        {
        }

        public EnchantMuteEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long SpellValue = 0;
            foreach (Card HandCard in SpellContext.Target.ListCardInHand)
            {
                if (HandCard == SpellContext.CastingCard || HandCard.CardType != SpellCard.SpellCardType)
                {
                    continue;
                }

                if (SpellBoardValue.IsUnknownToAI(HandCard, SpellContext.Target, SpellContext.SpellUser) || HandCard.MagicCost <= SpellContext.Target.Gold)
                {
                    SpellValue = Math.Max(SpellValue, SpellBoardValue.GetHandCardValueForAI(HandCard, SpellContext.Target, SpellContext.SpellUser));
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -SpellValue * _Turns));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellCardUseLimitEffect SpellLimit = new SpellCardUseLimitEffect(Params);
            SpellLimit.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            SpellLimit.Lifetime[0].LifetimeTypeValue = _Turns;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, SpellLimit, IconHolder.Icons.sprPlayerSilence);
            return "Mute";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMuteEffect NewEffect = new EnchantMuteEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantMuteEffect Source = (EnchantMuteEffect)Copy;
            _Turns = Source._Turns;
        }

        #region Properties

        [Category("Enchant")]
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
