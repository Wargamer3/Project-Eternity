using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleMessageBanner
    {
        private Texture2D Left;
        private Texture2D Middle;
        private Texture2D Right;

        public bool IsLoaded
        {
            get
            {
                return Middle != null;
            }
        }

        public void Load(ContentManager Content)
        {
            Left = Content.Load<Texture2D>("Sorcerer Street/Battle Messages/Left");
            Middle = Content.Load<Texture2D>("Sorcerer Street/Battle Messages/Middle");
            Right = Content.Load<Texture2D>("Sorcerer Street/Battle Messages/Right");
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, string Message, Vector2 Center, Vector2 Scale, bool Mirrored, Color Tint, float Depth)
        {
            float FontScale = 32f / Font.LineSpacing;
            Vector2 TextSize = Font.MeasureString(Message) * FontScale;
            float Width = ((int)(TextSize.X + 110) & 0xfffffe) + 1.5f;
            float Height = TextSize.Y + 30;
            float X = Center.X - (TextSize.X / 2 + 50) * Scale.X;
            float Y = Center.Y - (TextSize.Y / 2 + 15) * Scale.Y;

            Texture2D LeftEnd = Left;
            Texture2D RightEnd = Right;
            SpriteEffects Flip = SpriteEffects.None;
            if (Mirrored)
            {
                LeftEnd = Right;
                RightEnd = Left;
                Flip = SpriteEffects.FlipHorizontally;
            }

            g.Draw(LeftEnd, new Rectangle((int)X, (int)Y, (int)(32.5f * Scale.X), (int)(Height * Scale.Y)), null, Tint, 0, Vector2.Zero, Flip, Depth);
            g.Draw(Middle, new Rectangle((int)(X + 31 * Scale.X), (int)Y, (int)((Width - 61.7f) * Scale.X), (int)(Height * Scale.Y)), null, Tint, 0, Vector2.Zero, Flip, Depth);
            g.Draw(RightEnd, new Rectangle((int)(X + (Width - 32) * Scale.X), (int)Y, (int)(32.5f * Scale.X), (int)(Height * Scale.Y)), null, Tint, 0, Vector2.Zero, Flip, Depth);
            g.DrawString(Font, Message, Center, Tint, 0, Font.MeasureString(Message) / 2, FontScale * Scale, Flip, Depth);
        }
    }
}
