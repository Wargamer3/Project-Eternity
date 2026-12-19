using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CreateBookScreen : GameScreen
    {
        public const string BookNameKeyboardTitle = "Book Name";
        public const string BookNameConfirmationText = "This book's name will be";
        private const string NewBookBaseName = "New Book";

        private readonly CardSymbols Symbols;
        private readonly IconHolder Icons;
        private readonly Player ActivePlayer;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public CreateBookScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, GameScreen CoveredScreen)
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

            string DefaultName = ActivePlayer.Inventory.GetUnusedBookName(NewBookBaseName, 1);
            NamePrompt = new LobbyNamePrompt(BookNameKeyboardTitle, "Enter a name for this book.", BookNameConfirmationText, ActivePlayer.Inventory.GetUsedBookNames(null), DefaultName, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                CardBook NewBook = new CardBook(NamePrompt.ChosenName);
                NewBook.LastModification = DateTime.Now;
                ActivePlayer.Inventory.AddBook(NewBook);
                ActivePlayer.SaveLocally();

                RemoveScreen(this);
                PushScreen(new EditBookScreen(Symbols, Icons, ActivePlayer, NewBook));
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
