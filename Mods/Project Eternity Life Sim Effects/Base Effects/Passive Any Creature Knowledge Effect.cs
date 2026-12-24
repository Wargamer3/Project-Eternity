using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can recall what it knows about any creature with one of its skills, whatever the kind of the creature.
    public sealed class PassiveAnyCreatureKnowledgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Any Creature Knowledge";

        private string _SkillPath = "";

        public PassiveAnyCreatureKnowledgeEffect()
            : base(Name, false)
        {
        }

        public PassiveAnyCreatureKnowledgeEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.ListAnyCreatureKnowledgeSkillPath.Add(_SkillPath);
            return _SkillPath + " tells about any creature";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAnyCreatureKnowledgeEffect NewEffect = new PassiveAnyCreatureKnowledgeEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAnyCreatureKnowledgeEffect CopyEffect = (PassiveAnyCreatureKnowledgeEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("Path of the skill under Life Sim/Proficiencies, without the extension.")]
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
