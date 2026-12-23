using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseBookScreen : GameScreen
    {
        #region Ressources

        private CardSymbols Symbols;
        private IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;

        private LobbyMenuList BookList;
        private bool ShowsProfile;

        public ChooseBookScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            BookList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            FillBookRows();
            BookList.SelectRow(Math.Max(0, ActivePlayer.Inventory.RootBookContainer.ListBook.IndexOf(ActivePlayer.Inventory.ActiveBook)));
        }

        private void FillBookRows()
        {
            BookList.ListRow.Clear();
            foreach (CardBook ListedBook in ActivePlayer.Inventory.RootBookContainer.ListBook)
            {
                BookList.ListRow.Add(ListedBook.BookName);
            }

            BookList.ListRow.Add("New");
            BookList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            FillBookRows();
            BookList.Update(gameTime);

            List<CardBook> ListBook = ActivePlayer.Inventory.RootBookContainer.ListBook;
            if (InputHelper.InputConfirmPressed())
            {
                if (BookList.CursorIndex < ListBook.Count)
                {
                    PushScreen(new EditBookScreen(Symbols, Icons, ActivePlayer, ListBook[BookList.CursorIndex]));
                }
                else if (BookList.CursorIndex == ListBook.Count)
                {
                    PushScreen(new CreateBookScreen(Symbols, Icons, ActivePlayer, this));
                }
                else
                {
                    RemoveScreen(this);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsProfile = !ShowsProfile;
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

            g.DrawString(fntOxanimumBoldTitle, "BOOK EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, ActivePlayer.Name, ActivePlayer.Inventory.ActiveBook);

            BookList.Draw(g);

            List<CardBook> ListBook = ActivePlayer.Inventory.RootBookContainer.ListBook;
            if (BookList.CursorIndex < ListBook.Count)
            {
                CardBook ShownBook = ListBook[BookList.CursorIndex];
                if (ShowsProfile)
                {
                    SorcererStreetInventoryScreen.DrawBookProfile(g, sprExtraFrame, fntMenuText, "Book Information", ShownBook);
                }
                else
                {
                    SorcererStreetInventoryScreen.DrawBookInformation(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, ShownBook);
                }
            }

            float BottomY = (int)(2008 * Ratio);
            g.DrawString(fntOxanimumRegular, "Choose a book", new Vector2((int)(212 * Ratio), BottomY), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
