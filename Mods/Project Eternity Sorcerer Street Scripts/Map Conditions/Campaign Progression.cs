using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CampaignProgressionCondition : BattleCondition
    {
        private const int TrueOutput = 0;
        private const int FalseOutput = 1;

        private readonly SorcererStreetMap CampaignMap;

        private string[] _ArrayChapterPath;
        private Operators.LogicOperators _LogicOperator;
        private int _CompletedChapterCount;

        public CampaignProgressionCondition(SorcererStreetMap Map)
            : base(Map, 140, 70, "Campaign Progression", new string[] { "Check Condition" }, new string[] { "Condition is true", "Condition is false" })
        {
            CampaignMap = Map;

            _ArrayChapterPath = Array.Empty<string>();
            _LogicOperator = Operators.LogicOperators.Equal;
            _CompletedChapterCount = 1;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_ArrayChapterPath.Length);
            foreach (string ChapterPath in _ArrayChapterPath)
            {
                BW.Write(ChapterPath);
            }

            BW.Write((byte)_LogicOperator);
            BW.Write(_CompletedChapterCount);
        }

        public override void Load(BinaryReader BR)
        {
            _ArrayChapterPath = new string[BR.ReadInt32()];
            for (int C = 0; C < _ArrayChapterPath.Length; ++C)
            {
                _ArrayChapterPath[C] = BR.ReadString();
            }

            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _CompletedChapterCount = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            if (Operators.CompareValue(_LogicOperator, GetCompletedChapterCount(), _CompletedChapterCount))
            {
                CampaignMap.ExecuteFollowingScripts(this, TrueOutput);
            }
            else
            {
                CampaignMap.ExecuteFollowingScripts(this, FalseOutput);
            }
        }

        private int GetCompletedChapterCount()
        {
            int CompletedChapterCount = 0;
            foreach (string ChapterPath in _ArrayChapterPath)
            {
                if (IsChapterCompleted(ChapterPath))
                {
                    ++CompletedChapterCount;
                }
            }

            return CompletedChapterCount;
        }

        private bool IsChapterCompleted(string ChapterPath)
        {
            foreach (CampaignRecord CompletedChapter in CampaignMap.GetStoryPlayer().Records.DicCampaignLevelInformation.Values)
            {
                if (CompletedChapter.Name == ChapterPath)
                {
                    return true;
                }
            }

            return false;
        }

        public override MapScript CopyScript()
        {
            return new CampaignProgressionCondition(CampaignMap);
        }

        #region Properties

        [DisplayName("Chapters")]
        [Category("Campaign")]
        [Description("Chapters to count, as the paths of their maps under Maps without extension, for example Multiplayer/Campaign/Chapter 06.")]
        public string[] ArrayChapterPath
        {
            get
            {
                return _ArrayChapterPath;
            }
            set
            {
                _ArrayChapterPath = value;
            }
        }

        [TypeConverter(typeof(LogicOperatorConverter))]
        [Category("Campaign")]
        [Description("How the number of these chapters the story player has won compares with Completed Chapter Count.")]
        [DefaultValue(Operators.LogicOperators.Equal)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Campaign")]
        [Description("Number of the chapters above the story player must have won, compared with Logic Operator.")]
        [DefaultValue(1)]
        public int CompletedChapterCount
        {
            get
            {
                return _CompletedChapterCount;
            }
            set
            {
                _CompletedChapterCount = value;
            }
        }

        #endregion
    }
}
