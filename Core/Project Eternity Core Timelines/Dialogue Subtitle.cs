using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    /// <summary>
    /// The text of a dialogue as the subtitles of a film, on a 1280 by 720 screen: outlined letters without a box, each line centered at the bottom. The name of the speaker can stand
    /// above them, and an arrow shows under them while the player can go on.
    /// </summary>
    public sealed class DialogueSubtitle
    {
        private const int ScreenCenterX = 640;
        private const int TextBottom = 668;
        private const int TextWidth = 1000;
        // Lines of about the same length read better than a full one over a single word.
        private const int BalanceStep = 40;
        private const int OutlineSize = 2;
        private const float NameShare = 0.8f;
        private const int ArrowSize = 8;
        private const int ArrowTop = 678;
        private const int ArrowBounceFrames = 60;
        private const float ArrowBounceHeight = 3;
        // The letters are drawn this much nearer than their outline.
        private const float DepthStep = 0.001f;

        private static readonly Color TextColor = Color.White;
        private static readonly Color NameColor = new Color(170, 210, 240);
        private static readonly Color OutlineColor = new Color(0, 0, 0) * 0.55f;

        private readonly SpriteFont TextFont;
        private readonly Texture2D FillTexture;
        private List<string> ListLine;
        private string WrappedText;
        private float WrappedScale;

        public DialogueSubtitle(ContentManager Content, string FontPath)
        {
            TextFont = Content.Load<SpriteFont>(FontPath);
            FillTexture = Content.Load<Texture2D>("Pixel");
        }

        /// <param name="LineHeight">Height of a line of text on the 720 rows of the screen.</param>
        public void Draw(CustomSpriteBatch g, Vector2 Position, string SpeakerName, string Text, int VisibleCharacterCount, float LineHeight, float Opacity, float Depth)
        {
            float TextScale = LineHeight / TextFont.LineSpacing;
            WrapText(Text, TextScale);
            float LineTop = TextBottom - ListLine.Count * LineHeight;
            if (SpeakerName.Length > 0)
            {
                DrawLine(g, Position, SpeakerName, SpeakerName.Length, LineTop - LineHeight * NameShare, TextScale * NameShare, NameColor, Opacity, Depth);
            }

            int VisibleCharacters = VisibleCharacterCount;
            foreach (string TextLine in ListLine)
            {
                int VisibleLineLength = Math.Min(VisibleCharacters, TextLine.Length);
                if (VisibleLineLength > 0)
                {
                    DrawLine(g, Position, TextLine, VisibleLineLength, LineTop, TextScale, TextColor, Opacity, Depth);
                    VisibleCharacters -= VisibleLineLength;
                }

                LineTop += LineHeight;
            }
        }

        /// <summary>
        /// The arrow that says the player can go on. WaitFrames: how long the text has waited, which moves the arrow up and down.
        /// </summary>
        public void DrawConfirmArrow(CustomSpriteBatch g, Vector2 Position, double WaitFrames, float Opacity, float Depth)
        {
            float Bounce = MathF.Sin(Convert.ToSingle(WaitFrames) * MathHelper.TwoPi / ArrowBounceFrames) * ArrowBounceHeight;
            Vector2 ArrowTip = Position + new Vector2(ScreenCenterX, ArrowTop + ArrowSize + Bounce);
            DrawArrow(g, ArrowTip + new Vector2(0, OutlineSize * 2), ArrowSize + OutlineSize * 2, OutlineColor * Opacity, Depth);
            DrawArrow(g, ArrowTip, ArrowSize, TextColor * Opacity, Depth - DepthStep);
        }

        /// <summary>
        /// Cuts the text into as few lines as it can, then narrows them as long as it takes no more of them.
        /// </summary>
        private void WrapText(string Text, float TextScale)
        {
            if (Text == WrappedText && TextScale == WrappedScale)
            {
                return;
            }

            WrappedText = Text;
            WrappedScale = TextScale;
            ListLine = TextHelper.FitToWidth(TextFont, Text, Convert.ToInt32(TextWidth / TextScale));
            for (int LineWidth = TextWidth - BalanceStep; LineWidth >= TextWidth / 2; LineWidth -= BalanceStep)
            {
                List<string> ListNarrowLine = TextHelper.FitToWidth(TextFont, Text, Convert.ToInt32(LineWidth / TextScale));
                if (ListNarrowLine.Count > ListLine.Count)
                {
                    return;
                }

                ListLine = ListNarrowLine;
            }
        }

        // A line stays where its whole text is centered while its letters appear.
        private void DrawLine(CustomSpriteBatch g, Vector2 Position, string Line, int VisibleLength, float LineTop, float Scale, Color LineColor, float Opacity, float Depth)
        {
            float LineWidth = TextFont.MeasureString(Line.TrimEnd()).X * Scale;
            Vector2 LinePosition = new Vector2(MathF.Round(Position.X + ScreenCenterX - LineWidth / 2), MathF.Round(Position.Y + LineTop));
            string VisibleText = Line.Substring(0, VisibleLength);
            for (int X = -OutlineSize; X <= OutlineSize; X += OutlineSize)
            {
                for (int Y = -OutlineSize; Y <= OutlineSize; Y += OutlineSize)
                {
                    if (X != 0 || Y != 0)
                    {
                        g.DrawString(TextFont, VisibleText, LinePosition + new Vector2(X, Y), OutlineColor * Opacity, 0, Vector2.Zero, Scale, SpriteEffects.None, Depth);
                    }
                }
            }

            g.DrawString(TextFont, VisibleText, LinePosition, LineColor * Opacity, 0, Vector2.Zero, Scale, SpriteEffects.None, Depth - DepthStep);
        }

        private void DrawArrow(CustomSpriteBatch g, Vector2 ArrowTip, int RowCount, Color ArrowColor, float Depth)
        {
            for (int R = 0; R < RowCount; R++)
            {
                Vector2 RowPosition = ArrowTip - new Vector2(R, R + 1);
                g.Draw(FillTexture, RowPosition, null, ArrowColor, 0, Vector2.Zero, new Vector2(R * 2 + 1, 1), SpriteEffects.None, Depth);
            }
        }
    }
}
