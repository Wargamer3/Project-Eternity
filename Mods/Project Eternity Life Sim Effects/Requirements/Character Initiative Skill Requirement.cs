using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character rolls one of these skills for initiative in this fight, as one that sneaks up on its foes.
    public sealed class CharacterInitiativeSkillRequirement : LifeSimRequirement
    {
        private string _SkillNames = "Stealth";

        public CharacterInitiativeSkillRequirement()
            : this(null)
        {
        }

        public CharacterInitiativeSkillRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Initiative Skill", Params)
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
            foreach (string SkillName in _SkillNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (SkillName == Params.BattleContext.Self.Combat.InitiativeSkill)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterInitiativeSkillRequirement NewRequirement = new CharacterInitiativeSkillRequirement(Params);
            NewRequirement._SkillNames = _SkillNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterInitiativeSkillRequirement CopyRequirement = (CharacterInitiativeSkillRequirement)Copy;
            _SkillNames = CopyRequirement._SkillNames;
        }

        #region Properties

        [Category("Initiative")]
        [Description("The names of the skills, separated by |, such as Stealth.")]
        [DefaultValue("Stealth")]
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
