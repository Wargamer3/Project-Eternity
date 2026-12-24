using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every territory of the player has the same toll.
    /// </summary>
    public sealed class SetFixedTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Fixed Toll";

        private int _Toll = 200;

        public SetFixedTollEffect()
            : this(null)
        {
        }

        public SetFixedTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Toll = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Toll);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).FixedToll = _Toll;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SetFixedTollEffect NewEffect = new SetFixedTollEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetFixedTollEffect Source = (SetFixedTollEffect)Copy;
            _Toll = Source._Toll;
        }

        #region Properties

        [Category("Effects")]
        [Description("The toll of every territory of the player.")]
        [DefaultValue(200)]
        public int Toll
        {
            get
            {
                return _Toll;
            }
            set
            {
                _Toll = value;
            }
        }

        #endregion
    }
}
