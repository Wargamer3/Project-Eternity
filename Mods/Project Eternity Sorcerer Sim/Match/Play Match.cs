using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Opens a board over the world for a sorcerer. The world waits under it, not updated, and this panel tells how the match went once the board is gone.
    /// </summary>
    public sealed class ActionPanelPlayMatch : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "PlayMatch";
        private const string SceneryPropName = "3D model";

        private readonly Sorcerer MatchSorcerer;
        private readonly string BoardPath;
        private readonly MatchRun Run;
        // Null for a board that doesn't stand anywhere in this world: its match has its own scenery.
        private BoardPlace Place;
        // Null until the board is on screen.
        private ReadyMatch PlayedMatch;
        private bool IsNoticeShown;

        // BoardPath: relative to the folder of the boards, without its extension.
        public ActionPanelPlayMatch(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, Sorcerer MatchSorcerer, string BoardPath, MatchRun Run)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.MatchSorcerer = MatchSorcerer;
            this.BoardPath = BoardPath;
            this.Run = Run;
        }

        public override void OnSelect()
        {
            IsNoticeShown = false;
            IniFile IniPlaces = BoardPlace.ReadPlaces(WorldStream.Slot.Folder);
            if (IniPlaces.ReadAllKeys().Contains(BoardPath))
            {
                Place = new BoardPlace(IniPlaces, BoardPath);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (PlayedMatch != null)
            {
                // The world only updates again once the board is gone.
                CloseBoard();
            }
            else if (MatchSorcerer.HasReadyMatch(BoardPath) || IsNoticeShown)
            {
                OpenBoard();
            }
        }

        private void OpenBoard()
        {
            PlayedMatch = MatchSorcerer.TakeReadyMatch(BoardPath);
            MapManager.Ambience.Stop();
            MapManager.RequireDrawFocus = true;
            if (Place != null)
            {
                SurroundWithWorld(PlayedMatch.Board);
            }

            PlayedMatch.Start(MapManager.ListGameScreen);
        }

        // The world takes the place of the scenery that the board has on its own.
        private void SurroundWithWorld(SorcererStreetMap Board)
        {
            for (int L = 0; L < Board.LayerManager.ListLayer.Count; L++)
            {
                RemoveScenery(Board.LayerManager.ListLayer[L].ListProp);
            }

            Board.ListBackground.Clear();
            Board.ListBackground.Add(new WorldBackdrop(MapManager, Owner, Board, Place));
        }

        private static void RemoveScenery(List<InteractiveProp> ListProp)
        {
            for (int P = ListProp.Count - 1; P >= 0; P--)
            {
                if (ListProp[P].PropName == SceneryPropName)
                {
                    ListProp[P].Unload();
                    ListProp.RemoveAt(P);
                }
            }
        }

        private void CloseBoard()
        {
            SorcererStreetMap Board = PlayedMatch.Board;
            MapManager.RequireDrawFocus = false;
            RemoveFromPanelList(this);
            if (!Board.IsMatchOver())
            {
                Run.Leave();
            }
            else if (Board.GetMatchWinner().TeamIndex == PlayedMatch.MatchPlayer.TeamIndex)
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
            if (Place == null)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height), Color.Black);
            }

            if (PlayedMatch == null && !MatchSorcerer.HasReadyMatch(BoardPath))
            {
                // Preparing a match takes a few seconds.
                TextHelper.DrawText(g, "Preparing the match...", new Vector2(40, 40), Color.White);
                IsNoticeShown = true;
                MapManager.NextUpdateLoadsContent = true;
            }
        }
    }
}
