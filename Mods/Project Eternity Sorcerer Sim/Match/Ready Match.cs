using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A match with its board loaded and everyone seated, which waits for the sorcerer to come and play it. Nothing of it was seen or heard yet.
    /// </summary>
    public sealed class ReadyMatch
    {
        private const string BoardsPath = "Content/Sorcerer Sim/Boards/";
        // A map of Sorcerer Street looks for its file from the folder of the maps of that game. The boards of this one stay in its own content.
        private const string BoardsPathFromMaps = "../../Sorcerer Sim/Boards/";
        private const string MapExtension = ".pem";

        public readonly MatchSetup Setup;
        public readonly SorcererStreetMap Board;
        public readonly SorcererMatchPlayer MatchPlayer;
        public readonly MatchFavorites Favorites;
        private readonly SorcererStreetBattleParams Params;

        public ReadyMatch(MatchSetup Setup, Sorcerer MatchSorcerer)
        {
            this.Setup = Setup;
            Favorites = new MatchFavorites(MatchSorcerer);
            CardResources.Prepare();
            Params = SorcererStreetBattleParams.DicParams[string.Empty];
            Board = new SorcererStreetMap(BoardsPathFromMaps + Setup.BoardPath, new SorcererSimGameInfo(this), Params);
            Params.Map = Board;
            Board.CanSuspend = false;
            Board.Load();
            MatchPlayer = new SorcererMatchPlayer(MatchSorcerer, Board);
            Board.AddPlayer(MatchPlayer);
            if (Setup.OpponentPath.Length > 0)
            {
                Board.AddPlayer(OpponentBook.CreatePlayer(Setup.OpponentPath, Board));
            }

            // The first turn begins without its music and its voice: Start plays them.
            SorcererStreetAudio.Unload(Board);
            Board.Init();
            Board.TogglePreview(true);
            SorcererStreetAudio.Load(Board);
        }

        public static bool HasBoard(string BoardPath)
        {
            return File.Exists(ContentPaths.GetReadPath(BoardsPath + BoardPath + MapExtension));
        }

        // Adds cards to the collection the results of the match show and give back.
        public void AddToCollection(CardPile AddedPile)
        {
            foreach (CardInfo AddedCard in AddedPile.CreateMatchBook(string.Empty, Board.Content).ListCard)
            {
                MatchPlayer.Inventory.GlobalBook.AddCopies(AddedCard.Card, AddedCard.QuantityOwned);
            }
        }

        // Deals again from the book the sorcerer has now. The visuals of its spells load here, not in the middle of the match.
        public void ChangeBook()
        {
            MatchPlayer.TakeBook();
            Board.SpellVisuals.Preload(MatchPlayer);
        }

        // Puts the match on screen.
        public void Start(List<GameScreen> ListGameScreen)
        {
            Params.Map = Board;
            Board.MatchStartTime = DateTime.Now;
            Board.ListGameScreen = ListGameScreen;
            ListGameScreen.Insert(0, Board);
            SorcererStreetAudio.PlayBoardMusic(Board);
            SorcererStreetAudio.PlayTurnStart(Board);
        }

        // For a match that nobody will play. A match on screen is unloaded with its screen.
        public void Unload()
        {
            Board.Unload();
        }
    }
}
