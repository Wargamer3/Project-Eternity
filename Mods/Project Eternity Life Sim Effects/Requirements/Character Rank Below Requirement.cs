using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character is less trained than a rank, for what a better one replaces.
    public sealed class CharacterRankBelowRequirement : LifeSimRequirement
    {
        private string _ProficiencyPath = "";
        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Master;

        public CharacterRankBelowRequirement()
            : this(null)
        {
        }

        public CharacterRankBelowRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Rank Below", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ProficiencyPath = BR.ReadString();
            _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ProficiencyPath);
            BW.Write((byte)_Rank);
        }

        public override bool CanActivatePassive()
        {
            ProficiencyLink Training;
            return !Params.BattleContext.Self.DicProficiencyLevelByName.TryGetValue(_ProficiencyPath, out Training) || Training.ProficiencyRank < _Rank;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterRankBelowRequirement NewRequirement = new CharacterRankBelowRequirement(Params);
            NewRequirement._ProficiencyPath = _ProficiencyPath;
            NewRequirement._Rank = _Rank;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterRankBelowRequirement CopyRequirement = (CharacterRankBelowRequirement)Copy;
            _ProficiencyPath = CopyRequirement._ProficiencyPath;
            _Rank = CopyRequirement._Rank;
        }

        #region Properties

        [Category("Proficiency")]
        [Description("The skill or other proficiency, as Acrobatics.")]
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

        [Category("Proficiency")]
        [Description("The rank it doesn't reach.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Master)]
        public Proficiency.ProficiencyRanks Rank
        {
            get
            {
                return _Rank;
            }

            set
            {
                _Rank = value;
            }
        }

        #endregion
    }
}
