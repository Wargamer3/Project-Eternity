using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid up to a level of the character, as what a higher level replaces.
    public sealed class CharacterMaximumLevelRequirement : LifeSimRequirement
    {
        private byte _MaximumLevel = 20;

        public CharacterMaximumLevelRequirement()
            : this(null)
        {
        }

        public CharacterMaximumLevelRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Maximum Level", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumLevel = BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MaximumLevel);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Level <= _MaximumLevel;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterMaximumLevelRequirement NewRequirement = new CharacterMaximumLevelRequirement(Params);
            NewRequirement._MaximumLevel = _MaximumLevel;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterMaximumLevelRequirement CopyRequirement = (CharacterMaximumLevelRequirement)Copy;
            _MaximumLevel = CopyRequirement._MaximumLevel;
        }

        #region Properties

        [Category("Level")]
        [Description("Last level of the character at which it is valid.")]
        [DefaultValue(typeof(byte), "20")]
        public byte MaximumLevel
        {
            get
            {
                return _MaximumLevel;
            }
            set
            {
                _MaximumLevel = value;
            }
        }

        #endregion
    }
}
