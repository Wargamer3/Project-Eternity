using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class StoryAnswerCondition : BattleCondition
    {
        private const int TrueOutput = 0;
        private const int FalseOutput = 1;

        private readonly SorcererStreetMap StoryMap;

        private string _AnswerName;

        public StoryAnswerCondition(SorcererStreetMap Map)
            : base(Map, 140, 70, "Story Answer", new string[] { "Check Condition" }, new string[] { "Condition is true", "Condition is false" })
        {
            StoryMap = Map;

            _AnswerName = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_AnswerName);
        }

        public override void Load(BinaryReader BR)
        {
            _AnswerName = BR.ReadString();
        }

        public override void Update(int Index)
        {
            if (StoryMap.GetStoryPlayer().Inventory.ListStoryAnswer.Contains(_AnswerName))
            {
                StoryMap.ExecuteFollowingScripts(this, TrueOutput);
            }
            else
            {
                StoryMap.ExecuteFollowingScripts(this, FalseOutput);
            }
        }

        public override MapScript CopyScript()
        {
            return new StoryAnswerCondition(StoryMap);
        }

        #region Properties

        [Category("Campaign")]
        [Description("Name of a scene answer. The condition is true once the story player has given it, in this chapter or an earlier one.")]
        [DefaultValue("")]
        public string AnswerName
        {
            get
            {
                return _AnswerName;
            }
            set
            {
                _AnswerName = value;
            }
        }

        #endregion
    }
}
