using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseAIBookScreen : GameScreen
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
        private readonly Bot EditedBot;
        private readonly List<CardBook> ListBook;

        private LobbyMenuList BookList;
        private bool ShowsProfile;

        public ChooseAIBookScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot EditedBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;

            ListBook = new List<CardBook>();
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
        }

        private void FillBookRows()
        {
            ListBook.Clear();
            BookList.ListRow.Clear();
            foreach (CardBook OwnedBook in EditedBot.DicOwnedBook.Values)
            {
                ListBook.Add(OwnedBook);
                BookList.ListRow.Add(OwnedBook.BookName);
            }

            BookList.ListRow.Add("Add a Normal Book");
            BookList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            FillBookRows();
            BookList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (BookList.CursorIndex < ListBook.Count)
                {
                    PushScreen(new EditAIBookScreen(Symbols, Icons, ActivePlayer, EditedBot, ListBook[BookList.CursorIndex]));
                }
                else if (BookList.CursorIndex == ListBook.Count)
                {
                    PushScreen(new CopyBookToAIScreen(Symbols, Icons, ActivePlayer, EditedBot));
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

        private string GetChoiceHelp()
        {
            if (BookList.CursorIndex < ListBook.Count)
            {
                return "Edit this AI's book";
            }

            if (BookList.CursorIndex == ListBook.Count)
            {
                return "Select a normal book and copy it as an AI book";
            }

            return "Return to AI editing";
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

            g.DrawString(fntOxanimumBoldTitle, "AI EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, EditedBot.Name, EditedBot.ActiveBook);

            BookList.Draw(g);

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

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
