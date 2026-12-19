using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class RenameAIScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly Bot RenamedBot;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public RenameAIScreen(Player ActivePlayer, Bot RenamedBot, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.RenamedBot = RenamedBot;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            NamePrompt = new LobbyNamePrompt(CreateAIScreen.AINameKeyboardTitle, "Enter a name for this AI character.", CreateAIScreen.AINameConfirmationText, ActivePlayer.Inventory.GetUsedBotNames(RenamedBot), RenamedBot.Name, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                ActivePlayer.Inventory.RenameBot(RenamedBot, NamePrompt.ChosenName);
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
