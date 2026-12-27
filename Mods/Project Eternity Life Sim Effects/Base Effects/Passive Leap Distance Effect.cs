using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each Leap of the character goes as far as it says in any direction, without a check. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveLeapDistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Leap Distance";

        private int _Feet = 30;

        public PassiveLeapDistanceEffect()
            : base(Name, false)
        {
        }

        public PassiveLeapDistanceEffect(LifeSimCharacterParams Params)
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
            Combat.OwnLeapFeet = Math.Max(Combat.OwnLeapFeet, _Feet);
            return "Leaps " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLeapDistanceEffect NewEffect = new PassiveLeapDistanceEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLeapDistanceEffect CopyEffect = (PassiveLeapDistanceEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Leap")]
        [Description("The distance in feet, up as well as forward.")]
        [DefaultValue(30)]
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
