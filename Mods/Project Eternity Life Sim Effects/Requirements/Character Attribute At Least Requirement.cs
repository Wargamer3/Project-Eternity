using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attribute modifier of the character is high enough, as the Strength that makes its threats worse.
    public sealed class CharacterAttributeAtLeastRequirement : LifeSimRequirement
    {
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.STR;
        private int _Modifier = 5;

        public CharacterAttributeAtLeastRequirement()
            : this(null)
        {
        }

        public CharacterAttributeAtLeastRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Attribute At Least", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _Modifier = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Attribute);
            BW.Write(_Modifier);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.GetAttributeModifier(_Attribute) >= _Modifier;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAttributeAtLeastRequirement NewRequirement = new CharacterAttributeAtLeastRequirement(Params);
            NewRequirement._Attribute = _Attribute;
            NewRequirement._Modifier = _Modifier;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAttributeAtLeastRequirement CopyRequirement = (CharacterAttributeAtLeastRequirement)Copy;
            _Attribute = CopyRequirement._Attribute;
            _Modifier = CopyRequirement._Modifier;
        }

        #region Properties

        [Category("Attribute")]
        [Description("The attribute.")]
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

        [Category("Attribute")]
        [Description("The lowest modifier.")]
        [DefaultValue(5)]
        public int Modifier
        {
            get
            {
                return _Modifier;
            }

            set
            {
                _Modifier = value;
            }
        }

        #endregion
    }
}
