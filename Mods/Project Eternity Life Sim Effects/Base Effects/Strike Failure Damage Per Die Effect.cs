using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the Strike fails, and does not critically fail, it deals damage of its own type for each damage die of the weapon. Runs at the Before Strike Roll moment.
    public sealed class StrikeFailureDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Failure Damage Per Die";

        private int _AmountPerDie = 1;
        private int _Flat = 0;

        public StrikeFailureDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeFailureDamagePerDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AmountPerDie = BR.ReadInt32();
            _Flat = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AmountPerDie);
            BW.Write(_Flat);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            DamagePacket FailureDamage = new DamagePacket();
            FailureDamage.Type = Roll.DamageType;
            FailureDamage.Flat = (_AmountPerDie * Roll.WeaponDiceCount) + _Flat;
            Roll.ListFailureDamage.Add(FailureDamage);
            return "Deals " + FailureDamage.Flat + " on a failure";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeFailureDamagePerDieEffect NewEffect = new StrikeFailureDamagePerDieEffect(Params);
            NewEffect._AmountPerDie = _AmountPerDie;
            NewEffect._Flat = _Flat;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeFailureDamagePerDieEffect CopyEffect = (StrikeFailureDamagePerDieEffect)Copy;
            _AmountPerDie = CopyEffect._AmountPerDie;
            _Flat = CopyEffect._Flat;
        }

        #region Properties

        [Category("Damage")]
        [Description("Damage for each weapon damage die.")]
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
        [Description("What is added to the damage whatever the number of dice.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        #endregion
    }
}
