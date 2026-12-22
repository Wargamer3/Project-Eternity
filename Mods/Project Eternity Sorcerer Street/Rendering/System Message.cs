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
        private const string IconTagStart = "{{Icon:";
        private const string IconTagEnd = "}}";

        public readonly List<SystemMessageLine> ListLine;

        public SystemMessage()
        {
            ListLine = new List<SystemMessageLine>();
        }

        public SystemMessage(string Text, CardSymbols Symbols)
            : this()
        {
            foreach (string LineText in Text.Split('\n'))
            {
                SystemMessageLine MessageLine = new SystemMessageLine();
                string[] ArrayLinePart = LineText.Split(new string[] { IconTagStart }, StringSplitOptions.None);
                MessageLine.AddPart(null, ArrayLinePart[0]);
                for (int P = 1; P < ArrayLinePart.Length; P++)
                {
                    int IconNameLength = ArrayLinePart[P].IndexOf(IconTagEnd);
                    Texture2D Icon = Symbols.DicIconByName[ArrayLinePart[P].Substring(0, IconNameLength)];
                    MessageLine.AddPart(Icon, ArrayLinePart[P].Substring(IconNameLength + IconTagEnd.Length));
                }

                ListLine.Add(MessageLine);
            }
        }

        public void AddLine(string Text)
        {
            AddLine(null, Text);
        }

        public void AddLine(Texture2D Icon, string Text)
        {
            SystemMessageLine MessageLine = new SystemMessageLine();
            if (Icon != null)
            {
                Text = " " + Text;
            }

            MessageLine.AddPart(Icon, Text);
            ListLine.Add(MessageLine);
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font)
        {
            Draw(g, Font, new Vector2(Constants.Width * 639f / 1280, Constants.Height * 549f / 720));
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, Vector2 Center)
        {
            float Scale = Constants.Height / 720f;
            float Width = 0;
            foreach (SystemMessageLine MessageLine in ListLine)
            {
                Width = Math.Max(Width, MessageLine.GetWidth(Font));
            }

            Width += 40 * Scale;
            float Height = Font.LineSpacing * ListLine.Count + 20 * Scale;
            MenuHelper.DrawBorderlessBox(g, Center - new Vector2(Width, Height) / 2, (int)Width, (int)Height);
            DrawText(g, Font, Center);
        }

        public void DrawText(CustomSpriteBatch g, SpriteFont Font, Vector2 Center)
        {
            Vector2 Position = Center - new Vector2(0, Font.LineSpacing * ListLine.Count / 2f);
            foreach (SystemMessageLine MessageLine in ListLine)
            {
                MessageLine.Draw(g, Font, Position);
                Position.Y += Font.LineSpacing;
            }
        }
    }
}
