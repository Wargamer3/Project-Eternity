using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons the character throws have a longer range increment. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveThrownRangeBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Thrown Range Bonus";

        private int _Feet = 10;

        public PassiveThrownRangeBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveThrownRangeBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ThrownRangeBonusFeet += _Feet;
            return "Thrown range +" + _Feet;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveThrownRangeBonusEffect NewEffect = new PassiveThrownRangeBonusEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveThrownRangeBonusEffect CopyEffect = (PassiveThrownRangeBonusEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Throw")]
        [Description("How much longer the range increment is, in feet.")]
        [DefaultValue(10)]
        public int Feet
        {
            get
            {
                return _Feet;
            }
            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
