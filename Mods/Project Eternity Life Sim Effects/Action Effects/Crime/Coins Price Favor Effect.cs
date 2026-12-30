using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the speaker pays for a favor, once the person agrees. It makes a favor easier with a difficulty below 0.
    /// </summary>
    public sealed class CoinsPriceFavorEffect : FavorEffect
    {
        public const string CoinsPriceFavorEffectName = "Coins Price Favor";

        private int _Coins = 10;

        public CoinsPriceFavorEffect()
            : base(CoinsPriceFavorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            base.DoWrite(BW);
            BW.Write(_Coins);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            CoinsPriceFavorEffect LoadedEffect = new CoinsPriceFavorEffect();
            LoadedEffect.ReadFavor(BR);
            LoadedEffect._Coins = BR.ReadInt32();
            return LoadedEffect;
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return Params.ActivationContext.User.Inventory.GetCarriedCoins() >= _Coins;
        }

        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Payer = Params.ActivationContext.User;
            PlayerCharacter Paid = Params.ActivationContext.Target;
            Payer.Inventory.SetCarriedCoins(Payer.Inventory.GetCarriedCoins() - _Coins);
            Paid.Inventory.SetCarriedCoins(Paid.Inventory.GetCarriedCoins() + _Coins);
        }

        #region Properties

        [Category("Favor")]
        [Description("How many coins the speaker gives.")]
        [DefaultValue(10)]
        public int Coins
        {
            get
            {
                return _Coins;
            }

            set
            {
                _Coins = value;
            }
        }

        #endregion
    }
}
