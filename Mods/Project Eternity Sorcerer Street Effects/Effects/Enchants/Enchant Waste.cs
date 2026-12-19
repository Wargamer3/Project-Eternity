using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Target enemy Player's creature and item cards cost double magic until target reaches the castle.
    public sealed class EnchantWasteEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Waste";

        private float _Multiplier = 2f;
        private string _LifetimeType = CastleTerrain.CastleReachedLifetimeType;
        private int _LifetimeValue = 1;

        public EnchantWasteEffect()
            : base(Name, false)
        {
        }

        public EnchantWasteEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Multiplier = BR.ReadSingle();
            _LifetimeType = BR.ReadString();
            _LifetimeValue = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Multiplier);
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
            long ItemHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, ItemCard.ItemCardType);
            long CreatureHandCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            long CostChange = (long)((ItemHandCost + CreatureHandCost) * (_Multiplier - 1f));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -CostChange));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SetItemCostEffect NewSetItemCostEffect = new SetItemCostEffect(Params, _Multiplier);
            NewSetItemCostEffect.Lifetime[0].LifetimeType = _LifetimeType;
            NewSetItemCostEffect.Lifetime[0].LifetimeTypeValue = _LifetimeValue;

            SetCreatureCostEffect NewSetCreatureCostEffect = new SetCreatureCostEffect(Params, _Multiplier);
            NewSetCreatureCostEffect.Lifetime[0].LifetimeType = _LifetimeType;
            NewSetCreatureCostEffect.Lifetime[0].LifetimeTypeValue = _LifetimeValue;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewSetItemCostEffect, NewSetCreatureCostEffect }, IconHolder.Icons.sprPlayerWaste);
            return "Waste";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantWasteEffect NewEffect = new EnchantWasteEffect(Params);
            NewEffect._Multiplier = _Multiplier;
            NewEffect._LifetimeType = _LifetimeType;
            NewEffect._LifetimeValue = _LifetimeValue;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantWasteEffect SourceEffect = (EnchantWasteEffect)Copy;
            _Multiplier = SourceEffect._Multiplier;
            _LifetimeType = SourceEffect._LifetimeType;
            _LifetimeValue = SourceEffect._LifetimeValue;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Multiplier applied to the target's creature and item card costs.")]
        [DefaultValue(2f)]
        public float Multiplier
        {
            get
            {
                return _Multiplier;
            }
            set
            {
                _Multiplier = value;
            }
        }

        [Category("Enchant")]
        [Description("When the cost change ends: Turns, or Sorcerer Street Castle Reached.")]
        [DefaultValue(CastleTerrain.CastleReachedLifetimeType)]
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
        [Description("Number of turns, or of castle visits, before the cost change ends.")]
        [DefaultValue(1)]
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
