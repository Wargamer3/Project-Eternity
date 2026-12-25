using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The battle form the spell gives sets the modifier of the skill. Read at the Spell Cast or the Shapes Spell moment, once the form is given.
    public sealed class ShapedSpellFormSkillRequirement : LifeSimRequirement
    {
        private string _SkillName = "Athletics";

        public ShapedSpellFormSkillRequirement()
            : this(null)
        {
        }

        public ShapedSpellFormSkillRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Form Skill", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SkillName);
        }

        public override bool CanActivatePassive()
        {
            BattleForm Form = Params.SpellCastContext.LastingSpell.Form;
            if (Form == null)
            {
                return false;
            }

            foreach (BattleFormSkill FormSkill in Form.ListSkill)
            {
                if (FormSkill.SkillName == _SkillName)
                {
                    return true;
                }
            }

            return Form.SkillProficiency == _SkillName;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellFormSkillRequirement NewRequirement = new ShapedSpellFormSkillRequirement(Params);
            NewRequirement._SkillName = _SkillName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellFormSkillRequirement CopyRequirement = (ShapedSpellFormSkillRequirement)Copy;
            _SkillName = CopyRequirement._SkillName;
        }

        #region Properties

        [Category("Form")]
        [Description("Name of the skill, such as Athletics.")]
        [DefaultValue("Athletics")]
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
