using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // More damage for a thing the Strike damages, as a wall or the shield that blocks it, for each damage die of the weapon. The extra dice of other effects do not count.
    // Runs at the Before Strike Damage moment.
    public sealed class StrikeObjectDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Object Damage Per Die";

        private int _AmountPerDie = 2;

        public StrikeObjectDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeObjectDamagePerDieEffect(LifeSimCharacterParams Params)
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
            Roll.RaiseObjectDamage(Amount);

            return "Damage to things +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeObjectDamagePerDieEffect NewEffect = new StrikeObjectDamagePerDieEffect(Params);

            NewEffect._AmountPerDie = _AmountPerDie;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeObjectDamagePerDieEffect CopyEffect = (StrikeObjectDamagePerDieEffect)Copy;

            _AmountPerDie = CopyEffect._AmountPerDie;
        }

        #region Properties

        [Category("Damage")]
        [Description("Additional damage to a thing for each weapon damage die.")]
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
