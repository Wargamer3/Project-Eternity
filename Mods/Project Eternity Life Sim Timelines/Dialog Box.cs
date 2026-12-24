using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The dialogue box of the scenes of Life Sim, at the bottom of a 1280 by 720 screen: the name of the speaker on a plate over its top edge, the
    /// text under it and an arrow while the player can go on. It has the colors of the answers, which are shown right above it.
    /// </summary>
    public sealed class DialogBox
    {
        private const int BorderSize = 2;
        private const int PlateLeft = 152;
        private const int PlateTop = 486;
        private const int PlateHeight = 44;
        private const int NameMargin = 18;
        private const int TextMargin = 32;
        private const int TextTop = 42;
        private const float NameHeight = 28;
        private const float LineHeight = 34;
        private const int ArrowSize = 9;
        private const int ArrowBounceFrames = 40;
        private const float ArrowBounceHeight = 4;
        // Each part is drawn this much nearer than the one under it.
        private const float DepthStep = 0.001f;

        private static readonly Rectangle BoxBounds = new Rectangle(120, 508, 1040, 172);

        private static readonly Color BoxColor = new Color(16, 24, 38) * 0.9f;
        private static readonly Color PlateColor = new Color(48, 84, 140);
        private static readonly Color BorderColor = new Color(150, 170, 200);
        private static readonly Color AccentColor = new Color(255, 214, 110);

        private readonly SpriteFont TextFont;
        private readonly Texture2D FillTexture;
        private readonly TextWrapCache TextWrap;

        public DialogBox(ContentManager Content)
        {
            TextFont = Content.Load<SpriteFont>("Fonts/Arial30");
            FillTexture = Content.Load<Texture2D>("Pixel");
            TextWrap = new TextWrapCache();
        }

        public void Draw(CustomSpriteBatch g, Vector2 Position, string SpeakerName, string Text, int VisibleCharacterCount, float Opacity, float Depth)
        {
            DrawFrame(g, BoxBounds, Position, BoxColor * Opacity, BorderColor * Opacity, Depth);
            if (SpeakerName.Length > 0)
            {
                DrawSpeakerName(g, Position, SpeakerName, Opacity, Depth - DepthStep * 2);
            }

            DrawText(g, Position, Text, VisibleCharacterCount, Opacity, Depth - DepthStep * 2);
        }

        private void DrawSpeakerName(CustomSpriteBatch g, Vector2 Position, string SpeakerName, float Opacity, float Depth)
        {
            float NameScale = NameHeight / TextFont.LineSpacing;
            int NameWidth = Convert.ToInt32(TextFont.MeasureString(SpeakerName).X * NameScale);
            Rectangle Plate = new Rectangle(PlateLeft, PlateTop, NameWidth + NameMargin * 2, PlateHeight);
            DrawFrame(g, Plate, Position, PlateColor * Opacity, BorderColor * Opacity, Depth);

            Vector2 NamePosition = Position + new Vector2(PlateLeft + NameMargin, PlateTop + (PlateHeight - NameHeight) / 2);
            g.DrawString(TextFont, SpeakerName, NamePosition, AccentColor * Opacity, 0, Vector2.Zero, NameScale, SpriteEffects.None, Depth - DepthStep * 2);
        }

        private void DrawText(CustomSpriteBatch g, Vector2 Position, string Text, int VisibleCharacterCount, float Opacity, float Depth)
        {
            float TextScale = LineHeight / TextFont.LineSpacing;
            int TextWidth = Convert.ToInt32((BoxBounds.Width - TextMargin * 2) / TextScale);
            int VisibleCharacters = VisibleCharacterCount;
            Vector2 LinePosition = Position + new Vector2(BoxBounds.X + TextMargin, BoxBounds.Y + TextTop);
            foreach (string TextLine in TextWrap.WrapToWidth(TextFont, Text, TextWidth))
            {
                int VisibleLineLength = Math.Min(VisibleCharacters, TextLine.Length);
                if (VisibleLineLength > 0)
                {
                    g.DrawString(TextFont, TextLine.Substring(0, VisibleLineLength), LinePosition, Color.White * Opacity, 0, Vector2.Zero, TextScale, SpriteEffects.None, Depth);
                    VisibleCharacters -= VisibleLineLength;
                }

                LinePosition.Y += LineHeight;
            }
        }

        /// <summary>
        /// The arrow that says the player can go on. WaitFrames: how long the text has waited, which moves the arrow up and down.
        /// </summary>
        public void DrawConfirmArrow(CustomSpriteBatch g, Vector2 Position, double WaitFrames, float Opacity, float Depth)
        {
            float Bounce = MathF.Sin(Convert.ToSingle(WaitFrames) * MathHelper.TwoPi / ArrowBounceFrames) * ArrowBounceHeight;
            Vector2 ArrowTip = Position + new Vector2(BoxBounds.Right - TextMargin, BoxBounds.Bottom - TextMargin / 2 + Bounce);
            for (int R = 0; R < ArrowSize; R++)
            {
                Vector2 RowPosition = ArrowTip - new Vector2(R, R + 1);
                g.Draw(FillTexture, RowPosition, null, AccentColor * Opacity, 0, Vector2.Zero, new Vector2(R * 2 + 1, 1), SpriteEffects.None, Depth - DepthStep * 2);
            }
        }

        private void DrawFrame(CustomSpriteBatch g, Rectangle Bounds, Vector2 Position, Color FillColor, Color LineColor, float Depth)
        {
            DrawBar(g, Bounds, Position, FillColor, Depth);
            float LineDepth = Depth - DepthStep;
            DrawBar(g, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, BorderSize), Position, LineColor, LineDepth);
            DrawBar(g, new Rectangle(Bounds.X, Bounds.Bottom - BorderSize, Bounds.Width, BorderSize), Position, LineColor, LineDepth);
            DrawBar(g, new Rectangle(Bounds.X, Bounds.Y, BorderSize, Bounds.Height), Position, LineColor, LineDepth);
            DrawBar(g, new Rectangle(Bounds.Right - BorderSize, Bounds.Y, BorderSize, Bounds.Height), Position, LineColor, LineDepth);
        }

        private void DrawBar(CustomSpriteBatch g, Rectangle Bar, Vector2 Position, Color BarColor, float Depth)
        {
            Vector2 BarPosition = Position + new Vector2(Bar.X, Bar.Y);
            g.Draw(FillTexture, BarPosition, null, BarColor, 0, Vector2.Zero, new Vector2(Bar.Width, Bar.Height), SpriteEffects.None, Depth);
        }
    }
}
