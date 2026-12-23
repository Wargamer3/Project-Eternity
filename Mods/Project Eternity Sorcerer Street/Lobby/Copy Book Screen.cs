using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CopyBookScreen : GameScreen
    {
        private enum CopySteps { ChoosingDestination, Naming, ConfirmingOverwrite }

        private const int YesChoice = 0;
        private const int NoChoice = 1;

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
        private readonly CardBook SourceBook;
        private readonly List<CardBook> ListDestinationBook;

        private LobbyMenuList DestinationList;
        private LobbyQuestionBox QuestionBox;
        private LobbyNamePrompt NamePrompt;
        private CopySteps CopyStep;
        private bool ShowsProfile;

        public CopyBookScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, CardBook SourceBook)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.SourceBook = SourceBook;

            ListDestinationBook = new List<CardBook>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            DestinationList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            FillDestinationRows();
        }

        private void FillDestinationRows()
        {
            ListDestinationBook.Clear();
            DestinationList.ListRow.Clear();
            foreach (CardBook OwnedBook in ActivePlayer.Inventory.RootBookContainer.ListBook)
            {
                if (OwnedBook != SourceBook)
                {
                    ListDestinationBook.Add(OwnedBook);
                    DestinationList.ListRow.Add(OwnedBook.BookName);
                }
            }

            DestinationList.ListRow.Add("New");
            DestinationList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            switch (CopyStep)
            {
                case CopySteps.ChoosingDestination:
                    UpdateDestinationChoice(gameTime);
                    break;

                case CopySteps.Naming:
                    UpdateCopyName();
                    break;

                case CopySteps.ConfirmingOverwrite:
                    UpdateOverwriteConfirmation();
                    break;
            }
        }

        private void UpdateDestinationChoice(GameTime gameTime)
        {
            DestinationList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (DestinationList.CursorIndex < ListDestinationBook.Count)
                {
                    CardBook DestinationBook = ListDestinationBook[DestinationList.CursorIndex];
                    QuestionBox.Ask("Overwrite \"" + DestinationBook.BookName + "\"\nwith a copy of \"" + SourceBook.BookName + "\"?", NoChoice);
                    QuestionBox.ListChoice.Add("Yes");
                    QuestionBox.ListChoice.Add("No");
                    CopyStep = CopySteps.ConfirmingOverwrite;
                }
                else if (DestinationList.CursorIndex == ListDestinationBook.Count)
                {
                    string DefaultName = ActivePlayer.Inventory.GetUnusedBookName(SourceBook.BookName, 2);
                    NamePrompt = new LobbyNamePrompt(CreateBookScreen.BookNameKeyboardTitle, "Enter a name for this copied book.", CreateBookScreen.BookNameConfirmationText, ActivePlayer.Inventory.GetUsedBookNames(null), DefaultName, QuestionBox);
                    CopyStep = CopySteps.Naming;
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
                CardBook CopiedBook = new CardBook(SourceBook, NamePrompt.ChosenName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                ActivePlayer.Inventory.AddBook(CopiedBook);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (NamePrompt.IsCancelled())
            {
                CopyStep = CopySteps.ChoosingDestination;
            }
        }

        private void UpdateOverwriteConfirmation()
        {
            QuestionBox.Update();

            if (QuestionBox.ChosenIndex == YesChoice)
            {
                CardBook DestinationBook = ListDestinationBook[DestinationList.CursorIndex];
                CardBook CopiedBook = new CardBook(SourceBook, DestinationBook.BookName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                ActivePlayer.Inventory.ReplaceBook(DestinationBook, CopiedBook);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (QuestionBox.ChosenIndex == NoChoice)
            {
                CopyStep = CopySteps.ChoosingDestination;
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
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, ActivePlayer.Name, SourceBook);

            DestinationList.Draw(g);

            if (DestinationList.CursorIndex < ListDestinationBook.Count)
            {
                CardBook ShownBook = ListDestinationBook[DestinationList.CursorIndex];
                if (ShowsProfile)
                {
                    SorcererStreetInventoryScreen.DrawBookProfile(g, sprExtraFrame, fntMenuText, "Book Information", ShownBook);
                }
                else
                {
                    SorcererStreetInventoryScreen.DrawBookInformation(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, ShownBook);
                }
            }

            g.DrawString(fntOxanimumRegular, "Choose copy destination", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);

            if (CopyStep == CopySteps.Naming)
            {
                NamePrompt.Draw(g);
            }
            else if (CopyStep == CopySteps.ConfirmingOverwrite)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
