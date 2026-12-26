using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyQuestionBox
    {
        public const int NothingChosen = -1;

        private const int BoxWidth = 1500;
        private const int TextLineHeight = 80;
        private const int ChoiceHeight = 108;
        private const int ChoiceTextX = 300;
        private const int CursorX = 120;
        private const int CursorOffsetY = 0;
        private const int Padding = 80;

        private readonly Texture2D sprFrameTop;
        private readonly SpriteFont fntText;

        private string[] ArrayQuestionLine;
        public readonly List<string> ListChoice;
        public int CancelChoiceIndex;
        public int CursorIndex;
        public int ChosenIndex;
        private bool WaitsForButtonRelease;
        private int PressedChoiceIndex;

        public LobbyQuestionBox(Texture2D sprFrameTop, SpriteFont fntText)
        {
            this.sprFrameTop = sprFrameTop;
            this.fntText = fntText;

            ArrayQuestionLine = new string[0];
            ListChoice = new List<string>();
            ChosenIndex = NothingChosen;
            PressedChoiceIndex = NothingChosen;
        }

        public void Ask(string Question, int CancelChoiceIndex)
        {
            ArrayQuestionLine = Question.Split('\n');
            this.CancelChoiceIndex = CancelChoiceIndex;
            ListChoice.Clear();
            CursorIndex = 0;
            ChosenIndex = NothingChosen;
            PressedChoiceIndex = NothingChosen;
            WaitsForButtonRelease = true;
        }

        public void Update()
        {
            ChosenIndex = NothingChosen;
            if (WaitsForButtonRelease)
            {
                WaitsForButtonRelease = InputHelper.InputConfirmHold() || InputHelper.InputCancelHold();
                if (!WaitsForButtonRelease)
                {
                    ChosenIndex = PressedChoiceIndex;
                }

                return;
            }

            float Ratio = Constants.Height / 2160f;
            Rectangle Box = GetBox(Ratio);
            float FirstChoiceY = GetFirstChoiceY(Box, Ratio);
            if (MouseHelper.MouseMoved() && MouseHelper.MouseStateCurrent.X >= Box.X && MouseHelper.MouseStateCurrent.X < Box.Right)
            {
                int MouseChoice = (int)Math.Floor((MouseHelper.MouseStateCurrent.Y - FirstChoiceY) / (ChoiceHeight * Ratio));
                if (MouseChoice >= 0 && MouseChoice < ListChoice.Count)
                {
                    CursorIndex = MouseChoice;
                }
            }

            if (InputHelper.InputConfirmPressed())
            {
                ChooseOnRelease(CursorIndex);
            }
            else if (InputHelper.InputCancelPressed())
            {
                ChooseOnRelease(CancelChoiceIndex);
            }
            else if (InputHelper.InputUpPressed())
            {
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = ListChoice.Count - 1;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                ++CursorIndex;
                if (CursorIndex >= ListChoice.Count)
                {
                    CursorIndex = 0;
                }
            }
        }

        /// <summary>
        /// A menu button behind the box is clicked when the button is released, so the box stays open until then.
        /// </summary>
        private void ChooseOnRelease(int ChoiceIndex)
        {
            PressedChoiceIndex = ChoiceIndex;
            WaitsForButtonRelease = true;
        }

        private Rectangle GetBox(float Ratio)
        {
            int Width = (int)(BoxWidth * Ratio);
            int Height = (int)((Padding * 2 + ArrayQuestionLine.Length * TextLineHeight + Padding / 2 + ListChoice.Count * ChoiceHeight) * Ratio);
            return new Rectangle(Constants.Width / 2 - Width / 2, Constants.Height / 2 - Height / 2, Width, Height);
        }

        private float GetFirstChoiceY(Rectangle Box, float Ratio)
        {
            return Box.Y + (Padding + ArrayQuestionLine.Length * TextLineHeight + Padding / 2) * Ratio;
        }

        public void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            Rectangle Box = GetBox(Ratio);
            float FrameScaleX = Box.Width / (float)sprFrameTop.Width;

            g.End();
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), null, Color.FromNonPremultiplied(255, 255, 255, 50), 0f, Vector2.Zero, SpriteEffects.None, 1f);
            g.Draw(sprFrameTop, new Vector2(Box.X, Box.Y - sprFrameTop.Height * Ratio), null, Color.White, 0f, Vector2.Zero, new Vector2(FrameScaleX, Ratio), SpriteEffects.None, 0.9f);
            g.Draw(GameScreen.sprPixel, Box, null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            g.Draw(sprFrameTop, new Vector2(Box.X, Box.Bottom), null, Color.White, 0f, Vector2.Zero, new Vector2(FrameScaleX, Ratio), SpriteEffects.FlipVertically, 0.9f);

            float LineY = Box.Y + Padding * Ratio;
            foreach (string QuestionLine in ArrayQuestionLine)
            {
                g.DrawStringCentered(fntText, QuestionLine, new Vector2(Box.Center.X, LineY + TextLineHeight * Ratio / 2), ColorText);
                LineY += TextLineHeight * Ratio;
            }

            float FirstChoiceY = GetFirstChoiceY(Box, Ratio);
            for (int C = 0; C < ListChoice.Count; ++C)
            {
                float ChoiceY = FirstChoiceY + C * ChoiceHeight * Ratio;
                g.DrawString(fntText, ListChoice[C], new Vector2(Box.X + ChoiceTextX * Ratio, ChoiceY + ChoiceHeight * Ratio / 2 - fntText.LineSpacing / 2), ColorText);
            }

            MenuHelper.DrawFingerIcon(g, new Vector2(Box.X + CursorX * Ratio, FirstChoiceY + (CursorOffsetY + CursorIndex * ChoiceHeight) * Ratio), 2 * Ratio);
        }
    }
}
