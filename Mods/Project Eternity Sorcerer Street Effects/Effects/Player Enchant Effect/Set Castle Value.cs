using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCastleValueEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Castle Value";


        private float _CastleValueMultiplier = 1;

        public SetCastleValueEffect()
            : base(Name, false)
        {
        }

        public SetCastleValueEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetCastleValueEffect(SorcererStreetBattleParams Params, float DiceValue)
            : base(Name, false, Params)
        {
            this.CastleValueMultiplier = DiceValue;
        }

        protected override void Load(BinaryReader BR)
        {
            CastleValueMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CastleValueMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CastleValueMultiplier = CastleValueMultiplier;
            return "Set Castle Value";
        }

        protected override BaseEffect DoCopy()
        {
            SetCastleValueEffect NewEffect = new SetCastleValueEffect(Params, CastleValueMultiplier);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetCastleValueEffect SetDiceValueEffectCopy = (SetCastleValueEffect)Copy;
            CastleValueMultiplier = SetDiceValueEffectCopy.CastleValueMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to the player's castle value.")]
        [DefaultValue(1f)]
        public float CastleValueMultiplier
        {
            get
            {
                return _CastleValueMultiplier;
            }
            set
            {
                _CastleValueMultiplier = value;
            }
        }

        #endregion
    }

}
