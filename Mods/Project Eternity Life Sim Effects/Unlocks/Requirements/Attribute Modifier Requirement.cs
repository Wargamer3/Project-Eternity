using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character's attribute modifier is at least this value, such as Charisma +2.
    public sealed class AttributeModifierUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Attribute Modifier";

        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.STR;
        private int _MinimumModifier = 2;

        public AttributeModifierUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return Params.Owner.GetAttributeModifier(_Attribute) >= _MinimumModifier;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
            BW.Write(_MinimumModifier);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new AttributeModifierUnlockRequirementEvaluator { _Attribute = _Attribute, _MinimumModifier = _MinimumModifier };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new AttributeModifierUnlockRequirementEvaluator { _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte(), _MinimumModifier = BR.ReadInt32() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Attribute whose modifier is checked.")]
        [DefaultValue(PlayerCharacter.CharacterStats.STR)]
        public PlayerCharacter.CharacterStats Attribute
        {
            get
            {
                return _Attribute;
            }

            set
            {
                _Attribute = value;
            }
        }

        [Category("Requirement")]
        [Description("Lowest attribute modifier that meets the requirement, such as 2 for Charisma +2.")]
        [DefaultValue(2)]
        public int MinimumModifier
        {
            get
            {
                return _MinimumModifier;
            }

            set
            {
                _MinimumModifier = value;
            }
        }

        #endregion
    }
}
