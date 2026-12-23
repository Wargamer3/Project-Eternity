using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DialogBox
    {
        private const float TextWidth = 720;
        private const float LineHeight = 32;
        private const int HandRaisedFrames = 18;
        private const int HandLoweredFrames = 3;
        private const int HandPressingFrames = 12;
        private const int HandCycleFrames = 38;
        //The outer pieces have a transparent column where they touch the middle one, it would leave a visible line.
        private const int JointWidth = 2;

        private static readonly Vector2 LeftPosition = new Vector2(0, 389);
        private static readonly Vector2 LeftSize = new Vector2(460, 332);
        private static readonly Vector2 MiddlePosition = new Vector2(460, 389);
        private static readonly Vector2 MiddleSize = new Vector2(562.7f, 332);
        private static readonly Vector2 RightPosition = new Vector2(1022.7f, 389);
        private static readonly Vector2 RightSize = new Vector2(181, 332);
        private static readonly Vector2 NamePosition = new Vector2(375, 495);
        private static readonly Vector2 TextPosition = new Vector2(400, 534);
        private static readonly Vector2 HandCenter = new Vector2(1060, 640);

        private readonly SpriteFont TextFont;
        private readonly Texture2D Left;
        private readonly Texture2D Middle;
        private readonly Texture2D Right;
        private readonly Texture2D HandRaised;
        private readonly Texture2D HandLowered;
        private readonly Texture2D HandPressing;
        private readonly TextWrapCache TextWrap;

        public DialogBox(ContentManager Content)
        {
            TextFont = Content.Load<SpriteFont>("Fonts/Arial30");
            Left = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Left");
            Middle = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Middle");
            Right = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Right");
            HandRaised = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Hand Raised");
            HandLowered = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Hand Lowered");
            HandPressing = Content.Load<Texture2D>("Sorcerer Street/Dialog Box/Hand Pressing");
            TextWrap = new TextWrapCache();
        }

        public void Draw(CustomSpriteBatch g, Vector2 Position, Vector2 Scale, string SpeakerName, string Text, int VisibleCharacterCount, Color Tint, float Depth)
        {
            Rectangle LeftSource = new Rectangle(0, 0, Left.Width - JointWidth, Left.Height);
            Rectangle RightSource = new Rectangle(JointWidth, 0, Right.Width - JointWidth, Right.Height);
            DrawPiece(g, Left, LeftSource, Position + LeftPosition * Scale, LeftSize * Scale, Tint, Depth);
            DrawPiece(g, Middle, Middle.Bounds, Position + MiddlePosition * Scale, MiddleSize * Scale, Tint, Depth);
            DrawPiece(g, Right, RightSource, Position + RightPosition * Scale, RightSize * Scale, Tint, Depth);

            float TextDepth = Math.Max(0, Depth - 0.001f);
            float FontScale = LineHeight / TextFont.LineSpacing;
            g.DrawString(TextFont, SpeakerName, Position + NamePosition * Scale, Tint, 0, Vector2.Zero, FontScale * Scale, SpriteEffects.None, TextDepth);

            int VisibleCharacters = VisibleCharacterCount;
            Vector2 LinePosition = Position + TextPosition * Scale;
            foreach (string TextLine in TextWrap.WrapToWidth(TextFont, Text, Convert.ToInt32(TextWidth / FontScale)))
            {
                int VisibleLineLength = Math.Min(VisibleCharacters, TextLine.Length);
                if (VisibleLineLength > 0)
                {
                    g.DrawString(TextFont, TextLine.Substring(0, VisibleLineLength), LinePosition, Tint, 0, Vector2.Zero, FontScale * Scale, SpriteEffects.None, TextDepth);
                    VisibleCharacters -= VisibleLineLength;
                }

                LinePosition.Y += LineHeight * Scale.Y;
            }
        }

        public void DrawConfirmCursor(CustomSpriteBatch g, Vector2 Position, Vector2 Scale, double ConfirmWaitFrames, Color Tint, float Depth)
        {
            Texture2D HandImage = GetHandImage(ConfirmWaitFrames);
            Vector2 HandOrigin = new Vector2(HandImage.Width / 2f, HandImage.Height / 2f);
            g.Draw(HandImage, Position + HandCenter * Scale, null, Tint, 0, HandOrigin, Scale, SpriteEffects.None, Math.Max(0, Depth - 0.001f));
        }

        private static void DrawPiece(CustomSpriteBatch g, Texture2D PieceImage, Rectangle PieceSource, Vector2 PiecePosition, Vector2 PieceSize, Color Tint, float Depth)
        {
            Vector2 PieceScale = PieceSize / new Vector2(PieceSource.Width, PieceSource.Height);
            g.Draw(PieceImage, PiecePosition, PieceSource, Tint, 0, Vector2.Zero, PieceScale, SpriteEffects.None, Depth);
        }

        private Texture2D GetHandImage(double ConfirmWaitFrames)
        {
            int CycleFrame = Convert.ToInt32(Math.Floor(ConfirmWaitFrames)) % HandCycleFrames;
            if (CycleFrame < HandRaisedFrames)
            {
                return HandRaised;
            }
            if (CycleFrame < HandRaisedFrames + HandLoweredFrames)
            {
                return HandLowered;
            }
            if (CycleFrame < HandRaisedFrames + HandLoweredFrames + HandPressingFrames)
            {
                return HandPressing;
            }

            return HandLowered;
        }
    }
}
