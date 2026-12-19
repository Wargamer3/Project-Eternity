using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class RenameBookScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly CardBook RenamedBook;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public RenameBookScreen(Player ActivePlayer, CardBook RenamedBook, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.RenamedBook = RenamedBook;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            NamePrompt = new LobbyNamePrompt(CreateBookScreen.BookNameKeyboardTitle, "Enter a name for this book.", CreateBookScreen.BookNameConfirmationText, ActivePlayer.Inventory.GetUsedBookNames(RenamedBook), RenamedBook.BookName, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                ActivePlayer.Inventory.RenameBook(RenamedBook, NamePrompt.ChosenName);
                ActivePlayer.SaveLocally();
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
