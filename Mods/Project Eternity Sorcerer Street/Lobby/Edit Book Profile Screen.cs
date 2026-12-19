using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditBookProfileScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly CardBook EditedBook;
        private readonly GameScreen CoveredScreen;

        private Task<string> TypedProfile;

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
            TypedProfile = KeyboardInput.Show("Book Profile", "Enter a profile for this book.", EditedBook.Profile);
        }

        public override void Update(GameTime gameTime)
        {
            if (!TypedProfile.IsCompleted)
            {
                return;
            }

            if (TypedProfile.Result != null)
            {
                EditedBook.Profile = TypedProfile.Result.Trim();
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
