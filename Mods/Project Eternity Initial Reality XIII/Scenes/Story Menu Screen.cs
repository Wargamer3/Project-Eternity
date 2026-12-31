using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Where the player decides what the scenes ask the game for. Up and down go from one name to the other, left and right say yes or no, cancel goes back.
    /// </summary>
    public sealed class StoryMenuScreen : GameScreen
    {
        private const string TitleText = "STORY";
        private const string HelpText = "Left / Right: yes or no";
        private const string NothingText = "No scene asks the game anything.";
        private const string YesText = "Yes";
        private const string NoText = "No";
        private const float ReferenceHeight = 720f;
        private const int TextLeft = 120;
        private const int AnswerLeft = 620;
        private const int TitleTop = 80;
        private const int FirstRowTop = 180;
        private const int RowHeight = 44;
        private const int ShownRowCount = 11;
        private const int HelpTop = 670;

        private readonly List<string> ListScenePath;
        private StoryFacts Facts;
        private List<string> ListFactName;
        private SpriteFont TextFont;
        private int SelectedFactIndex;
        private int FirstShownRowIndex;

        public StoryMenuScreen(List<string> ListScenePath)
            : base()
        {
            this.ListScenePath = ListScenePath;
            SelectedFactIndex = 0;
            FirstShownRowIndex = 0;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            TextFont = Content.Load<SpriteFont>("Initial Reality XIII/Fonts/Subtitle");
            Facts = new StoryFacts();
            ListFactName = StoryFacts.GetAskedNames(ListScenePath);
        }

        public override void Update(GameTime gameTime)
        {
            if (InputHelper.InputCancelPressed() || InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                RemoveScreen(this);
                return;
            }

            if (ListFactName.Count == 0)
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SelectFact((SelectedFactIndex + ListFactName.Count - 1) % ListFactName.Count);
            }
            else if (InputHelper.InputDownPressed())
            {
                SelectFact((SelectedFactIndex + 1) % ListFactName.Count);
            }
            else if (InputHelper.InputLeftPressed() || InputHelper.InputRightPressed())
            {
                Facts.Change(ListFactName[SelectedFactIndex]);
            }
        }

        private void SelectFact(int FactIndex)
        {
            SelectedFactIndex = FactIndex;
            FirstShownRowIndex = MathHelper.Clamp(FirstShownRowIndex, SelectedFactIndex - ShownRowCount + 1, SelectedFactIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
            DrawText(g, TitleText, TextLeft, TitleTop, Color.White);
            if (ListFactName.Count == 0)
            {
                DrawText(g, NothingText, TextLeft, FirstRowTop, Color.Gray);
                return;
            }

            DrawText(g, HelpText, TextLeft, HelpTop, Color.Gray);
            int RowTop = FirstRowTop;
            int LastShownRowIndex = Math.Min(FirstShownRowIndex + ShownRowCount, ListFactName.Count) - 1;
            for (int F = FirstShownRowIndex; F <= LastShownRowIndex; F++)
            {
                Color RowColor = Color.Gray;
                if (F == SelectedFactIndex)
                {
                    RowColor = Color.White;
                }

                string AnswerText = NoText;
                if (Facts.IsTrue(ListFactName[F]))
                {
                    AnswerText = YesText;
                }

                DrawText(g, ListFactName[F], TextLeft, RowTop, RowColor);
                DrawText(g, AnswerText, AnswerLeft, RowTop, RowColor);
                RowTop += RowHeight;
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, int Left, int Top, Color TextColor)
        {
            float Ratio = Constants.Height / ReferenceHeight;
            g.DrawString(TextFont, Text, new Vector2(Left * Ratio, Top * Ratio), TextColor, 0, Vector2.Zero, Ratio, SpriteEffects.None, 0);
        }
    }
}
