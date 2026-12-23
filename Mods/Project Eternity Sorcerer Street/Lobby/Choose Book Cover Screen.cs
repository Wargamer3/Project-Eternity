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
        private const int FrontSurface = 10;
        private const int PreviewX = 2300;
        private const int PreviewY = 400;
        private const int PreviewWidth = 1040;
        private const int PreviewHeight = 1300;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private readonly CardBook Book;
        private readonly Player CoverOwner;
        private readonly List<BookCovers.Cover> ListUnlockedCover;
        private readonly List<Texture2D> ListCoverPicture;
        private LobbyMenuList MenuList;

        public ChooseBookCoverScreen(CardBook Book, Player CoverOwner)
        {
            ListUnlockedCover = BookCoverUnlocks.GetUnlockedBookCovers(CoverOwner);
            ListCoverPicture = new List<Texture2D>(ListUnlockedCover.Count);
            this.Book = Book;
            this.CoverOwner = CoverOwner;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            MenuList = new LobbyMenuList(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), fntOxanimumRegular);
            BookCovers.Cover EquippedCover = BookCovers.GetCover(Book.BookModel);
            foreach (BookCovers.Cover UnlockedCover in ListUnlockedCover)
            {
                if (UnlockedCover.Model == EquippedCover.Model)
                {
                    MenuList.SetEquippedRow(MenuList.ListRow.Count);
                    MenuList.CursorIndex = MenuList.ListRow.Count;
                }

                MenuList.ListRow.Add(UnlockedCover.Name);
                ListCoverPicture.Add(Content.Load<Texture2D>(UnlockedCover.SurfacePath(FrontSurface)));
            }

            MenuList.ListRow.Add("Return");
            MenuList.SelectRow(MenuList.CursorIndex);
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (MenuList.CursorIndex < ListUnlockedCover.Count)
                {
                    Book.BookModel = ListUnlockedCover[MenuList.CursorIndex].Model;
                    Book.LastModification = DateTime.Now;
                    CoverOwner.SaveLocally();
                }

                RemoveScreen(this);
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "CHANGE BOOK COVER", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, CoverOwner.Name, Book);

            MenuList.Draw(g);

            string HelpText = "Return to the book menu";
            if (MenuList.CursorIndex < ListUnlockedCover.Count)
            {
                HelpText = "Choose book cover";
                Rectangle PreviewRectangle = new Rectangle((int)(PreviewX * Ratio), (int)(PreviewY * Ratio), (int)(PreviewWidth * Ratio), (int)(PreviewHeight * Ratio));
                g.Draw(ListCoverPicture[MenuList.CursorIndex], PreviewRectangle, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Equip", "Return", ColorText);
        }
    }
}
