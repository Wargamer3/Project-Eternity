using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks whether the character who set off the event gave the answer the last time they watched its scene.
    public class AnswerGivenCondition : WorldCondition
    {
        private string _Answer;

        public AnswerGivenCondition(WorldLogic Logic)
            : base(Logic, "Answer given", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Answer = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Answer);
        }

        public override void Load(BinaryReader BR)
        {
            _Answer = BR.ReadString();
        }

        public override void Update(int Index)
        {
            if (Logic.EventCharacter != null && Logic.EventCharacter.Story.ListStoryAnswer.Contains(_Answer))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        public override MapScript CopyScript()
        {
            AnswerGivenCondition NewCondition = new AnswerGivenCondition(Logic);
            NewCondition._Answer = _Answer;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Answer"),
        DescriptionAttribute("The answer to look for, among those of the scenes under Content/Scenes/Life Sim.")]
        public LogicListedName Answer
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.Answer, _Answer);
            }
            set
            {
                _Answer = value.Name;
            }
        }

        #endregion
    }
}
