using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseScreenSizeScreen : GameScreen
    {
        private readonly List<ScreenSize> ListAvailableScreenSize;

        private LobbyQuestionBox QuestionBox;

        public ChooseScreenSizeScreen()
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            ListAvailableScreenSize = ScreenOptions.GetAvailableScreenSizes();
        }

        public override void Load()
        {
            QuestionBox = new LobbyQuestionBox(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), Content.Load<SpriteFont>("Fonts/Oxanium Regular"));
            QuestionBox.Ask("Screen Size\n" + ScreenOptions.GetMonitorDescription(), ListAvailableScreenSize.Count);
            foreach (ScreenSize AvailableScreenSize in ListAvailableScreenSize)
            {
                QuestionBox.ListChoice.Add(ScreenOptions.GetChoiceText(AvailableScreenSize));
            }

            QuestionBox.ListChoice.Add("Return");
            QuestionBox.CursorIndex = ListAvailableScreenSize.IndexOf(ScreenOptions.SelectedScreenSize);
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            if (QuestionBox.ChosenIndex < ListAvailableScreenSize.Count)
            {
                ScreenOptions.ChooseScreenSize(ListAvailableScreenSize[QuestionBox.ChosenIndex]);
            }

            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            QuestionBox.Draw(g);
        }
    }
}
