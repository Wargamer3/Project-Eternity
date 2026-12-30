using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character may already know what others ask around for: it can check at once, against a higher DC, once a day for each subject.
    public sealed class PassiveTownKnowledgeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Town Knowledge";

        private string _SkillPath = "Society";
        private int _AddedDifficulty = 10;

        public PassiveTownKnowledgeEffect()
            : base(Name, false)
        {
        }

        public PassiveTownKnowledgeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillPath = BR.ReadString();
            _AddedDifficulty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillPath);
            BW.Write(_AddedDifficulty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.SetTownKnowledge(_SkillPath, _AddedDifficulty);
            return "Knows the town";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTownKnowledgeEffect NewEffect = new PassiveTownKnowledgeEffect(Params);
            NewEffect._SkillPath = _SkillPath;
            NewEffect._AddedDifficulty = _AddedDifficulty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTownKnowledgeEffect CopyEffect = (PassiveTownKnowledgeEffect)Copy;
            _SkillPath = CopyEffect._SkillPath;
            _AddedDifficulty = CopyEffect._AddedDifficulty;
        }

        #region Properties

        [Category("Information")]
        [Description("The skill of the check.")]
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

        [Category("Information")]
        [Description("What is added to the DC of the subject.")]
        [DefaultValue(10)]
        public int AddedDifficulty
        {
            get
            {
                return _AddedDifficulty;
            }

            set
            {
                _AddedDifficulty = value;
            }
        }

        #endregion
    }
}
