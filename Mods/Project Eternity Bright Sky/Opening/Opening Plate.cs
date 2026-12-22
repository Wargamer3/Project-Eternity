using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A picture the opening's models wear that the game pastes parts of another over each tick (MoveImageTest): a character's face with its
    /// eyes and mouth, or a surface that scrolls, its seam moving over the picture pasted.
    /// </summary>
    public class OpeningPlate
    {
        private const float ScrollStart = 126f;
        private const float ScrollStep = 0.5f;

        public readonly string PictureName;
        private readonly MonsterTextureCanvas Canvas;
        private readonly MonsterPicture Strip;
        private float Scroll;

        /// <summary>
        /// Base: the picture as the models wear it. Strip: the one the parts come from.
        /// </summary>
        public OpeningPlate(string PictureName, MonsterPicture Base, MonsterPicture Strip)
        {
            this.PictureName = PictureName;
            this.Strip = Strip;
            Canvas = new MonsterTextureCanvas(PictureName, Base, new List<int>());
            Scroll = 0f;
        }

        public Texture2D GetTexture(GraphicsDevice g)
        {
            if (Canvas.Texture == null)
            {
                Canvas.Upload(g);
            }

            return Canvas.Texture;
        }

        public void Begin()
        {
            Canvas.BeginPaint();
        }

        /// <summary>
        /// A part of the strip at a place of the plate; what falls outside either is left out.
        /// </summary>
        public void Paste(Rectangle Source, int X, int Y)
        {
            int Left = Math.Max(0, Math.Max(-X, -Source.X));
            int Top = Math.Max(0, Math.Max(-Y, -Source.Y));
            int Right = Math.Min(Source.Width, Math.Min(Canvas.BasePicture.Width - X, Strip.Width - Source.X));
            int Bottom = Math.Min(Source.Height, Math.Min(Canvas.BasePicture.Height - Y, Strip.Height - Source.Y));
            if (Right <= Left || Bottom <= Top)
            {
                return;
            }

            int RowLength = (Right - Left) * MonsterPicture.BytesPerPixel;
            for (int R = Top; R < Bottom; ++R)
            {
                int From = ((Source.Y + R) * Strip.Width + Source.X + Left) * MonsterPicture.BytesPerPixel;
                int To = ((Y + R) * Canvas.BasePicture.Width + X + Left) * MonsterPicture.BytesPerPixel;
                Array.Copy(Strip.ArrayPixel, From, Canvas.ArrayPixel, To, RowLength);
            }

            Canvas.AddDrawnArea(new Rectangle(X + Left, Y + Top, Right - Left, Bottom - Top));
        }

        public void End(GraphicsDevice g)
        {
            Canvas.Upload(g);
        }

        /// <summary>
        /// ScrollTexture: the seam goes down half a row a tick, the strip's rows from it on at the plate's top and those before it under them.
        /// </summary>
        public void StepScrollDown(GraphicsDevice g)
        {
            StepSeam();
            int Seam = (int)Scroll;
            int Size = Canvas.BasePicture.Height;
            Begin();
            Paste(new Rectangle(0, Seam, Canvas.BasePicture.Width, Size - Seam), 0, 0);
            Paste(new Rectangle(0, 0, Canvas.BasePicture.Width, Seam), 0, Size - Seam);
            End(g);
        }

        private void StepSeam()
        {
            if (Scroll <= 0f)
            {
                Scroll = ScrollStart;
            }
            else
            {
                Scroll -= ScrollStep;
            }
        }

        public void Release()
        {
            if (Canvas.Texture != null)
            {
                Canvas.Texture.Dispose();
                Canvas.Texture = null;
            }
        }
    }
}
