using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a swim Speed: what it moves in water, in a fight and out of one.
    public sealed class PassiveSwimSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Swim Speed";

        private int _Feet = 15;

        public PassiveSwimSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveSwimSpeedEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Swimmer = Params.BattleContext.Self;
            Swimmer.Combat.SwimSpeedFeet = Math.Max(Swimmer.Combat.SwimSpeedFeet, _Feet);
            Swimmer.Movement.SwimPace = Math.Max(Swimmer.Movement.SwimPace, _Feet / CharacterMovement.UsualSwimFeet);
            return "Swims " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSwimSpeedEffect NewEffect = new PassiveSwimSpeedEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSwimSpeedEffect CopyEffect = (PassiveSwimSpeedEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Speed")]
        [Description("The swim Speed in feet.")]
        [DefaultValue(15)]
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
