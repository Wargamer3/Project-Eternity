using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyOptionsScreen : GameScreen
    {
        private const string ScreenSizeText = "Screen Size";
        private const string MemoryUseText = "Memory Use";
        private const string ReturnText = "Return";

        private LobbyQuestionBox QuestionBox;

        public LobbyOptionsScreen()
        {
            RequireFocus = true;
            RequireDrawFocus = false;
        }

        public override void Load()
        {
            QuestionBox = new LobbyQuestionBox(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), Content.Load<SpriteFont>("Fonts/Oxanium Regular"));
            ShowOptions();
        }

        private void ShowOptions()
        {
            int ReturnChoiceIndex = 1;
            if (ScreenOptions.CanChooseScreenSize())
            {
                ReturnChoiceIndex = 2;
            }

            QuestionBox.Ask("Options", ReturnChoiceIndex);
            if (ScreenOptions.CanChooseScreenSize())
            {
                QuestionBox.ListChoice.Add(ScreenSizeText);
            }

            QuestionBox.ListChoice.Add(MemoryUseText);
            QuestionBox.ListChoice.Add(ReturnText);
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            switch (QuestionBox.ListChoice[QuestionBox.ChosenIndex])
            {
                case ScreenSizeText:
                    PushScreen(new ChooseScreenSizeScreen());
                    break;

                case MemoryUseText:
                    PushScreen(new ChooseMemoryUseScreen());
                    break;

                case ReturnText:
                    RemoveScreen(this);
                    break;
            }

            ShowOptions();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (IsOnTop)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
