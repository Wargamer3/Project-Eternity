using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class RenameAIBookScreen : GameScreen
    {
        private readonly Bot EditedBot;
        private readonly CardBook RenamedBook;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public RenameAIBookScreen(Bot EditedBot, CardBook RenamedBook, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.EditedBot = EditedBot;
            this.RenamedBook = RenamedBook;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            NamePrompt = new LobbyNamePrompt(CopyBookToAIScreen.AIBookNameKeyboardTitle, "Enter a name for this AI book.", CopyBookToAIScreen.AIBookNameConfirmationText, EditedBot.GetUsedBookNames(RenamedBook), RenamedBook.BookName, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                EditedBot.RenameBook(RenamedBook, NamePrompt.ChosenName);
                RemoveScreen(this);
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
