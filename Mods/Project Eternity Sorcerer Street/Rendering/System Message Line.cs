using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SystemMessageLine
    {
        private readonly List<SystemMessagePart> ListPart;

        public SystemMessageLine()
        {
            ListPart = new List<SystemMessagePart>();
        }

        public void AddPart(Texture2D Icon, string Text)
        {
            ListPart.Add(new SystemMessagePart(Icon, Text));
        }

        public float GetWidth(SpriteFont Font)
        {
            float Width = 0;
            foreach (SystemMessagePart MessagePart in ListPart)
            {
                if (MessagePart.Icon != null)
                {
                    Width += Font.LineSpacing;
                }

                Width += Font.MeasureString(MessagePart.Text).X;
            }

            return Width;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, Vector2 TopCenter)
        {
            Vector2 PartPosition = new Vector2(TopCenter.X - GetWidth(Font) / 2, TopCenter.Y);
            foreach (SystemMessagePart MessagePart in ListPart)
            {
                if (MessagePart.Icon != null)
                {
                    g.Draw(MessagePart.Icon, new Rectangle((int)PartPosition.X, (int)PartPosition.Y, Font.LineSpacing, Font.LineSpacing), Color.White);
                    PartPosition.X += Font.LineSpacing;
                }

                g.DrawString(Font, MessagePart.Text, PartPosition, Color.White);
                PartPosition.X += Font.MeasureString(MessagePart.Text).X;
            }
        }
    }
}
