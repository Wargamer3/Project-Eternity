using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature attempts a check with the skill against the spell's DC in place of its save, as Performance to answer a challenge.
    public sealed class SpellSaveIsSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Is Skill";

        private string _SkillName = "Performance";

        public SpellSaveIsSkillEffect()
            : base(Name, false)
        {
        }

        public SpellSaveIsSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.AlternativeSaveSkill = _SkillName;
            Params.SpellCastContext.Outcome.ReplacesSaveWithSkill = true;

            return "Skill check in place of the save";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSaveIsSkillEffect NewEffect = new SpellSaveIsSkillEffect(Params);
            NewEffect._SkillName = _SkillName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSaveIsSkillEffect CopyEffect = (SpellSaveIsSkillEffect)Copy;
            _SkillName = CopyEffect._SkillName;
        }

        #region Properties

        [Category("Save")]
        [Description("The skill, such as Performance or Arcana.")]
        [DefaultValue("Performance")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        #endregion
    }
}
