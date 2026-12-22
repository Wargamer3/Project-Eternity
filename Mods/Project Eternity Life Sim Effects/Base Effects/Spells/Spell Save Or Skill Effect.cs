using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature can attempt a skill check against the spell's DC instead of its save, as Acrobatics to keep its balance on grease: it uses the higher modifier.
    public sealed class SpellSaveOrSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Or Skill";

        private string _SkillName = "Acrobatics";

        public SpellSaveOrSkillEffect()
            : base(Name, false)
        {
        }

        public SpellSaveOrSkillEffect(LifeSimCharacterParams Params)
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

            return "Save or skill check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSaveOrSkillEffect NewEffect = new SpellSaveOrSkillEffect(Params);

            NewEffect._SkillName = _SkillName;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSaveOrSkillEffect CopyEffect = (SpellSaveOrSkillEffect)Copy;

            _SkillName = CopyEffect._SkillName;
        }

        #region Properties

        [Category("Save")]
        [Description("The skill: Acrobatics, Athletics, Performance or Stealth.")]
        [DefaultValue("Acrobatics")]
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
