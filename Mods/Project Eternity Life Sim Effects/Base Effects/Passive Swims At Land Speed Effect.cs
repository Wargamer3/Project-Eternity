using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a swim Speed as high as its land Speed, or a part of it. The best swim Speed counts.
    public sealed class PassiveSwimsAtLandSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Swims At Land Speed";

        private int _LandSpeedDivisor = 1;

        public PassiveSwimsAtLandSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveSwimsAtLandSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandSpeedDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandSpeedDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Swimmer = Params.BattleContext.Self;
            int SwimFeet = PracticeMath.GetOwnLandSpeedFeet(Swimmer) / _LandSpeedDivisor;
            Swimmer.Combat.SwimSpeedFeet = Math.Max(Swimmer.Combat.SwimSpeedFeet, SwimFeet);
            Swimmer.Movement.SwimPace = Math.Max(Swimmer.Movement.SwimPace, SwimFeet / CharacterMovement.UsualSwimFeet);
            return "Swims " + SwimFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSwimsAtLandSpeedEffect NewEffect = new PassiveSwimsAtLandSpeedEffect(Params);
            NewEffect._LandSpeedDivisor = _LandSpeedDivisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSwimsAtLandSpeedEffect CopyEffect = (PassiveSwimsAtLandSpeedEffect)Copy;
            _LandSpeedDivisor = CopyEffect._LandSpeedDivisor;
        }

        #region Properties

        [Category("Effects")]
        [Description("Its land Speed is divided by this number, as 2 for half of it.")]
        [DefaultValue(1)]
        public int LandSpeedDivisor
        {
            get
            {
                return _LandSpeedDivisor;
            }

            set
            {
                _LandSpeedDivisor = value;
            }
        }

        #endregion
    }
}
