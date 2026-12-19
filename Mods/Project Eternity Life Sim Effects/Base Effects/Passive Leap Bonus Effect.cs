using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lengthens the Leaps of the character, as Powerful Leap does.
    public sealed class PassiveLeapBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Leap Bonus";

        private int _HorizontalFeet = 5;
        private int _VerticalFeet = 2;

        public PassiveLeapBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveLeapBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HorizontalFeet = BR.ReadInt32();
            _VerticalFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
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
            TraitOwner.Combat.LeapHorizontalBonusFeet = Math.Max(TraitOwner.Combat.LeapHorizontalBonusFeet, _HorizontalFeet);
            TraitOwner.Combat.LeapVerticalBonusFeet = Math.Max(TraitOwner.Combat.LeapVerticalBonusFeet, _VerticalFeet);

            return "Leap +" + _HorizontalFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLeapBonusEffect NewEffect = new PassiveLeapBonusEffect(Params);

            NewEffect._HorizontalFeet = _HorizontalFeet;
            NewEffect._VerticalFeet = _VerticalFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLeapBonusEffect CopyEffect = (PassiveLeapBonusEffect)Copy;

            _HorizontalFeet = CopyEffect._HorizontalFeet;
            _VerticalFeet = CopyEffect._VerticalFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("Feet added to the horizontal distance of the Leaps of the character.")]
        [DefaultValue(5)]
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

        [Category("Movement")]
        [Description("Feet added to the height of the vertical Leaps of the character.")]
        [DefaultValue(2)]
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
