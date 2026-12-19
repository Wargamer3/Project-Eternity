using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SystemMessage
    {
        public readonly List<SystemMessageLine> ListLine;

        public SystemMessage()
        {
            ListLine = new List<SystemMessageLine>();
        }

        public void AddLine(string Text)
        {
            ListLine.Add(new SystemMessageLine(null, Text));
        }

        public void AddLine(Texture2D Icon, string Text)
        {
            ListLine.Add(new SystemMessageLine(Icon, Text));
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font)
        {
            float Scale = Constants.Height / 720f;
            Vector2 Center = new Vector2(Constants.Width * 639f / 1280, 549 * Scale);
            float LineHeight = Font.LineSpacing;
            float Width = 0;
            foreach (SystemMessageLine MessageLine in ListLine)
            {
                Width = Math.Max(Width, GetLineWidth(Font, MessageLine));
            }

            Width += 40 * Scale;
            float Height = LineHeight * ListLine.Count + 20 * Scale;
            MenuHelper.DrawBorderlessBox(g, Center - new Vector2(Width, Height) / 2, (int)Width, (int)Height);

            Vector2 Position = Center - new Vector2(0, LineHeight * ListLine.Count / 2f);
            foreach (SystemMessageLine MessageLine in ListLine)
            {
                DrawLine(g, Font, MessageLine, Position);
                Position.Y += LineHeight;
            }
        }

        private static float GetLineWidth(SpriteFont Font, SystemMessageLine MessageLine)
        {
            float TextWidth = Font.MeasureString(MessageLine.Text).X;
            if (MessageLine.Icon == null)
            {
                return TextWidth;
            }

            return Font.LineSpacing * 1.25f + TextWidth;
        }

        private static void DrawLine(CustomSpriteBatch g, SpriteFont Font, SystemMessageLine MessageLine, Vector2 Position)
        {
            if (MessageLine.Icon == null)
            {
                g.DrawStringMiddleAligned(Font, MessageLine.Text, Position, Color.White);
                return;
            }

            float Left = Position.X - GetLineWidth(Font, MessageLine) / 2;
            g.Draw(MessageLine.Icon, new Rectangle((int)Left, (int)Position.Y, Font.LineSpacing, Font.LineSpacing), Color.White);
            g.DrawString(Font, MessageLine.Text, new Vector2(Left + Font.LineSpacing * 1.25f, Position.Y), Color.White);
        }
    }
}
