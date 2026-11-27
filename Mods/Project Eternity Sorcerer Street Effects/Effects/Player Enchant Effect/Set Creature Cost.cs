using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCreatureCostEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Creature Cost";


        private float _CreatuteCostMultiplier = 1;

        public SetCreatureCostEffect()
            : base(Name, false)
        {
        }

        public SetCreatureCostEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetCreatureCostEffect(SorcererStreetBattleParams Params, float CreatuteCostMultiplier)
            : base(Name, false, Params)
        {
            this.CreatuteCostMultiplier = CreatuteCostMultiplier;
        }

        protected override void Load(BinaryReader BR)
        {
            CreatuteCostMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CreatuteCostMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CreatureCostMultiplier = CreatuteCostMultiplier;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SetCreatureCostEffect NewEffect = new SetCreatureCostEffect(Params, CreatuteCostMultiplier);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetCreatureCostEffect SetDiceValueEffectCopy = (SetCreatureCostEffect)Copy;
            CreatuteCostMultiplier = SetDiceValueEffectCopy.CreatuteCostMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to creature card costs.")]
        [DefaultValue(1f)]
        public float CreatuteCostMultiplier
        {
            get
            {
                return _CreatuteCostMultiplier;
            }
            set
            {
                _CreatuteCostMultiplier = value;
            }
        }

        #endregion
    }

}
