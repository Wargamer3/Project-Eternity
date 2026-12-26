using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseMemoryUseScreen : GameScreen
    {
        private const int LowChoice = 0;
        private const int HighChoice = 1;
        private const int ReturnChoice = 2;

        private LobbyQuestionBox QuestionBox;

        public ChooseMemoryUseScreen()
        {
            RequireFocus = true;
            RequireDrawFocus = false;
        }

        public override void Load()
        {
            QuestionBox = new LobbyQuestionBox(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), Content.Load<SpriteFont>("Fonts/Oxanium Regular"));
            QuestionBox.Ask("Memory Use\nLow loads creatures as they are needed.\nHigh loads them all before the match.\nThe change starts with the next match.", ReturnChoice);
            QuestionBox.ListChoice.Add("Low (Recommended)");
            QuestionBox.ListChoice.Add("High");
            QuestionBox.ListChoice.Add("Return");
            if (MemoryOptions.SelectedMemoryUse == MemoryOptions.MemoryUses.High)
            {
                QuestionBox.CursorIndex = HighChoice;
            }
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            switch (QuestionBox.ChosenIndex)
            {
                case LowChoice:
                    MemoryOptions.ChooseMemoryUse(MemoryOptions.MemoryUses.Low);
                    break;

                case HighChoice:
                    MemoryOptions.ChooseMemoryUse(MemoryOptions.MemoryUses.High);
                    break;
            }

            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            QuestionBox.Draw(g);
        }
    }
}
