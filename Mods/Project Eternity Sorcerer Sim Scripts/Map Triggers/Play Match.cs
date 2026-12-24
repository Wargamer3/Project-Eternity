using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Seats the sorcerer who set off the event at a board, over the world. The opponents come with the board. Continues through Won, Lost, or Left when the
    // player gave the match up, for the same character. Continues through Refused when nobody can sit down, such as with a book that isn't complete.
    public class PlayMatchTrigger : WorldTrigger
    {
        private const int RefusedOutput = 3;

        private string _Board;

        public PlayMatchTrigger(WorldLogic Logic)
            : base(Logic, "Play match", new string[] { "Run" }, new string[] { "Won", "Lost", "Left", "Refused" })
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
            Sorcerer MatchSorcerer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            PlayerOverseer MatchPlayer = GetFreePlayer();
            if (MatchSorcerer == null || MatchPlayer == null)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No sorcerer of a player set this off, or the player is in a menu.");
                return;
            }

            int BookCardCount = MatchSorcerer.Book.GetCardCount();
            if (BookCardCount != CardBook.PlayableCardCount)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "The book has " + BookCardCount + " cards, a match needs " + CardBook.PlayableCardCount + ".");
                return;
            }

            if (!ActionPanelPlayMatch.HasBoard(_Board))
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "The board " + _Board + " does not exist.");
                return;
            }

            LogicMatchRun Run = new LogicMatchRun(Logic, this);
            MatchPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelPlayMatch(MatchPlayer, Logic.Manager, MatchPlayer.ActionHolder, MatchSorcerer, _Board, Run));
        }

        // The player who controls the character who set off the event and has no menu open, or null.
        private PlayerOverseer GetFreePlayer()
        {
            foreach (PlayerOverseer LocalPlayer in Logic.Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session.Controlled != null && LocalPlayer.Session.Controlled == Logic.EventCharacter && LocalPlayer.IsPlayingInWorld())
                {
                    return LocalPlayer;
                }
            }

            return null;
        }

        public override MapScript CopyScript()
        {
            PlayMatchTrigger NewTrigger = new PlayMatchTrigger(Logic);
            NewTrigger._Board = _Board;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Match"),
        DescriptionAttribute("The board to play, relative to Content/Sorcerer Street/Maps/Multiplayer without its extension."),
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
