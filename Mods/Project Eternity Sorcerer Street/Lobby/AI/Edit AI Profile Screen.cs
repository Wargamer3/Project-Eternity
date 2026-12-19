using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditAIProfileScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly GameScreen CoveredScreen;

        private Task<string> TypedProfile;

        public EditAIProfileScreen(Player ActivePlayer, Bot EditedBot, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            TypedProfile = KeyboardInput.Show("AI Profile", "Enter a profile for this AI character.", EditedBot.Profile);
        }

        public override void Update(GameTime gameTime)
        {
            if (!TypedProfile.IsCompleted)
            {
                return;
            }

            if (TypedProfile.Result != null)
            {
                EditedBot.Profile = TypedProfile.Result.Trim();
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
