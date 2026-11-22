using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChooseBookCoverScreen : GameScreen
    {
        private readonly CardBook Book;
        private readonly Texture2D[] ArrayPreview;
        private Texture2D Pixel;
        private SpriteFont Font;
        public int SelectedIndex;

        public ChooseBookCoverScreen(CardBook Book)
        {
            ArrayPreview = new Texture2D[BookCovers.Available.Count];
            this.Book = Book ?? throw new ArgumentNullException(nameof(Book));
            SelectedIndex = BookCovers.GetSelectedIndex(Book.BookModel);
            RequireFocus = true;
            RequireDrawFocus = false;
        }

        public override void Load()
        {
            try
            {
                Font = Content.Load<SpriteFont>("Fonts/Arial12");
                Pixel = new Texture2D(GraphicsDevice, 1, 1);
                Pixel.SetData(new[] { Color.White });
                for (int P = 0; P < ArrayPreview.Length; P++)
                {
                    using FileStream Stream = File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, BookCovers.Available[P].SurfacePath(10))));
                    ArrayPreview[P] = Texture2D.FromStream(GraphicsDevice, Stream);
                }
            }
            catch
            {
                Unload();
                throw;
            }
        }

        public void SelectIndex(int Index)
        {
            if (Index < 0 || Index >= BookCovers.Available.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }

            SelectedIndex = Index;
        }

        public void ConfirmSelection()
        {
            BookCovers.Select(Book, SelectedIndex + 1);
            RemoveScreen(this);
        }

        public void CancelSelection()
        {
            RemoveScreen(this);
        }

        private int Gap
        {
            get
            {
                return Math.Max(8, Constants.Width / 80);
            }
        }
        private int SurfaceSize
        {
            get
            {
                return Math.Max(32, Math.Min((Constants.Width - Gap * 8) / 5, (Constants.Height - 150) / 2 - 24));
            }
        }
        public Rectangle CoverBounds(int Index)
        {
            if (Index < 0 || Index >= ArrayPreview.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }

            int Left = (Constants.Width - (SurfaceSize * 5 + Gap * 4)) / 2;
            return new Rectangle(Left + Index % 5 * (SurfaceSize + Gap), 62 + Index / 5 * (SurfaceSize + 32), SurfaceSize, SurfaceSize);
        }
        private Rectangle ApplyBounds
        {
            get
            {
                return new Rectangle(Constants.Width / 2 - 128, Constants.Height - 54, 120, 34);
            }
        }
        private Rectangle CancelBounds
        {
            get
            {
                return new Rectangle(Constants.Width / 2 + 8, Constants.Height - 54, 120, 34);
            }
        }

        public override void Update(GameTime GameTime)
        {
            Microsoft.Xna.Framework.Point Mouse = MouseHelper.MouseStateCurrent.Position;
            if (MouseHelper.MouseMoved())
            {
                for (int P = 0; P < ArrayPreview.Length; P++)
                {
                    if (CoverBounds(P).Contains(Mouse))
                    {
                        SelectIndex(P);
                    }
                }
            }

            if (MouseHelper.InputLeftButtonPressed())
            {
                if (ApplyBounds.Contains(Mouse))
                {
                    ConfirmSelection();
                    return;
                }

                if (CancelBounds.Contains(Mouse))
                {
                    CancelSelection();
                    return;
                }

                for (int P = 0; P < ArrayPreview.Length; P++)
                {
                    if (CoverBounds(P).Contains(Mouse))
                    {
                        SelectIndex(P);
                    }
                }
            }

            if (InputHelper.InputCancelPressed())
            {
                CancelSelection();
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                ConfirmSelection();
                return;
            }

            if (InputHelper.InputLeftPressed())
            {
                SelectIndex((SelectedIndex + ArrayPreview.Length - 1) % ArrayPreview.Length);
            }
            else if (InputHelper.InputRightPressed())
            {
                SelectIndex((SelectedIndex + 1) % ArrayPreview.Length);
            }
            else if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                SelectIndex((SelectedIndex + 5) % ArrayPreview.Length);
            }
        }

        private void DrawLabel(CustomSpriteBatch Batch, string Text, Rectangle Bounds, Color Color)
        {
            Vector2 Size = Font.MeasureString(Text);
            Batch.DrawString(Font, Text, new Vector2(Bounds.Center.X - Size.X / 2, Bounds.Center.Y - Size.Y / 2), Color);
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            Batch.Draw(Pixel, new Rectangle(0, 0, Constants.Width, Constants.Height), new Color(18, 22, 28, 245));
            DrawLabel(Batch, "Choose book cover", new Rectangle(0, 14, Constants.Width, 30), Color.White);
            for (int P = 0; P < ArrayPreview.Length; P++)
            {
                Rectangle Bounds = CoverBounds(P);
                Batch.Draw(Pixel, new Rectangle(Bounds.X - 3, Bounds.Y - 3, Bounds.Width + 6, Bounds.Height + 6), P == SelectedIndex ? Color.Gold : new Color(70, 76, 84));
                Batch.Draw(ArrayPreview[P], Bounds, Color.White);
                DrawLabel(Batch, BookCovers.Available[P].Name, new Rectangle(Bounds.X, Bounds.Bottom + 4, Bounds.Width, 22), Color.White);
            }
            Batch.Draw(Pixel, ApplyBounds, new Color(50, 90, 120));
            Batch.Draw(Pixel, CancelBounds, new Color(55, 60, 70));
            DrawLabel(Batch, "Apply", ApplyBounds, Color.White);
            DrawLabel(Batch, "Cancel", CancelBounds, Color.White);
        }

        public override void Unload()
        {
            foreach (Texture2D Preview in ArrayPreview)
            {
                Preview?.Dispose();
            }

            Array.Clear(ArrayPreview, 0, ArrayPreview.Length);
            Pixel?.Dispose();
            Pixel = null;
        }
    }
}
