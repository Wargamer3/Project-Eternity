using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the character recalls with its Lores is never wrong, and its critical successes tell it more.
    public sealed class PassiveLoreInsightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Lore Insight";

        private bool _AvoidsMistakes = true;
        private int _AddedQuestions = 1;
        private Proficiency.ProficiencyRanks _QuestionRank = Proficiency.ProficiencyRanks.Master;

        public PassiveLoreInsightEffect()
            : base(Name, false)
        {
        }

        public PassiveLoreInsightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AvoidsMistakes = BR.ReadBoolean();
            _AddedQuestions = BR.ReadInt32();
            _QuestionRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AvoidsMistakes);
            BW.Write(_AddedQuestions);
            BW.Write((byte)_QuestionRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            KnowledgeTraining Training = Params.BattleContext.Self.Combat.KnowledgeTraining;
            Training.AvoidsLoreMistakes = Training.AvoidsLoreMistakes || _AvoidsMistakes;
            Training.LoreQuestions = _AddedQuestions;
            Training.LoreQuestionRank = _QuestionRank;
            return "Never wrong about its Lores";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLoreInsightEffect NewEffect = new PassiveLoreInsightEffect(Params);
            NewEffect._AvoidsMistakes = _AvoidsMistakes;
            NewEffect._AddedQuestions = _AddedQuestions;
            NewEffect._QuestionRank = _QuestionRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLoreInsightEffect CopyEffect = (PassiveLoreInsightEffect)Copy;
            _AvoidsMistakes = CopyEffect._AvoidsMistakes;
            _AddedQuestions = CopyEffect._AddedQuestions;
            _QuestionRank = CopyEffect._QuestionRank;
        }

        #region Properties

        [Category("Lore")]
        [Description("A critical failure to Recall Knowledge with a Lore is only a failure.")]
        [DefaultValue(true)]
        public bool AvoidsMistakes
        {
            get
            {
                return _AvoidsMistakes;
            }

            set
            {
                _AvoidsMistakes = value;
            }
        }

        [Category("Lore")]
        [Description("The questions a critical success with a Lore gives beyond the usual one. 0 for none.")]
        [DefaultValue(1)]
        public int AddedQuestions
        {
            get
            {
                return _AddedQuestions;
            }

            set
            {
                _AddedQuestions = value;
            }
        }

        [Category("Lore")]
        [Description("The rank in the Lore those questions need.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Master)]
        public Proficiency.ProficiencyRanks QuestionRank
        {
            get
            {
                return _QuestionRank;
            }

            set
            {
                _QuestionRank = value;
            }
        }

        #endregion
    }
}
