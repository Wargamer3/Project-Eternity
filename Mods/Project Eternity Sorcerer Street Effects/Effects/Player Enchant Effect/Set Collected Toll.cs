using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCollectedTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Collected Toll";

        private float _CollectedTollMultiplier = 1;

        public SetCollectedTollEffect()
            : base(Name, false)
        {
        }

        public SetCollectedTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetCollectedTollEffect(SorcererStreetBattleParams Params, float CollectedTollMultiplier)
            : base(Name, false, Params)
        {
            this.CollectedTollMultiplier = CollectedTollMultiplier;
        }

        protected override void Load(BinaryReader BR)
        {
            CollectedTollMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CollectedTollMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CollectedTollMultiplier = CollectedTollMultiplier;
            return "Set Collected Toll";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetCollectedTollEffect(Params, CollectedTollMultiplier);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetCollectedTollEffect SourceEffect = (SetCollectedTollEffect)Copy;
            CollectedTollMultiplier = SourceEffect.CollectedTollMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to the tolls the player collects.")]
        [DefaultValue(1f)]
        public float CollectedTollMultiplier
        {
            get
            {
                return _CollectedTollMultiplier;
            }
            set
            {
                _CollectedTollMultiplier = value;
            }
        }

        #endregion
    }
}
