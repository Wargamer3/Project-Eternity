using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of the action is against the DC of a skill of the creature that gave its user a condition, as the Athletics of one that trips it. Comes after Life Sim Spell User Check.
    public sealed class SpellCheckFoeSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Foe Skill";

        private string _ConditionName = "Prone";
        private string _Skill = "Athletics";

        public SpellCheckFoeSkillEffect()
            : base(Name, false)
        {
        }

        public SpellCheckFoeSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Skill = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Skill);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.Difficulty = new SpellCheckDifficulty(SpellCheckDifficulty.Sources.ConditionSkill, _ConditionName, 0, _Skill);
            return "Against " + _Skill;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckFoeSkillEffect NewEffect = new SpellCheckFoeSkillEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Skill = _Skill;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckFoeSkillEffect CopyEffect = (SpellCheckFoeSkillEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Skill = CopyEffect._Skill;
        }

        #region Properties

        [Category("Check")]
        [Description("The condition.")]
        [DefaultValue("Prone")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Check")]
        [Description("The skill of the creature it came from.")]
        [DefaultValue("Athletics")]
        public string Skill
        {
            get
            {
                return _Skill;
            }

            set
            {
                _Skill = value;
            }
        }

        #endregion
    }
}
