using System;
using System.Collections.Generic;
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
        private readonly Player CoverOwner;
        private readonly List<BookCovers.Cover> ListUnlockedCover;
        private readonly Texture2D[] ArrayPreview;
        private Texture2D Pixel;
        private SpriteFont Font;
        public int SelectedIndex;

        public ChooseBookCoverScreen(CardBook Book, Player CoverOwner)
        {
            ListUnlockedCover = BookCoverUnlocks.GetUnlockedBookCovers(CoverOwner);
            ArrayPreview = new Texture2D[ListUnlockedCover.Count];
            this.Book = Book;
            this.CoverOwner = CoverOwner;
            SelectedIndex = 0;
            for (int C = 0; C < ListUnlockedCover.Count; C++)
            {
                if (ListUnlockedCover[C].Model == Book.BookModel)
                {
                    SelectedIndex = C;
                }
            }

            RequireFocus = true;
            RequireDrawFocus = false;
        }

        public override void Load()
        {
            Font = Content.Load<SpriteFont>("Fonts/Arial12");
            Pixel = new Texture2D(GraphicsDevice, 1, 1);
            Pixel.SetData(new[] { Color.White });
            for (int P = 0; P < ArrayPreview.Length; P++)
            {
                ArrayPreview[P] = Content.Load<Texture2D>(ListUnlockedCover[P].SurfacePath(10));
            }
        }

        public void SelectIndex(int Index)
        {
            SelectedIndex = Index;
        }

        public void ConfirmSelection()
        {
            BookCovers.Select(Book, BookCovers.GetSelectedIndex(ListUnlockedCover[SelectedIndex].Model) + 1);
            Book.LastModification = DateTime.Now;
            CoverOwner.SaveLocally();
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

        public override void Update(GameTime gameTime)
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
            else if (InputHelper.InputDownPressed())
            {
                SelectIndex((SelectedIndex + 5) % ArrayPreview.Length);
            }
            else if (InputHelper.InputUpPressed())
            {
                SelectIndex((SelectedIndex + ArrayPreview.Length - 5 % ArrayPreview.Length) % ArrayPreview.Length);
            }
        }

        private void DrawLabel(CustomSpriteBatch g, string Text, Rectangle Bounds, Color Color)
        {
            Vector2 Size = Font.MeasureString(Text);
            g.DrawString(Font, Text, new Vector2(Bounds.Center.X - Size.X / 2, Bounds.Center.Y - Size.Y / 2), Color);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.Draw(Pixel, new Rectangle(0, 0, Constants.Width, Constants.Height), new Color(18, 22, 28, 245));
            DrawLabel(g, "Choose book cover", new Rectangle(0, 14, Constants.Width, 30), Color.White);
            for (int P = 0; P < ArrayPreview.Length; P++)
            {
                Rectangle Bounds = CoverBounds(P);
                Color BorderColor = new Color(70, 76, 84);
                if (P == SelectedIndex)
                {
                    BorderColor = Color.Gold;
                }

                g.Draw(Pixel, new Rectangle(Bounds.X - 3, Bounds.Y - 3, Bounds.Width + 6, Bounds.Height + 6), BorderColor);
                g.Draw(ArrayPreview[P], Bounds, Color.White);
                DrawLabel(g, ListUnlockedCover[P].Name, new Rectangle(Bounds.X, Bounds.Bottom + 4, Bounds.Width, 22), Color.White);
            }
            g.Draw(Pixel, ApplyBounds, new Color(50, 90, 120));
            g.Draw(Pixel, CancelBounds, new Color(55, 60, 70));
            DrawLabel(g, "Apply", ApplyBounds, Color.White);
            DrawLabel(g, "Cancel", CancelBounds, Color.White);
        }

        public override void Unload()
        {
            Array.Clear(ArrayPreview, 0, ArrayPreview.Length);
            if (Pixel != null)
            {
                Pixel.Dispose();
            }
            Pixel = null;
        }
    }
}
