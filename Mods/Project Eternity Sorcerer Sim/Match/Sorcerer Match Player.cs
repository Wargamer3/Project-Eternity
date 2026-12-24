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

        public SorcererMatchPlayer(Sorcerer MatchSorcerer, SorcererStreetMap Board)
            : base(string.Empty, MatchSorcerer.Name, PlayerTypes.Player, false, HumanTeamIndex, true, Color.Blue)
        {
            this.MatchSorcerer = MatchSorcerer;
            Level = MatchSorcerer.Level;
            EXP = MatchSorcerer.EXP;
            Records.CurrentMoney = MatchSorcerer.Money;

            SorcererStreetBattleParams Params = Board.SorcererStreetParams;
            Inventory.Character = new PlayerCharacterInfo(new PlayerCharacter(MatchSorcerer.PiecePath, Board.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            Inventory.GlobalBook = MatchSorcerer.Collection.CreateMatchBook("Collection", Board.Content);
            Inventory.UseBook(MatchSorcerer.Book.CreateMatchBook("Book", Board.Content));
            FillDeck(Params);
            Refill(Params);
        }

        public override void SaveLocally()
        {
            MatchSorcerer.TakeMatchGains(this);
            MatchSorcerer.Save();
        }
    }
}
