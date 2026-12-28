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
        // A finished match gives this many blank cards, and a won one these too.
        private const int BlankCardsForMatch = 1;
        private const int BlankCardsForVictory = 2;

        private readonly Sorcerer MatchSorcerer;
        private readonly MatchSetup Setup;
        private readonly MatchRun Run;
        // Null for a board that doesn't stand anywhere in this world: its match has its own scenery.
        private BoardPlace Place;
        // Null until a board that stands in the world is on screen.
        private ClearedBoard Cleared;
        // Null until the board is on screen.
        private ReadyMatch PlayedMatch;
        private bool IsNoticeShown;
        private bool IsMatchCounted;

        public ActionPanelPlayMatch(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, Sorcerer MatchSorcerer, MatchSetup Setup, MatchRun Run)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.MatchSorcerer = MatchSorcerer;
            this.Setup = Setup;
            this.Run = Run;
        }

        public override void OnSelect()
        {
            IsNoticeShown = false;
            IniFile IniPlaces = BoardPlace.ReadPlaces(WorldStream.Slot.Folder);
            if (IniPlaces.ReadAllKeys().Contains(Setup.BoardPath))
            {
                Place = new BoardPlace(IniPlaces, Setup.BoardPath);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            // The world only updates again once the board is gone, then once the player saw what their favorite creatures got.
            if (IsMatchCounted)
            {
                // The key that closed the last screen would interact with something in the world in the same frame.
                if (!ActiveInputManager.InputConfirmPressed())
                {
                    EndRun();
                }
            }
            else if (PlayedMatch != null)
            {
                CountMatch();
            }
            else if (MatchSorcerer.HasReadyMatch(Setup) || IsNoticeShown)
            {
                OpenBoard();
            }
        }

        private void OpenBoard()
        {
            PlayedMatch = MatchSorcerer.TakeReadyMatch(Setup);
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
            // The leaves or the snow of the place the board was made for would fall in another season.
            foreach (TimePeriod BoardPeriod in Board.MapEnvironment.GetFullZone().ListTimePeriod)
            {
                BoardPeriod.SetWeather(TimePeriod.WeatherTypes.Regular, BoardPeriod.VisibilityType);
            }

            Board.ListBackground.Add(new WorldBackdrop(MapManager, Owner, Board, Place));
            Cleared = new ClearedBoard(MapManager, Place, Board.MapSize);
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

        private void CountMatch()
        {
            IsMatchCounted = true;
            MapManager.RequireDrawFocus = false;
            if (Cleared != null)
            {
                Cleared.ShowEveryone();
            }

            if (!PlayedMatch.Board.IsMatchOver())
            {
                return;
            }

            MatchSorcerer.BlankCardCount += BlankCardsForMatch;
            bool IsDuel = Setup.OpponentPath.Length > 0;
            if (IsWon())
            {
                MatchSorcerer.BlankCardCount += BlankCardsForVictory;
                if (!IsDuel && !MatchSorcerer.ListWonBoardPath.Contains(Setup.BoardPath))
                {
                    MatchSorcerer.GainRankPoints(CepterRank.ChampionPoints);
                }

                MatchSorcerer.RememberWonBoard(Setup.BoardPath);
            }

            MatchSorcerer.GainExperience(Experience.GetMatchEXP(IsDuel, IsWon()));

            List<FavoriteGain> ListGain = PlayedMatch.Favorites.GetGains(PlayedMatch.Board, PlayedMatch.MatchPlayer);
            foreach (FavoriteGain GivenGain in ListGain)
            {
                GivenGain.Give();
            }

            MatchSorcerer.RestFavorites();
            MatchSorcerer.Save();
            if (ListGain.Count > 0)
            {
                MapManager.PushScreen(new FavoriteGainScreen(ListGain, Owner));
            }
        }

        private bool IsWon()
        {
            return PlayedMatch.Board.GetMatchWinner().TeamIndex == PlayedMatch.MatchPlayer.TeamIndex;
        }

        private void EndRun()
        {
            RemoveFromPanelList(this);
            if (!PlayedMatch.Board.IsMatchOver())
            {
                Run.Leave();
            }
            else if (IsWon())
            {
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
            return new ActionPanelPlayMatch(Owner, MapManager, ListActionMenuChoice, MatchSorcerer, Setup, Run);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            // Under this panel, the world is seen from its cursor, wherever that is.
            if (Place == null || IsMatchCounted)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height), Color.Black);
            }

            if (PlayedMatch == null && !MatchSorcerer.HasReadyMatch(Setup))
            {
                // Preparing a match takes a few seconds.
                TextHelper.DrawText(g, "Preparing the match...", new Vector2(40, 40), Color.White);
                IsNoticeShown = true;
                MapManager.NextUpdateLoadsContent = true;
            }
        }
    }
}
