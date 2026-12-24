using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Raises the price of every symbol while the player is enchanted.
    public sealed class SymbolPriceIncreaseEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Symbol Price Increase";

        private int _Percent;

        public SymbolPriceIncreaseEffect()
            : base(Name, false)
        {
        }

        public SymbolPriceIncreaseEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SymbolPriceIncreaseEffect(SorcererStreetBattleParams Params, int Percent)
            : base(Name, false, Params)
        {
            _Percent = Percent;
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).SymbolPriceIncrease = _Percent;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new SymbolPriceIncreaseEffect(Params, _Percent);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SymbolPriceIncreaseEffect SourceEffect = (SymbolPriceIncreaseEffect)Copy;
            _Percent = SourceEffect._Percent;
        }

        #region Properties

        [Category("Effects")]
        [Description("The percentage added to every symbol price.")]
        [DefaultValue(0)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
