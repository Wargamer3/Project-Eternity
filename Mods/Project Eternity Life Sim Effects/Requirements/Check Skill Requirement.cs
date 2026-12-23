using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature's check has its degree, valid when it is a check of one of the skills, as Deception to Feint.
    public sealed class CheckSkillRequirement : LifeSimRequirement
    {
        private string _SkillNames = "Deception";

        public CheckSkillRequirement()
            : this(null)
        {
        }

        public CheckSkillRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Skill", Params)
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
            CheckEvent RolledCheck = Params.SpellCastContext.Trigger.Check;
            if (RolledCheck.Kind != CheckEvent.CheckKinds.Skill)
            {
                return false;
            }

            return Array.IndexOf(_SkillNames.Split('|', StringSplitOptions.TrimEntries), RolledCheck.SkillName) >= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckSkillRequirement NewRequirement = new CheckSkillRequirement(Params);
            NewRequirement._SkillNames = _SkillNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckSkillRequirement CopyRequirement = (CheckSkillRequirement)Copy;
            _SkillNames = CopyRequirement._SkillNames;
        }

        #region Properties

        [Category("Check")]
        [Description("The names of the skills, separated by |.")]
        [DefaultValue("Deception")]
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
