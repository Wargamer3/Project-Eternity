using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the creatures it affects use the skill's trained actions while untrained in it, adding their level to its checks, as a Feint with
    // phantom arms.
    public sealed class SpellUntrainedSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Untrained Skill";

        private string _SkillName = "Deception";

        public SpellUntrainedSkillEffect()
            : base(Name, false)
        {
        }

        public SpellUntrainedSkillEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.ListUntrainedSkill.Add(_SkillName);

            return "Untrained skill use";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUntrainedSkillEffect NewEffect = new SpellUntrainedSkillEffect(Params);

            NewEffect._SkillName = _SkillName;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUntrainedSkillEffect CopyEffect = (SpellUntrainedSkillEffect)Copy;

            _SkillName = CopyEffect._SkillName;
        }

        #region Properties

        [Category("Skill")]
        [Description("The skill, such as Deception.")]
        [DefaultValue("Deception")]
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
