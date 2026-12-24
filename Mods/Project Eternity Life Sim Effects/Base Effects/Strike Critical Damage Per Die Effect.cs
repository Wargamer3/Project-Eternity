using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A critical hit deals more damage for each damage die of the weapon, which it does not double, as a pick does. The extra dice of other effects do not count. Runs at the
    // Before Strike Damage moment.
    public sealed class StrikeCriticalDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Critical Damage Per Die";

        private int _AmountPerDie = 2;

        public StrikeCriticalDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeCriticalDamagePerDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AmountPerDie = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AmountPerDie);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int Amount = _AmountPerDie * Roll.WeaponDiceCount;
            Roll.CriticalDamage += Amount;

            return "Critical damage +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeCriticalDamagePerDieEffect NewEffect = new StrikeCriticalDamagePerDieEffect(Params);

            NewEffect._AmountPerDie = _AmountPerDie;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeCriticalDamagePerDieEffect CopyEffect = (StrikeCriticalDamagePerDieEffect)Copy;

            _AmountPerDie = CopyEffect._AmountPerDie;
        }

        #region Properties

        [Category("Damage")]
        [Description("Additional damage of a critical hit for each weapon damage die.")]
        [DefaultValue(2)]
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

        #endregion
    }
}
