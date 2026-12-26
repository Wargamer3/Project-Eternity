using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditBookCardListScreen : GameScreen
    {
        private enum FinishSteps { Editing, AskingResult, AskingExitOverLimit }

        private const int EndTileIndex = 12;
        private const int FirstBookCardCell = 14;
        private const int MaximumSavedCardCount = 60;
        private const int ReflectChoice = 0;
        private const int DiscardChoice = 1;
        private const int ReturnChoice = 2;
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
        private readonly CardBook EditedBook;
        private readonly CardBook WorkingBook;

        private LobbyCardGrid CardGrid;
        private CardFolderGrid CollectionCardGrid;
        private VisibleCardIllustrations CardIllustrations;
        private LobbyQuestionBox QuestionBox;
        private FinishSteps FinishStep;
        private bool ShowsInformation = true;

        public EditBookCardListScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, CardBook EditedBook)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBook = EditedBook;

            WorkingBook = new CardBook(EditedBook, EditedBook.BookName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            CardGrid = new LobbyCardGrid();
            CardGrid.CellCount = FirstBookCardCell + WorkingBook.ListCard.Count;
            CollectionCardGrid = new CardFolderGrid(Content);
            CardIllustrations = new VisibleCardIllustrations(Content);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);
            CardGrid.CellCount = FirstBookCardCell + WorkingBook.ListCard.Count;
            CardIllustrations.Update(WorkingBook.ListCard, Math.Max(0, CardGrid.GetFirstVisibleCell() - FirstBookCardCell), Math.Max(0, CardGrid.GetLastVisibleCell() - FirstBookCardCell));

            switch (FinishStep)
            {
                case FinishSteps.Editing:
                    UpdateEditing(gameTime);
                    break;

                case FinishSteps.AskingResult:
                    QuestionBox.Update();
                    if (QuestionBox.ChosenIndex == ReflectChoice)
                    {
                        EditedBook.ReplaceCards(WorkingBook);
                        EditedBook.LastModification = DateTime.Now;
                        CloseEditor();
                    }
                    else if (QuestionBox.ChosenIndex == DiscardChoice)
                    {
                        CloseEditor();
                    }
                    else if (QuestionBox.ChosenIndex == ReturnChoice)
                    {
                        FinishStep = FinishSteps.Editing;
                    }
                    break;

                case FinishSteps.AskingExitOverLimit:
                    QuestionBox.Update();
                    if (QuestionBox.ChosenIndex == YesChoice)
                    {
                        CloseEditor();
                    }
                    else if (QuestionBox.ChosenIndex == NoChoice)
                    {
                        FinishStep = FinishSteps.Editing;
                    }
                    break;
            }
        }

        private void UpdateEditing(GameTime gameTime)
        {
            CardGrid.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (CardGrid.CursorIndex < EndTileIndex)
                {
                    BookCollectionScreen.Filters ChosenFilter = (BookCollectionScreen.Filters)CardGrid.CursorIndex;
                    PushScreen(new BookCollectionScreen(Symbols, Icons, ActivePlayer, WorkingBook, CollectionCardGrid, ChosenFilter, GetCellHelp(CardGrid.CursorIndex)));
                }
                else if (CardGrid.CursorIndex == EndTileIndex)
                {
                    AskEditResult();
                }
                else if (CardGrid.CursorIndex >= FirstBookCardCell)
                {
                    PushScreen(new EditBookCardScreen(ActivePlayer, WorkingBook, WorkingBook.ListCard[CardGrid.CursorIndex - FirstBookCardCell]));
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                AskEditResult();
            }
            else if (InputHelper.InputCommand1Pressed())
            {
                PushScreen(new SortBookCardsScreen(WorkingBook, this));
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsInformation = !ShowsInformation;
            }
        }

        private void AskEditResult()
        {
            if (WorkingBook.TotalCards > MaximumSavedCardCount)
            {
                QuestionBox.Ask("Your card count exceeds 60,\nso changes cannot be saved.\nExit without saving?", NoChoice);
                QuestionBox.ListChoice.Add("Yes");
                QuestionBox.ListChoice.Add("No");
                FinishStep = FinishSteps.AskingExitOverLimit;
                return;
            }

            QuestionBox.Ask("What would you like to do\nwith the edit results?", ReturnChoice);
            QuestionBox.ListChoice.Add("Reflect");
            QuestionBox.ListChoice.Add("Discard (Edit results will be lost)");
            QuestionBox.ListChoice.Add("Return to book editing");
            FinishStep = FinishSteps.AskingResult;
        }

        private void CloseEditor()
        {
            ActivePlayer.SaveLocally();
            RemoveScreen(this);
        }

        private string GetCellHelp(int CellIndex)
        {
            switch (CellIndex)
            {
                case 0:
                    return "Select from all creatures";

                case 1:
                    return "Select from neutral creatures";

                case 2:
                    return "Select from fire creatures";

                case 3:
                    return "Select from water creatures";

                case 4:
                    return "Select from earth creatures";

                case 5:
                    return "Select from air creatures";

                case 6:
                    return "Select from multi-element creatures";

                case 7:
                    return "Select from items";

                case 8:
                    return "Select from spells";

                case 9:
                    return "Select from newly-acquired cards";

                case 10:
                    return "Select from all cards";

                case 11:
                    return "Select from the catalog";

                case EndTileIndex:
                    return "Finish editing this book";

                default:
                    if (CellIndex >= FirstBookCardCell)
                    {
                        return WorkingBook.ListCard[CellIndex - FirstBookCardCell].Card.GetNameWithSeries();
                    }

                    return string.Empty;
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
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, ActivePlayer.Name, WorkingBook);

            for (int C = CardGrid.GetFirstVisibleCell(); C < CardGrid.GetLastVisibleCell(); ++C)
            {
                Rectangle Cell = CardGrid.GetCellRectangle(C, Ratio);
                if (C <= EndTileIndex)
                {
                    DrawTile(g, C, Cell, Ratio);
                }
                else if (C >= FirstBookCardCell)
                {
                    CardInfo BookCard = WorkingBook.ListCard[C - FirstBookCardCell];
                    g.Draw(CardIllustrations.GetIllustration(BookCard.CardSkin), Cell, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                    DrawCardCount(g, fntMenuText, BookCard.QuantityOwned.ToString(), Cell, Ratio);
                }
            }

            CardGrid.DrawCursorAndScrollbar(g);

            if (ShowsInformation)
            {
                SorcererStreetInventoryScreen.DrawBookInformationSmall(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, WorkingBook);
            }

            g.DrawString(fntOxanimumRegular, GetCellHelp(CardGrid.CursorIndex), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            float HintX = SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "End", ColorText);
            SorcererStreetInventoryScreen.DrawNextHint(g, fntMenuText, MenuHelper.ButtonHints.Command, "Card sorting", HintX, ColorText);

            if (FinishStep != FinishSteps.Editing)
            {
                QuestionBox.Draw(g);
            }
        }

        private void DrawTile(CustomSpriteBatch g, int TileIndex, Rectangle Cell, float Ratio)
        {
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            g.Draw(sprPixel, Cell, null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);

            Vector2 LabelPosition = new Vector2(Cell.Center.X, Cell.Y + 50 * Ratio);
            Vector2 IconCenter = new Vector2(Cell.Center.X, Cell.Y + Cell.Height * 0.6f);
            switch (TileIndex)
            {
                case 0:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementNeutral, IconCenter + new Vector2(-30, -30) * Ratio, Ratio);
                    DrawTileIcon(g, Symbols.sprElementFire, IconCenter + new Vector2(30, -30) * Ratio, Ratio);
                    DrawTileIcon(g, Symbols.sprElementWater, IconCenter + new Vector2(-30, 30) * Ratio, Ratio);
                    DrawTileIcon(g, Symbols.sprElementEarth, IconCenter + new Vector2(30, 30) * Ratio, Ratio);
                    DrawTileIcon(g, Symbols.sprElementAir, IconCenter + new Vector2(0, 0) * Ratio, Ratio);
                    break;

                case 1:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementNeutral, IconCenter, Ratio);
                    break;

                case 2:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementFire, IconCenter, Ratio);
                    break;

                case 3:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementWater, IconCenter, Ratio);
                    break;

                case 4:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementEarth, IconCenter, Ratio);
                    break;

                case 5:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementAir, IconCenter, Ratio);
                    break;

                case 6:
                    g.DrawStringMiddleAligned(fntMenuText, "Creature", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprElementMulti, IconCenter, Ratio);
                    break;

                case 7:
                    g.DrawStringMiddleAligned(fntMenuText, "Item", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprItemsWeapon, IconCenter, Ratio);
                    break;

                case 8:
                    g.DrawStringMiddleAligned(fntMenuText, "Spell", LabelPosition, Color.White);
                    DrawTileIcon(g, Symbols.sprSpellsMultiple, IconCenter, Ratio);
                    break;

                case 9:
                    g.DrawStringMiddleAligned(fntMenuText, "New", LabelPosition, Color.White);
                    break;

                case 10:
                    g.DrawStringMiddleAligned(fntMenuText, "All", LabelPosition, Color.White);
                    break;

                case 11:
                    g.DrawStringMiddleAligned(fntMenuText, "Catalog", LabelPosition, Color.White);
                    break;

                case EndTileIndex:
                    g.DrawStringMiddleAligned(fntMenuText, "End", LabelPosition, Color.White);
                    break;
            }
        }

        private static void DrawTileIcon(CustomSpriteBatch g, Texture2D sprIcon, Vector2 IconCenter, float Ratio)
        {
            float IconSize = 64 * Ratio;
            g.Draw(sprIcon, new Rectangle((int)(IconCenter.X - IconSize / 2), (int)(IconCenter.Y - IconSize / 2), (int)IconSize, (int)IconSize), Color.White);
        }

        public static void DrawCardCount(CustomSpriteBatch g, SpriteFont CountFont, string CountText, Rectangle Cell, float Ratio)
        {
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            Vector2 CountSize = CountFont.MeasureString(CountText);
            int BoxWidth = (int)(CountSize.X + 24 * Ratio);
            int BoxHeight = (int)(CountSize.Y + 8 * Ratio);
            Rectangle CountBox = new Rectangle(Cell.Center.X - BoxWidth / 2, Cell.Bottom - BoxHeight / 2, BoxWidth, BoxHeight);
            g.Draw(GameScreen.sprPixel, CountBox, null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.1f);
            g.DrawStringCentered(CountFont, CountText, CountBox.Center.ToVector2(), ColorText);
        }
    }
}
