using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player's creatures and items cost half their price and the player cannot use spells.
    public sealed class EnchantLifeForceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Life Force";

        private bool _AffectsItems = true;
        private string _LifetimeType = SkillEffect.LifetimeTypeTurns;
        private int _LifetimeValue = 3;

        public EnchantLifeForceEffect()
            : base(Name, false)
        {
        }

        public EnchantLifeForceEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AffectsItems = BR.ReadBoolean();
            _LifetimeType = BR.ReadString();
            _LifetimeValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AffectsItems);
            BW.Write(_LifetimeType);
            BW.Write(_LifetimeValue);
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
            long CreatureHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            long ItemHandCost = 0;
            if (_AffectsItems)
            {
                ItemHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, ItemCard.ItemCardType);
            }

            long SpellHandCost = SpellBoardValue.GetSpellHandCostForAI(SpellContext.Target, SpellContext.SpellUser, SpellContext.CastingCard);
            long CostChange = (CreatureHandCost + ItemHandCost) / 2 - SpellHandCost;
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, CostChange));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetCreatureCostEffect CreatureCost = new SetCreatureCostEffect(Params, 0.5f);
            CreatureCost.Lifetime[0].LifetimeType = _LifetimeType;
            CreatureCost.Lifetime[0].LifetimeTypeValue = _LifetimeValue;

            SpellCardUseLimitEffect SpellLimit = new SpellCardUseLimitEffect(Params);
            SpellLimit.Lifetime[0].LifetimeType = _LifetimeType;
            SpellLimit.Lifetime[0].LifetimeTypeValue = _LifetimeValue;

            List<BaseEffect> ListEffect = new List<BaseEffect>() { CreatureCost, SpellLimit };
            if (_AffectsItems)
            {
                SetItemCostEffect ItemCost = new SetItemCostEffect(Params, 0.5f);
                ItemCost.Lifetime[0].LifetimeType = _LifetimeType;
                ItemCost.Lifetime[0].LifetimeTypeValue = _LifetimeValue;
                ListEffect.Add(ItemCost);
            }

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, ListEffect, IconHolder.Icons.sprPlayerInnocence);
            return "Life Force";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantLifeForceEffect NewEffect = new EnchantLifeForceEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantLifeForceEffect SourceEffect = (EnchantLifeForceEffect)Copy;
            _AffectsItems = SourceEffect._AffectsItems;
            _LifetimeType = SourceEffect._LifetimeType;
            _LifetimeValue = SourceEffect._LifetimeValue;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Whether items cost half their price too, or only creatures.")]
        [DefaultValue(true)]
        public bool AffectsItems
        {
            get
            {
                return _AffectsItems;
            }
            set
            {
                _AffectsItems = value;
            }
        }

        [Category("Enchant")]
        [Description("When the enchantment ends: Turns, or Sorcerer Street Castle Reached.")]
        [DefaultValue(SkillEffect.LifetimeTypeTurns)]
        public string LifetimeType
        {
            get
            {
                return _LifetimeType;
            }
            set
            {
                _LifetimeType = value;
            }
        }

        [Category("Enchant")]
        [Description("Number of turns, or of castle visits, before the enchantment ends.")]
        [DefaultValue(3)]
        public int LifetimeValue
        {
            get
            {
                return _LifetimeValue;
            }
            set
            {
                _LifetimeValue = value;
            }
        }

        #endregion
    }
}
