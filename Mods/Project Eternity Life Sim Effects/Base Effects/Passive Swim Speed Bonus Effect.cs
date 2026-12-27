using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds to the swim Speed of a character that has one. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSwimSpeedBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Swim Speed Bonus";

        private int _Feet = 5;

        public PassiveSwimSpeedBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSwimSpeedBonusEffect(LifeSimCharacterParams Params)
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
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.SwimSpeedBonusFeet += _Feet;
            return "Swims " + _Feet + " feet farther";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSwimSpeedBonusEffect NewEffect = new PassiveSwimSpeedBonusEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSwimSpeedBonusEffect CopyEffect = (PassiveSwimSpeedBonusEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Swim Speed")]
        [Description("The feet added.")]
        [DefaultValue(5)]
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
