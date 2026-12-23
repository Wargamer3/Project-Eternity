using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The list of answers shown over a dialogue, above its box, with the selected one lit.
    /// </summary>
    public sealed class SceneAnswerMenu
    {
        private const int CanvasWidth = 1280;
        private const int CanvasHeight = 720;
        private const int MenuRight = 1200;
        private const int MenuBottom = 470;
        private const int LongestRow = 1000;
        private const int ShortestRow = 260;
        private const int RowHeight = 46;
        private const int RowGap = 6;
        private const int TextMargin = 24;
        private const float TextHeight = 30;
        private const int BorderSize = 2;

        private static readonly Color RowColor = new Color(16, 24, 38, 225);
        private static readonly Color SelectedRowColor = new Color(48, 84, 140, 240);
        private static readonly Color BorderColor = new Color(150, 170, 200);
        private static readonly Color SelectedBorderColor = new Color(255, 214, 110);

        private readonly SpriteFont TextFont;
        private readonly Texture2D FillTexture;

        public SceneAnswerMenu(ContentManager Content)
        {
            TextFont = Content.Load<SpriteFont>("Fonts/Arial30");
            FillTexture = Content.Load<Texture2D>("Pixel");
        }

        public void Draw(CustomSpriteBatch g, Rectangle Canvas, List<SceneAnswer> ListAnswer, int SelectedAnswerIndex)
        {
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied);
            float CanvasScale = GetCanvasScale(Canvas);
            int LineSize = Math.Max(1, Convert.ToInt32(BorderSize * CanvasScale));
            for (int A = 0; A < ListAnswer.Count; A++)
            {
                Color FillColor = RowColor;
                Color LineColor = BorderColor;
                if (A == SelectedAnswerIndex)
                {
                    FillColor = SelectedRowColor;
                    LineColor = SelectedBorderColor;
                }

                Rectangle Row = GetRow(Canvas, ListAnswer, A);
                g.Draw(FillTexture, Row, FillColor);
                g.Draw(FillTexture, new Rectangle(Row.X, Row.Y, Row.Width, LineSize), LineColor);
                g.Draw(FillTexture, new Rectangle(Row.X, Row.Bottom - LineSize, Row.Width, LineSize), LineColor);
                g.Draw(FillTexture, new Rectangle(Row.X, Row.Y, LineSize, Row.Height), LineColor);
                g.Draw(FillTexture, new Rectangle(Row.Right - LineSize, Row.Y, LineSize, Row.Height), LineColor);

                float TextScale = GetTextScale(ListAnswer[A]) * CanvasScale;
                float TextTop = Row.Y + (Row.Height - TextFont.LineSpacing * TextScale) / 2;
                g.DrawString(TextFont, ListAnswer[A].Text, new Vector2(Row.X + TextMargin * CanvasScale, TextTop), Color.White, 0, Vector2.Zero, TextScale, SpriteEffects.None, 0);
            }

            g.End();
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
        }

        /// <summary>
        /// The answer at a point of the canvas; -1 when there is none.
        /// </summary>
        public int GetAnswerAt(Rectangle Canvas, List<SceneAnswer> ListAnswer, Vector2 CanvasPoint)
        {
            for (int A = 0; A < ListAnswer.Count; A++)
            {
                if (GetRow(Canvas, ListAnswer, A).Contains(CanvasPoint))
                {
                    return A;
                }
            }

            return -1;
        }

        private static float GetCanvasScale(Rectangle Canvas)
        {
            return Math.Min(Canvas.Width / Convert.ToSingle(CanvasWidth), Canvas.Height / Convert.ToSingle(CanvasHeight));
        }

        private Rectangle GetRow(Rectangle Canvas, List<SceneAnswer> ListAnswer, int AnswerIndex)
        {
            float RowWidth = ShortestRow;
            foreach (SceneAnswer ShownAnswer in ListAnswer)
            {
                RowWidth = Math.Max(RowWidth, TextFont.MeasureString(ShownAnswer.Text).X * GetTextScale(ShownAnswer) + TextMargin * 2);
            }

            float CanvasScale = GetCanvasScale(Canvas);
            float CanvasLeft = Canvas.X + (Canvas.Width - CanvasWidth * CanvasScale) / 2;
            float CanvasTop = Canvas.Y + (Canvas.Height - CanvasHeight * CanvasScale) / 2;
            int RowTop = MenuBottom - (ListAnswer.Count - AnswerIndex) * (RowHeight + RowGap);
            return new Rectangle(Convert.ToInt32(CanvasLeft + (MenuRight - RowWidth) * CanvasScale), Convert.ToInt32(CanvasTop + RowTop * CanvasScale),
                Convert.ToInt32(RowWidth * CanvasScale), Convert.ToInt32(RowHeight * CanvasScale));
        }

        /// <summary>
        /// The size of an answer's text: smaller when it is longer than the menu.
        /// </summary>
        private float GetTextScale(SceneAnswer ShownAnswer)
        {
            float TextScale = TextHeight / TextFont.LineSpacing;
            float TextWidth = TextFont.MeasureString(ShownAnswer.Text).X;
            return Math.Min(TextScale, (LongestRow - TextMargin * 2) / Math.Max(1, TextWidth));
        }
    }
}
