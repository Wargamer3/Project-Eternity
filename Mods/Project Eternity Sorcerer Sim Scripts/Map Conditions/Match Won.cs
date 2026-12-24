using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Checks whether the sorcerer who set off the event ever won the match of a board.
    public class MatchWonCondition : WorldCondition
    {
        private string _Board;

        public MatchWonCondition(WorldLogic Logic)
            : base(Logic, "Match won", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Board = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Board);
        }

        public override void Load(BinaryReader BR)
        {
            _Board = BR.ReadString();
        }

        public override void Update(int Index)
        {
            Sorcerer CheckedSorcerer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            if (CheckedSorcerer != null && CheckedSorcerer.ListWonBoardPath.Contains(_Board))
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
            MatchWonCondition NewCondition = new MatchWonCondition(Logic);
            NewCondition._Board = _Board;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Match"),
        DescriptionAttribute("The board to look for, relative to Content/Sorcerer Street/Maps/Multiplayer without its extension."),
        DefaultValueAttribute("")]
        public string Board
        {
            get
            {
                return _Board;
            }
            set
            {
                _Board = value;
            }
        }

        #endregion
    }
}
