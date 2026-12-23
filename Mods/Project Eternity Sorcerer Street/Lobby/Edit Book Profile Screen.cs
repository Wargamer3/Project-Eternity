using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditBookProfileScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly CardBook EditedBook;
        private readonly GameScreen CoveredScreen;

        private LobbyKeyboard ProfileKeyboard;

        public EditBookProfileScreen(Player ActivePlayer, CardBook EditedBook, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.EditedBook = EditedBook;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            ProfileKeyboard = new LobbyKeyboard("Book Profile", "Enter a profile for this book.");
            ProfileKeyboard.Open(EditedBook.Profile);
        }

        public override void Update(GameTime gameTime)
        {
            ProfileKeyboard.Update();
            if (!ProfileKeyboard.IsClosed())
            {
                return;
            }

            if (!ProfileKeyboard.WasCancelled())
            {
                EditedBook.Profile = ProfileKeyboard.GetText();
                EditedBook.LastModification = DateTime.Now;
                ActivePlayer.SaveLocally();
            }

            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CoveredScreen.Draw(g);
        }
    }
}
