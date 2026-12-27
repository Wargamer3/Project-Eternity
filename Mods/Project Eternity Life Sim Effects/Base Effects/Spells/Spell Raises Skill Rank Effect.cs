using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, those it affects have one more rank in a skill, as if they remembered a life when they knew it better.
    public sealed class SpellRaisesSkillRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Skill Rank";

        private string _SkillPath = "";
        private Proficiency.ProficiencyRanks _MaximumRank = Proficiency.ProficiencyRanks.Master;

        public SpellRaisesSkillRankEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesSkillRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _MaximumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write((byte)_MaximumRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.RaisedSkillPath = _SkillPath;
            LastingSpell.RaisedSkillMaximumRank = _MaximumRank;
            return "One more rank in " + _SkillPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesSkillRankEffect NewEffect = new SpellRaisesSkillRankEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._MaximumRank = _MaximumRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesSkillRankEffect CopyEffect = (SpellRaisesSkillRankEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _MaximumRank = CopyEffect._MaximumRank;
        }

        #region Properties

        [Category("Skill")]
        [Description("Path of the skill, under Life Sim/Proficiencies, as Athletics.")]
        [DefaultValue("")]
        public string SkillPath
        {
            get
            {
                return _SkillPath;
            }

            set
            {
                _SkillPath = value;
            }
        }

        [Category("Skill")]
        [Description("The best rank it gives.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Master)]
        public Proficiency.ProficiencyRanks MaximumRank
        {
            get
            {
                return _MaximumRank;
            }

            set
            {
                _MaximumRank = value;
            }
        }

        #endregion
    }
}
