using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next check of the action's user with a skill isn't rolled: it takes 10 and its proficiency bonus, as with Assurance.
    public sealed class SpellAssuresCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Assures Check";

        private string _SkillPath = "";

        public SpellAssuresCheckEffect()
            : base(Name, false)
        {
        }

        public SpellAssuresCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new AssuredCheckFollowUp(_SkillPath));
            return "Sure of the next " + _SkillPath + " check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAssuresCheckEffect NewEffect = new SpellAssuresCheckEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAssuresCheckEffect CopyEffect = (SpellAssuresCheckEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
        }

        #region Properties

        [Category("Check")]
        [Description("Path of the skill, under Life Sim/Proficiencies, as Occultism.")]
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

        #endregion
    }
}
