using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditAIProfileScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly GameScreen CoveredScreen;

        private LobbyKeyboard ProfileKeyboard;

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
            ProfileKeyboard = new LobbyKeyboard("AI Profile", "Enter a profile for this AI character.");
            ProfileKeyboard.Open(EditedBot.Profile);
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
                EditedBot.Profile = ProfileKeyboard.GetText();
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
