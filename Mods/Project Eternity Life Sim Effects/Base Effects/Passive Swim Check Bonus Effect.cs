using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character without a swim Speed swims farther with each action, as one whose successes to Swim are critical successes. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSwimCheckBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Swim Check Bonus";

        private int _Feet = 5;

        public PassiveSwimCheckBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSwimCheckBonusEffect(LifeSimCharacterParams Params)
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
            Combat.SwimCheckBonusFeet = Math.Max(Combat.SwimCheckBonusFeet, _Feet);
            return "Swims " + _Feet + " feet farther";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSwimCheckBonusEffect NewEffect = new PassiveSwimCheckBonusEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSwimCheckBonusEffect CopyEffect = (PassiveSwimCheckBonusEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Swim")]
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
