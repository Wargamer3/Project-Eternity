using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.BrightSky.Xbox
{
    /// <summary>
    /// The first screen: which of the games the package holds to play. With one game alone it starts at once.
    /// </summary>
    public class GameChoiceScreen : GameScreen
    {
        private const int RowHeight = 60;
        private const string LoadingText = "Loading...";

        private readonly List<string> ListGameName;
        private SpriteFont NameFont;
        private int SelectedGame;

        /// <summary>
        /// The game chosen, or -1; the launcher starts it once this screen has shown that it loads.
        /// </summary>
        public int ChosenGame;
        public bool IsLoadingShown;

        public GameChoiceScreen(List<string> ListGameName)
        {
            this.ListGameName = ListGameName;
            SelectedGame = 0;
            ChosenGame = -1;
            IsLoadingShown = false;
        }

        public override void Load()
        {
            NameFont = Content.Load<SpriteFont>("Fonts/Arial30");
            if (ListGameName.Count == 1)
            {
                ChosenGame = 0;
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (ChosenGame >= 0)
            {
                return;
            }

            if (InputHelper.InputUpPressed() && SelectedGame > 0)
            {
                --SelectedGame;
            }
            else if (InputHelper.InputDownPressed() && SelectedGame < ListGameName.Count - 1)
            {
                ++SelectedGame;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                ChosenGame = SelectedGame;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ChosenGame >= 0)
            {
                DrawCentered(g, LoadingText, Constants.Height / 2, Color.White);
                IsLoadingShown = true;
                return;
            }

            int Top = (Constants.Height - ListGameName.Count * RowHeight) / 2;
            for (int G = 0; G < ListGameName.Count; ++G)
            {
                Color NameColor = Color.Gray;
                if (G == SelectedGame)
                {
                    NameColor = Color.White;
                }

                DrawCentered(g, ListGameName[G], Top + G * RowHeight, NameColor);
            }
        }

        private void DrawCentered(CustomSpriteBatch g, string Text, int Y, Color TextColor)
        {
            Vector2 TextSize = NameFont.MeasureString(Text);
            g.DrawString(NameFont, Text, new Vector2((Constants.Width - TextSize.X) / 2, Y), TextColor);
        }
    }
}
