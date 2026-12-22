using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CopyBookToAIScreen : GameScreen
    {
        public const string AIBookNameKeyboardTitle = "AI Book Name";
        public const string AIBookNameConfirmationText = "This AI book's name will be";

        #region Ressources

        private readonly CardSymbols Symbols;
        private readonly IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly List<CardBook> ListSourceBook;

        private LobbyMenuList SourceList;
        private LobbyNamePrompt NamePrompt;
        private bool ShowsProfile;

        public CopyBookToAIScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot EditedBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;

            ListSourceBook = new List<CardBook>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            SourceList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            foreach (CardBook OwnedBook in ActivePlayer.Inventory.RootBookContainer.ListBook)
            {
                ListSourceBook.Add(OwnedBook);
                SourceList.ListRow.Add(OwnedBook.BookName);
            }

            SourceList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (NamePrompt != null)
            {
                UpdateCopyName();
                return;
            }

            SourceList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (SourceList.CursorIndex < ListSourceBook.Count)
                {
                    CardBook SourceBook = ListSourceBook[SourceList.CursorIndex];
                    string DefaultName = SourceBook.BookName;
                    if (EditedBot.DicOwnedBook.ContainsKey(DefaultName))
                    {
                        DefaultName = EditedBot.GetUnusedBookName(SourceBook.BookName, 2);
                    }

                    NamePrompt = new LobbyNamePrompt(AIBookNameKeyboardTitle, "Enter a name for this AI book.", AIBookNameConfirmationText, EditedBot.GetUsedBookNames(null), DefaultName, new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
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

        private void UpdateCopyName()
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                CardBook SourceBook = ListSourceBook[SourceList.CursorIndex];
                EditedBot.AddBook(new CardBook(SourceBook, NamePrompt.ChosenName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
                RemoveScreen(this);
            }
            else if (NamePrompt.IsCancelled())
            {
                NamePrompt = null;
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

            g.DrawString(fntOxanimumBoldTitle, "AI EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            g.DrawStringMiddleAligned(fntMenuText, "Copy to " + EditedBot.Name + "'s book", new Vector2(Constants.Width / 2, (int)(80 * Ratio)), ColorText);

            SourceList.Draw(g);

            if (SourceList.CursorIndex < ListSourceBook.Count)
            {
                CardBook ShownBook = ListSourceBook[SourceList.CursorIndex];
                if (ShowsProfile)
                {
                    SorcererStreetInventoryScreen.DrawBookProfile(g, sprExtraFrame, fntMenuText, "Book Information", ShownBook);
                }
                else
                {
                    SorcererStreetInventoryScreen.DrawBookInformation(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, ShownBook);
                }
            }

            g.DrawString(fntOxanimumRegular, "Select a normal book and copy it as an AI book", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);

            if (NamePrompt != null)
            {
                NamePrompt.Draw(g);
            }
        }
    }
}
