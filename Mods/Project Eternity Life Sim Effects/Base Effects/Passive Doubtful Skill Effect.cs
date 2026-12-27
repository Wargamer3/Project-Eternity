using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the character fails to Recall Knowledge with one skill, but not critically, it still learns the true answer, with a false one it can't tell from it.
    public sealed class PassiveDoubtfulSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Doubtful Skill";

        private string _SkillPath = "Society";

        public PassiveDoubtfulSkillEffect()
            : base(Name, false)
        {
        }

        public PassiveDoubtfulSkillEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.KnowledgeTraining.ListDoubtfulSkillPath.Add(_SkillPath);
            return "Doubtful " + _SkillPath;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDoubtfulSkillEffect NewEffect = new PassiveDoubtfulSkillEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveDoubtfulSkillEffect CopyEffect = (PassiveDoubtfulSkillEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("Path of the skill, under Life Sim/Proficiencies.")]
        [DefaultValue("Society")]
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
