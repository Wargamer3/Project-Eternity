using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has a proficiency at a rank or better.
    public sealed class CharacterProficiencyRankRequirement : LifeSimRequirement
    {
        private string _ProficiencyPath = "";
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Trained;

        public CharacterProficiencyRankRequirement()
            : this(null)
        {
        }

        public CharacterProficiencyRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Proficiency Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ProficiencyPath = BR.ReadString();
            _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ProficiencyPath);
            BW.Write((byte)_MinimumRank);
        }

        public override bool CanActivatePassive()
        {
            ProficiencyLink RequiredProficiency;

            return Params.BattleContext.Self.DicProficiencyLevelByName.TryGetValue(_ProficiencyPath, out RequiredProficiency) && RequiredProficiency.ProficiencyRank >= _MinimumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterProficiencyRankRequirement NewRequirement = new CharacterProficiencyRankRequirement(Params);

            NewRequirement._ProficiencyPath = _ProficiencyPath;
            NewRequirement._MinimumRank = _MinimumRank;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterProficiencyRankRequirement CopyRequirement = (CharacterProficiencyRankRequirement)Copy;

            _ProficiencyPath = CopyRequirement._ProficiencyPath;
            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Character")]
        [Description("Path of the proficiency the character must have.")]
        [DefaultValue("")]
        public string ProficiencyPath
        {
            get
            {
                return _ProficiencyPath;
            }
            set
            {
                _ProficiencyPath = value;
            }
        }

        [Category("Character")]
        [Description("Lowest rank of the proficiency at which the requirement is valid.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
        public Proficiency.ProficiencyRanks MinimumRank
        {
            get
            {
                return _MinimumRank;
            }
            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
