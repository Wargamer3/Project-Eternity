using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A status bonus to damage for each damage die of the weapon, as gravity that makes the blow heavier. The extra dice of other effects do not count. Runs at the
    // Before Strike Damage moment.
    public sealed class StrikeStatusDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Status Damage Per Die";

        private int _AmountPerDie = 2;

        public StrikeStatusDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeStatusDamagePerDieEffect(LifeSimCharacterParams Params)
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
            Roll.RaiseStatusDamageBonus(Amount);
            return "Status bonus to damage +" + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeStatusDamagePerDieEffect NewEffect = new StrikeStatusDamagePerDieEffect(Params);
            NewEffect._AmountPerDie = _AmountPerDie;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeStatusDamagePerDieEffect CopyEffect = (StrikeStatusDamagePerDieEffect)Copy;
            _AmountPerDie = CopyEffect._AmountPerDie;
        }

        #region Properties

        [Category("Damage")]
        [Description("Status bonus to damage for each weapon damage die.")]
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
