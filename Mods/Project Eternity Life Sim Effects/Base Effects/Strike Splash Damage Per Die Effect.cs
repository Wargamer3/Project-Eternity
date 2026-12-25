using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A hit also deals damage of the weapon's type to the target and to every creature around it, for each damage die of the weapon, as from a scattergun. The extra dice of
    // other effects do not count. Runs at the Before Strike Damage moment.
    public sealed class StrikeSplashDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Splash Damage Per Die";

        private int _AmountPerDie = 1;
        private int _RadiusFeet = 5;
        private bool _SparesAttacker = false;

        public StrikeSplashDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeSplashDamagePerDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AmountPerDie = BR.ReadInt32();
            _RadiusFeet = BR.ReadInt32();
            _SparesAttacker = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AmountPerDie);
            BW.Write(_RadiusFeet);
            BW.Write(_SparesAttacker);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int Amount = _AmountPerDie * Roll.WeaponDiceCount;
            Roll.RaiseSplash(Amount, _RadiusFeet, _SparesAttacker);

            return "Splash " + Amount + " within " + _RadiusFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeSplashDamagePerDieEffect NewEffect = new StrikeSplashDamagePerDieEffect(Params);

            NewEffect._AmountPerDie = _AmountPerDie;
            NewEffect._RadiusFeet = _RadiusFeet;
            NewEffect._SparesAttacker = _SparesAttacker;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeSplashDamagePerDieEffect CopyEffect = (StrikeSplashDamagePerDieEffect)Copy;

            _AmountPerDie = CopyEffect._AmountPerDie;
            _RadiusFeet = CopyEffect._RadiusFeet;
            _SparesAttacker = CopyEffect._SparesAttacker;
        }

        #region Properties

        [Category("Damage")]
        [Description("Splash damage for each weapon damage die.")]
        [DefaultValue(1)]
        public int AmountPerDie
        {
            get
            {
                return _AmountPerDie;
            }
            set
            {
                _AmountPerDie = value;
            }
        }

        [Category("Damage")]
        [Description("How far from the target the creatures that take the splash can be, in feet.")]
        [DefaultValue(5)]
        public int RadiusFeet
        {
            get
            {
                return _RadiusFeet;
            }
            set
            {
                _RadiusFeet = value;
            }
        }

        [Category("Splash")]
        [Description("The attacker takes none of the splash, however close it is.")]
        [DefaultValue(false)]
        public bool SparesAttacker
        {
            get
            {
                return _SparesAttacker;
            }
            set
            {
                _SparesAttacker = value;
            }
        }

        #endregion
    }
}
