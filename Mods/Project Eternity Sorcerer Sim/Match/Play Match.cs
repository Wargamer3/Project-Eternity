using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Opens a board over the world for a sorcerer. The world waits under it, neither updated nor drawn, and this panel tells how the match went
    /// once the board is gone.
    /// </summary>
    public sealed class ActionPanelPlayMatch : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "PlayMatch";
        private const string BoardFolder = "Multiplayer/";
        private const string MapsPath = "Content/Sorcerer Street/Maps/";
        private const string MapExtension = ".pem";

        private readonly Sorcerer MatchSorcerer;
        private readonly string BoardPath;
        private readonly MatchRun Run;
        // Null until the notice is on screen, because reading a board takes a few seconds.
        private SorcererStreetMap Board;
        private SorcererMatchPlayer MatchPlayer;
        private bool IsNoticeShown;

        // BoardPath: relative to the folder of the boards, without its extension.
        public ActionPanelPlayMatch(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, Sorcerer MatchSorcerer, string BoardPath, MatchRun Run)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.MatchSorcerer = MatchSorcerer;
            this.BoardPath = BoardPath;
            this.Run = Run;
        }

        public static bool HasBoard(string BoardPath)
        {
            return File.Exists(ContentPaths.GetReadPath(MapsPath + BoardFolder + BoardPath + MapExtension));
        }

        public override void OnSelect()
        {
            IsNoticeShown = false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Board != null)
            {
                // The world only updates again once the board is gone.
                CloseBoard();
            }
            else if (IsNoticeShown)
            {
                OpenBoard();
            }
        }

        private void OpenBoard()
        {
            CardResources.Prepare();
            SorcererStreetBattleParams Params = SorcererStreetBattleParams.DicParams[string.Empty];
            Board = new SorcererStreetMap(BoardFolder + BoardPath, new ArcadeGameInfo(true, null), Params);
            Params.Map = Board;
            Board.CanSuspend = false;

            MapManager.Ambience.Stop();
            MapManager.RequireDrawFocus = true;
            MapManager.PushScreen(Board);

            MatchPlayer = new SorcererMatchPlayer(MatchSorcerer, Board);
            Board.AddPlayer(MatchPlayer);
            Board.Init();
            Board.TogglePreview(true);
        }

        private void CloseBoard()
        {
            MapManager.RequireDrawFocus = false;
            RemoveFromPanelList(this);
            if (!Board.IsMatchOver())
            {
                Run.Leave();
            }
            else if (Board.GetMatchWinner().TeamIndex == MatchPlayer.TeamIndex)
            {
                MatchSorcerer.RememberWonBoard(BoardPath);
                MatchSorcerer.Save();
                Run.Win();
            }
            else
            {
                Run.Lose();
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPlayMatch(Owner, MapManager, ListActionMenuChoice, MatchSorcerer, BoardPath, Run);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height), Color.Black);
            TextHelper.DrawText(g, "Preparing the match...", new Vector2(40, 40), Color.White);
            IsNoticeShown = true;
            MapManager.NextUpdateLoadsContent = Board == null;
        }
    }
}
