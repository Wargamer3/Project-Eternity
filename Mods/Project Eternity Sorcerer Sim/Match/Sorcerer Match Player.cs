using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The player who sits at a board for a sorcerer. The results of the match give their cards, experience and money to it,
    /// and what it saves is the sorcerer, never a profile of the lobby.
    /// </summary>
    public sealed class SorcererMatchPlayer : Player
    {
        private const int HumanTeamIndex = 0;

        private readonly Sorcerer MatchSorcerer;
        private readonly SorcererStreetMap Board;

        public SorcererMatchPlayer(Sorcerer MatchSorcerer, SorcererStreetMap Board)
            : base(string.Empty, MatchSorcerer.Name, PlayerTypes.Player, false, HumanTeamIndex, true, Color.Blue)
        {
            this.MatchSorcerer = MatchSorcerer;
            this.Board = Board;
            SorcererStreetBattleParams Params = Board.SorcererStreetParams;
            Inventory.Character = new PlayerCharacterInfo(new PlayerCharacter(MatchSorcerer.PiecePath, Board.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            TakeBelongings();
            TakeBook();
        }

        // The match gives them back when it ends, with what it added.
        public void TakeBelongings()
        {
            Level = MatchSorcerer.Level;
            EXP = MatchSorcerer.EXP;
            Records.CurrentMoney = MatchSorcerer.Money;
            Inventory.GlobalBook = MatchSorcerer.Collection.CreateMatchBook("Collection", Board.Content);
        }

        // Shuffles the book of the sorcerer. A hand that was already dealt is dealt again from it.
        public void TakeBook()
        {
            SorcererStreetBattleParams Params = Board.SorcererStreetParams;
            Inventory.UseBook(MatchSorcerer.Book.CreateMatchBook("Book", Board.Content));
            FillDeck(Params, Board.Content);
            foreach (FavoriteCreature BookFavorite in MatchSorcerer.GetBookFavorites())
            {
                ListCardInDeck.Add(new FavoriteCreatureCard(BookFavorite, Board.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            }

            Refill(Params);
            int HandCardCount = ListCardInHand.Count;
            ListCardInHand.Clear();
            for (int C = 0; C < HandCardCount; C++)
            {
                DrawCard(Params);
            }
        }

        public override void SaveLocally()
        {
            MatchSorcerer.TakeMatchGains(this);
            MatchSorcerer.Save();
        }
    }
}
