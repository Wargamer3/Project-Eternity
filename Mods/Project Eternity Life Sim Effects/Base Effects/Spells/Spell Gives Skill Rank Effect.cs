using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects have at least this rank in a skill or a Lore while the spell lasts, even untrained. Added at the Spell Cast moment.
    public sealed class SpellGivesSkillRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Skill Rank";

        private string _SkillPath = "Thievery";
        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;
        private bool _FollowsSpellcasting = false;

        public SpellGivesSkillRankEffect()
            : base(Name, false)
        {
        }

        public SpellGivesSkillRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _FollowsSpellcasting = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write((byte)_Rank);
            BW.Write(_FollowsSpellcasting);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            Proficiency.ProficiencyRanks GivenRank = _Rank;
            if (_FollowsSpellcasting)
            {
                GivenRank = LastingSpell.SpellUser.Combat.GetSkillRank("Spell DC");
            }

            LastingSpell.DicGivenRankBySkillPath[_SkillPath] = GivenRank;
            return _SkillPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivesSkillRankEffect NewEffect = new SpellGivesSkillRankEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._Rank = _Rank;
            NewEffect._FollowsSpellcasting = _FollowsSpellcasting;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivesSkillRankEffect CopyEffect = (SpellGivesSkillRankEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _Rank = CopyEffect._Rank;
            _FollowsSpellcasting = CopyEffect._FollowsSpellcasting;
        }

        #region Properties

        [Category("Effects")]
        [Description("The skill or the Lore, under Life Sim/Proficiencies, as Thievery or Dragon Lore.")]
        [DefaultValue("Thievery")]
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

        [Category("Effects")]
        [Description("The rank it gives.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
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

        [Category("Effects")]
        [Description("True to give the rank the spell user has in casting this spell instead.")]
        [DefaultValue(false)]
        public bool FollowsSpellcasting
        {
            get
            {
                return _FollowsSpellcasting;
            }

            set
            {
                _FollowsSpellcasting = value;
            }
        }

        #endregion
    }
}
