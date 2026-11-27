using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetItemCostEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Item Cost";


        private float _ItemCostMultiplier = 1;

        public SetItemCostEffect()
            : base(Name, false)
        {
        }

        public SetItemCostEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetItemCostEffect(SorcererStreetBattleParams Params, float CreatuteCostMultiplier)
            : base(Name, false, Params)
        {
            this.ItemCostMultiplier = CreatuteCostMultiplier;
        }

        protected override void Load(BinaryReader BR)
        {
            ItemCostMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(ItemCostMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemCostMultiplier = ItemCostMultiplier;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SetItemCostEffect NewEffect = new SetItemCostEffect(Params, ItemCostMultiplier);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetItemCostEffect SetDiceValueEffectCopy = (SetItemCostEffect)Copy;
            ItemCostMultiplier = SetDiceValueEffectCopy.ItemCostMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to item card costs.")]
        [DefaultValue(1f)]
        public float ItemCostMultiplier
        {
            get
            {
                return _ItemCostMultiplier;
            }
            set
            {
                _ItemCostMultiplier = value;
            }
        }

        #endregion
    }

}
