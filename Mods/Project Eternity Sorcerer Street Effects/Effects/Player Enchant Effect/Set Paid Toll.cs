using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetPaidTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Paid Toll";

        private float _PaidTollMultiplier = 1;

        public SetPaidTollEffect()
            : base(Name, false)
        {
        }

        public SetPaidTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetPaidTollEffect(SorcererStreetBattleParams Params, float PaidTollMultiplier)
            : base(Name, false, Params)
        {
            this.PaidTollMultiplier = PaidTollMultiplier;
        }

        protected override void Load(BinaryReader BR)
        {
            PaidTollMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(PaidTollMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).PaidTollMultiplier = PaidTollMultiplier;
            return "Set Paid Toll";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetPaidTollEffect(Params, PaidTollMultiplier);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetPaidTollEffect SourceEffect = (SetPaidTollEffect)Copy;
            PaidTollMultiplier = SourceEffect.PaidTollMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to the tolls the player pays.")]
        [DefaultValue(1f)]
        public float PaidTollMultiplier
        {
            get
            {
                return _PaidTollMultiplier;
            }
            set
            {
                _PaidTollMultiplier = value;
            }
        }

        #endregion
    }
}
