using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the check of the action's user is rolled with one of the skills, as Nature to Treat Wounds.
    public sealed class SpellCheckSkillRequirement : LifeSimRequirement
    {
        private string _SkillNames = "Nature";

        public SpellCheckSkillRequirement()
            : this(null)
        {
        }

        public SpellCheckSkillRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Check Skill", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SkillNames);
        }

        public override bool CanActivatePassive()
        {
            SpellUserCheck UserCheck = Params.SpellCastContext.Outcome.UserCheck;
            if (UserCheck == null)
            {
                return false;
            }

            foreach (string SkillName in _SkillNames.Split('|'))
            {
                if (UserCheck.GetRolledSkill() == SkillName.Trim())
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCheckSkillRequirement NewRequirement = new SpellCheckSkillRequirement(Params);
            NewRequirement._SkillNames = _SkillNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCheckSkillRequirement CopyRequirement = (SpellCheckSkillRequirement)Copy;
            _SkillNames = CopyRequirement._SkillNames;
        }

        #region Properties

        [Category("Check")]
        [Description("The skills, separated by |.")]
        [DefaultValue("Nature")]
        public string SkillNames
        {
            get
            {
                return _SkillNames;
            }

            set
            {
                _SkillNames = value;
            }
        }

        #endregion
    }
}
