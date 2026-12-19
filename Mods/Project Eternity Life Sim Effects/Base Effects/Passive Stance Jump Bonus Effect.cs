using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the jumps of the character easier and its Leaps longer until it leaves its stance, as Crane Stance does.
    public sealed class PassiveStanceJumpBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Jump Bonus";

        private int _DifficultyReduction;
        private int _HorizontalFeet;
        private int _VerticalFeet;

        public PassiveStanceJumpBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceJumpBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultyReduction = BR.ReadInt32();
            _HorizontalFeet = BR.ReadInt32();
            _VerticalFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DifficultyReduction);
            BW.Write(_HorizontalFeet);
            BW.Write(_VerticalFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            JumpModifiers CurrentModifiers = TraitOwner.Combat.StanceJumpModifiers;
            int DifficultyReduction = Math.Max(CurrentModifiers.DifficultyReduction, _DifficultyReduction);
            int HorizontalFeet = Math.Max(CurrentModifiers.HorizontalFeet, _HorizontalFeet);
            int VerticalFeet = Math.Max(CurrentModifiers.VerticalFeet, _VerticalFeet);
            TraitOwner.Combat.StanceJumpModifiers = new JumpModifiers(DifficultyReduction, HorizontalFeet, VerticalFeet);

            return "Stance jump bonus";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceJumpBonusEffect NewEffect = new PassiveStanceJumpBonusEffect(Params);

            NewEffect._DifficultyReduction = _DifficultyReduction;
            NewEffect._HorizontalFeet = _HorizontalFeet;
            NewEffect._VerticalFeet = _VerticalFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceJumpBonusEffect CopyEffect = (PassiveStanceJumpBonusEffect)Copy;

            _DifficultyReduction = CopyEffect._DifficultyReduction;
            _HorizontalFeet = CopyEffect._HorizontalFeet;
            _VerticalFeet = CopyEffect._VerticalFeet;
        }

        #region Properties

        [Category("Jump")]
        [Description("Amount to reduce the difficulty of jump checks while in the stance.")]
        [DefaultValue(0)]
        public int DifficultyReduction
        {
            get
            {
                return _DifficultyReduction;
            }

            set
            {
                _DifficultyReduction = value;
            }
        }

        [Category("Jump")]
        [Description("Additional range in feet for a horizontal Leap while in the stance.")]
        [DefaultValue(0)]
        public int HorizontalFeet
        {
            get
            {
                return _HorizontalFeet;
            }

            set
            {
                _HorizontalFeet = value;
            }
        }

        [Category("Jump")]
        [Description("Additional height in feet for a vertical Leap while in the stance.")]
        [DefaultValue(0)]
        public int VerticalFeet
        {
            get
            {
                return _VerticalFeet;
            }

            set
            {
                _VerticalFeet = value;
            }
        }

        #endregion
    }
}
