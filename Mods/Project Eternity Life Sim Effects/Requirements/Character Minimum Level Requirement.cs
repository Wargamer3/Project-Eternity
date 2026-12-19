using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid from a level of the character.
    public sealed class CharacterMinimumLevelRequirement : LifeSimRequirement
    {
        private byte _MinimumLevel = 1;

        public CharacterMinimumLevelRequirement()
            : this(null)
        {
        }

        public CharacterMinimumLevelRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Minimum Level", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumLevel = BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumLevel);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Level >= _MinimumLevel;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterMinimumLevelRequirement NewRequirement = new CharacterMinimumLevelRequirement(Params);

            NewRequirement._MinimumLevel = _MinimumLevel;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterMinimumLevelRequirement CopyRequirement = (CharacterMinimumLevelRequirement)Copy;

            _MinimumLevel = CopyRequirement._MinimumLevel;
        }

        #region Properties

        [Category("Character")]
        [Description("First level of the character at which the requirement is valid.")]
        [DefaultValue(typeof(byte), "1")]
        public byte MinimumLevel
        {
            get
            {
                return _MinimumLevel;
            }
            set
            {
                _MinimumLevel = value;
            }
        }

        #endregion
    }
}
