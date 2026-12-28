using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a check with a skill the creature that made it has at least this rank in.
    public sealed class CheckSkillRankRequirement : LifeSimRequirement
    {
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Trained;
        private bool _Excluded = false;

        public CheckSkillRankRequirement()
            : this(null)
        {
        }

        public CheckSkillRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Skill Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_MinimumRank);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            CheckEvent RolledCheck = Params.SpellCastContext.Trigger.Check;
            if (RolledCheck.Kind != CheckEvent.CheckKinds.Skill)
            {
                return false;
            }

            return (RolledCheck.Creature.Combat.GetSkillRank(RolledCheck.SkillName) >= _MinimumRank) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckSkillRankRequirement NewRequirement = new CheckSkillRankRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckSkillRankRequirement CopyRequirement = (CheckSkillRankRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Effects")]
        [Description("The lowest rank.")]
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

        [Category("Effects")]
        [Description("True for a lower rank instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
