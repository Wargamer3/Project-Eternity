using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CreateAIScreen : GameScreen
    {
        public const string AINameKeyboardTitle = "AI Name";
        public const string AINameConfirmationText = "This AI's name will be";
        private const string NewAIBaseName = "New AI";

        private readonly CardSymbols Symbols;
        private readonly IconHolder Icons;
        private readonly Player ActivePlayer;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public CreateAIScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            string DefaultName = ActivePlayer.Inventory.GetUnusedBotName(NewAIBaseName, 1);
            NamePrompt = new LobbyNamePrompt(AINameKeyboardTitle, "Enter a name for this AI character.", AINameConfirmationText, ActivePlayer.Inventory.GetUsedBotNames(null), DefaultName, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                CardBook SourceBook = ActivePlayer.Inventory.ActiveBook;
                CardBook FirstBook = new CardBook(SourceBook, SourceBook.BookName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                Dictionary<string, CardBook> DicOwnedBook = new Dictionary<string, CardBook>();
                DicOwnedBook.Add(FirstBook.BookName, FirstBook);

                Bot NewBot = new Bot(NamePrompt.ChosenName, new PlayerCharacter(ActivePlayer.Inventory.Character.Character), DicOwnedBook);
                ActivePlayer.Inventory.AddBot(NewBot);
                ActivePlayer.SaveLocally();

                RemoveScreen(this);
                PushScreen(new EditAIScreen(Symbols, Icons, ActivePlayer, NewBot));
            }
            else if (NamePrompt.IsCancelled())
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CoveredScreen.Draw(g);
            NamePrompt.Draw(g);
        }
    }
}
