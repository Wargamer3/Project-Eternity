using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A circumstance bonus to damage for each damage die of the weapon, as the second of a pair of twin blades. The extra dice of other effects do not count. Runs at the
    // Before Strike Damage moment.
    public sealed class StrikeCircumstanceDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Circumstance Damage Per Die";

        private int _AmountPerDie = 1;
        private int _Flat = 0;

        public StrikeCircumstanceDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeCircumstanceDamagePerDieEffect(LifeSimCharacterParams Params)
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
            int Amount = (_AmountPerDie * Roll.WeaponDiceCount) + _Flat;
            Roll.RaiseCircumstanceDamageBonus(Amount);

            return "Circumstance bonus to damage +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCircumstanceDamagePerDieEffect NewEffect = new StrikeCircumstanceDamagePerDieEffect(Params);

            NewEffect._AmountPerDie = _AmountPerDie;
            NewEffect._Flat = _Flat;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCircumstanceDamagePerDieEffect CopyEffect = (StrikeCircumstanceDamagePerDieEffect)Copy;

            _AmountPerDie = CopyEffect._AmountPerDie;
            _Flat = CopyEffect._Flat;
        }

        #region Properties

        [Category("Damage")]
        [Description("Circumstance bonus to damage for each weapon damage die.")]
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
        [Description("What is added to the bonus whatever the number of dice.")]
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
