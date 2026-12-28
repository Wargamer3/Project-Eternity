using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A character of the story of Sorcerer Street with one of their books, as an opponent to seat at a board.
    /// </summary>
    public static class OpponentBook
    {
        // The human sorcerer is on team 0.
        private const int OpponentTeamIndex = 1;

        // The cards alone, for the ones the winner chooses from.
        public static CardBook Load(string OpponentPath)
        {
            CardResources.Prepare();
            return new StoryAI(OpponentPath).CreateBot(GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget).ActiveBook;
        }

        public static Player CreatePlayer(string OpponentPath, SorcererStreetMap Board)
        {
            SorcererStreetBattleParams Params = Board.SorcererStreetParams;
            Bot StoryBot = new StoryAI(OpponentPath).CreateBot(Board.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Player Opponent = new Player(string.Empty, StoryBot.Name, OnlinePlayerBase.PlayerTypes.Bot, false, OpponentTeamIndex, false, Color.Red);
            Opponent.Inventory.Character = new PlayerCharacterInfo(StoryBot.Character);
            Opponent.Inventory.UseBook(StoryBot.ActiveBook);
            Opponent.FillDeck(Params, Board.Content);
            Opponent.Refill(Params);
            return Opponent;
        }
    }
}
