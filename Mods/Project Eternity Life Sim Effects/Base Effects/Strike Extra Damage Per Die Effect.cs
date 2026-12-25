using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals more damage for each damage die of the weapon, of no kind of bonus. The extra dice of other effects do not count. Runs at the Before Strike Damage
    // moment.
    public sealed class StrikeExtraDamagePerDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Extra Damage Per Die";

        private int _AmountPerDie = 2;

        public StrikeExtraDamagePerDieEffect()
            : base(Name, false)
        {
        }

        public StrikeExtraDamagePerDieEffect(LifeSimCharacterParams Params)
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
            int Amount = _AmountPerDie * Params.BattleContext.Roll.WeaponDiceCount;
            Params.BattleContext.Roll.ExtraDamage += Amount;
            return "Extra damage " + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeExtraDamagePerDieEffect NewEffect = new StrikeExtraDamagePerDieEffect(Params);
            NewEffect._AmountPerDie = _AmountPerDie;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeExtraDamagePerDieEffect CopyEffect = (StrikeExtraDamagePerDieEffect)Copy;
            _AmountPerDie = CopyEffect._AmountPerDie;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage for each weapon damage die.")]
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
