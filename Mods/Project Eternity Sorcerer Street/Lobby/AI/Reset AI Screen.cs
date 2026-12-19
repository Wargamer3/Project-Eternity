using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ResetAIScreen : GameScreen
    {
        private enum ResetSteps { Asking, Done }

        private const int YesChoice = 0;
        private const int NoChoice = 1;

        private readonly Player ActivePlayer;
        private readonly Bot BotToReset;
        private readonly EditAIScreen AIMenu;

        private LobbyQuestionBox QuestionBox;
        private ResetSteps ResetStep;

        public ResetAIScreen(Player ActivePlayer, Bot BotToReset, EditAIScreen AIMenu)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.BotToReset = BotToReset;
            this.AIMenu = AIMenu;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);

            QuestionBox.Ask("Reset \"" + BotToReset.Name + "\"\nto its initial state?\nThe AI will be removed from your AIs.", NoChoice);
            QuestionBox.ListChoice.Add("Yes");
            QuestionBox.ListChoice.Add("No");
            ResetStep = ResetSteps.Asking;
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            switch (ResetStep)
            {
                case ResetSteps.Asking:
                    if (QuestionBox.ChosenIndex == YesChoice)
                    {
                        ActivePlayer.Inventory.RemoveBot(BotToReset);
                        ActivePlayer.SaveLocally();
                        QuestionBox.Ask("AI reset", 0);
                        QuestionBox.ListChoice.Add("Return");
                        ResetStep = ResetSteps.Done;
                    }
                    else
                    {
                        RemoveScreen(this);
                    }
                    break;

                case ResetSteps.Done:
                    RemoveScreen(this);
                    RemoveScreen(AIMenu);
                    break;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            AIMenu.Draw(g);
            QuestionBox.Draw(g);
        }
    }
}
