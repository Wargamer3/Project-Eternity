using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The layout clock is independent of the ability's battle hold.</summary>
    public sealed class BattleDrawMessage : IDisposable
    {
        public const int StartFrame = 60;
        public const int Duration = 75;
        public const string Text = "Drew 1 Card";
        private const int SuppressionHoldFrames = 60;
        public int RemainingFrames;
        public string Message;
        public bool OnRight;
        public bool OnBothSides;
        private Texture2D Middle, Right, Left;
        public bool Visible
        {
            get
            {
                return RemainingFrames > 0;
            }
        }
        public bool HoldsBattleEntry
        {
            get
            {
                return OnBothSides && RemainingFrames > Duration - SuppressionHoldFrames;
            }
        }

        public void Show(bool OnRight)
        {
            Show(Text, OnRight);
        }
        public void Show(string Message, bool OnRight)
        {
            this.Message = Message;
            this.OnRight = OnRight;
            OnBothSides = false;
            RemainingFrames = Duration;
        }

        internal void ShowSuppression(BattleSuppressionState Suppression, bool EndBattleEffectsAllowed)
        {
            if (!Suppression.BattleEffectsAllowed)
            {
                Show("In-Battle Abilities Nullified", false);
            }
            else if (!EndBattleEffectsAllowed)
            {
                Show("Battle End Abilities Nullified", false);
            }
            else
            {
                return;
            }

            OnBothSides = true;
        }
        public void Update()
        {
            if (RemainingFrames > 0)
            {
                RemainingFrames--;
            }
        }
        public static Vector2 NativeAnchor(bool Right)
        {
            if (Right)
            {
                return new Vector2(931, 410);
            }
            return new Vector2(347, 410);
        }
        public void Draw(CustomSpriteBatch Batch, SpriteFont Font, ContentManager Content)
        {
            if (!Visible || Font == null)
            {
                return;
            }

            if (Middle == null)
            {
                try
                {
                    Middle = Load(Batch.GraphicsDevice, Content, "Middle");
                    Right = Load(Batch.GraphicsDevice, Content, "Right");
                    Left = Load(Batch.GraphicsDevice, Content, "Left");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            DrawSide(Batch, Font, OnRight);
            if (OnBothSides)
            {
                DrawSide(Batch, Font, true);
            }
        }

        private void DrawSide(CustomSpriteBatch Batch, SpriteFont Font, bool RightSide)
        {
            // RSL positions use the native 1280x720 canvas. Use the host font at
            // the native 32-unit text height; the original font metrics are unknown.
            Vector2 Scale = new Vector2(Constants.Width / 1280f, Constants.Height / 720f);
            Vector2 Anchor = NativeAnchor(RightSide) * Scale;
            float FontScale = 32f / Font.LineSpacing;
            Vector2 TextSize = Font.MeasureString(Message) * FontScale;
            float Width = ((int)(TextSize.X + 110) & 0xfffffe) + 1.5f;
            float Height = TextSize.Y + 30;
            float X = Anchor.X - (TextSize.X / 2 + 50) * Scale.X;
            float Y = Anchor.Y - (TextSize.Y / 2 + 15) * Scale.Y;
            Batch.Draw(Left, new Rectangle((int)X, (int)Y, (int)(32.5f * Scale.X), (int)(Height * Scale.Y)), Color.White);
            Batch.Draw(Middle, new Rectangle((int)(X + 31 * Scale.X), (int)Y, (int)((Width - 61.7f) * Scale.X), (int)(Height * Scale.Y)), Color.White);
            Batch.Draw(Right, new Rectangle((int)(X + (Width - 32) * Scale.X), (int)Y, (int)(32.5f * Scale.X), (int)(Height * Scale.Y)), Color.White);
            Batch.DrawString(Font, Message, Anchor, Color.White, 0, Font.MeasureString(Message) / 2, FontScale * Scale, SpriteEffects.None, 0);
        }
        private static Texture2D Load(GraphicsDevice Device, ContentManager Content, string Part)
        {
            FileStream Stream = File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, "Sorcerer Street", "Battle Messages", Part + ".png")));
            Texture2D Texture;
            try
            {
                Texture = Texture2D.FromStream(Device, Stream);
            }
            finally
            {
                Stream.Dispose();
            }
            try
            {
                Color[] Pixels = new Color[Texture.Width * Texture.Height];
                Texture.GetData(Pixels);
                for (int P = 0; P < Pixels.Length; P++)
                {
                    Pixels[P] = Color.FromNonPremultiplied(Pixels[P].ToVector4());
                }
                Texture.SetData(Pixels);
                return Texture;
            }
            catch
            {
                Texture.Dispose();
                throw;
            }
        }
        public void Dispose()
        {
            RemainingFrames = 0;
            if (Middle != null)
            {
                Middle.Dispose();
            }
            if (Right != null)
            {
                Right.Dispose();
            }
            if (Left != null)
            {
                Left.Dispose();
            }
            Middle = null;
            Right = null;
            Left = null;
        }
    }
}
