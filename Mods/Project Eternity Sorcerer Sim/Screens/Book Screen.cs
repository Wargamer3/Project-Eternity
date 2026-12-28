using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Shows every card a sorcerer owns over the world, and changes how many copies of each go in the book they play with.
    /// </summary>
    public sealed class BookScreen : GameScreen
    {
        private enum LeaveChoices { KeepEditing, UndoChanges }

        public const Keys CompanionKey = Keys.F;

        public static readonly Color RowColor = new Color(44, 38, 60);
        public static readonly Color SelectionColor = new Color(104, 72, 136);
        private static readonly Color BackgroundColor = Color.FromNonPremultiplied(24, 20, 34, 236);
        private static readonly Color BandColor = new Color(24, 20, 34);
        private static readonly Color CursorColor = new Color(255, 214, 110);
        private static readonly Color ReadyColor = new Color(140, 226, 140);
        private static readonly Color MissingColor = new Color(255, 180, 90);
        private static readonly Color FavoriteColor = new Color(255, 196, 60);
        // A card that is not in the book.
        private static readonly Color LeftOutColor = new Color(150, 150, 150);

        // Measured on a screen 1080 pixels high.
        private const int TitleX = 48;
        private const int TitleY = 36;
        private const int GridRight = 1084;
        private const int InfoX = 1170;
        private const int InfoY = 104;
        private const int BookY = 850;
        private const int BookHeight = 132;
        private const int HintY = 1036;
        private const int TitleBandHeight = 88;
        private const int HintBandHeight = 64;
        private const int CursorBorder = 5;
        private const int CursorGrowth = 9;
        private const int FavoriteBorder = 4;
        private const int CountWidth = 78;
        private const int CountHeight = 30;
        private const int PointWidth = 44;
        private const int MarkWidth = 104;
        private const int QuestionWidth = 720;
        private const int QuestionHeight = 200;
        private const int FirstChoiceY = 92;
        private const int ChoiceHeight = 46;

        private readonly Sorcerer BookOwner;
        private readonly BookDraft Draft;
        private readonly PlayerOverseer Reader;
        private readonly string Title;
        // What the window of a card asks the price of a card to. Nothing changes the prices outside of a match.
        private readonly Player PriceReader;
        private readonly List<CollectionCard> ListShownCard;
        private readonly float Ratio;
        private CardFilterTabs FilterTabs;
        private CardGrid Grid;
        private bool IsAskingToLeave;
        private LeaveChoices LeaveChoice;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndAdd;
        private FMODSound sndRemove;
        private FMODSound sndDeny;

        public BookScreen(Sorcerer BookOwner, PlayerOverseer Reader)
        {
            this.BookOwner = BookOwner;
            this.Reader = Reader;
            CardResources.Prepare();
            Draft = new BookDraft(BookOwner);
            Title = "Cards of " + BookOwner.Name;
            PriceReader = new Player(string.Empty, BookOwner.Name, false);
            ListShownCard = new List<CollectionCard>();
            Ratio = Constants.Height / 1080f;
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndAdd = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndRemove = new FMODSound(FMODSystem, "Content/SFX/Cancel.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
            FilterTabs = new CardFilterTabs(fntText);
            Grid = new CardGrid();
            ShowFilteredCards();
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndAdd);
            SoundSystem.ReleaseSound(sndRemove);
            SoundSystem.ReleaseSound(sndDeny);
        }

        // The list stays the same until another tab is chosen: a card whose last copy leaves the book can be put back.
        private void ShowFilteredCards()
        {
            ListShownCard.Clear();
            foreach (CollectionCard OwnedCard in Draft.ListCard)
            {
                if (FilterTabs.IsShown(OwnedCard))
                {
                    ListShownCard.Add(OwnedCard);
                }
            }

            Grid.ShowCells(ListShownCard.Count);
            LoadVisibleCards();
        }

        private void LoadVisibleCards()
        {
            for (int C = Grid.GetFirstVisibleCell(); C < Grid.GetEndVisibleCell(); C++)
            {
                if (ListShownCard[C].Card.sprCard == null)
                {
                    ListShownCard[C].Card.LoadCardAssets(Content);
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (IsAskingToLeave)
            {
                UpdateLeaveQuestion();
                return;
            }

            if (FilterTabs.Update())
            {
                sndMove.Play();
                ShowFilteredCards();
            }

            int PreviousCursorIndex = Grid.CursorIndex;
            Grid.Update(gameTime);
            LoadVisibleCards();
            if (Grid.CursorIndex != PreviousCursorIndex)
            {
                sndMove.Play();
            }

            bool IsCardPointed = Grid.GetPointedCell() >= 0;
            if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || (IsCardPointed && MouseHelper.InputLeftButtonPressed()))
            {
                AddCopy();
            }
            else if (KeyboardHelper.InputCommand1Pressed() || KeyboardHelper.KeyPressed(Keys.Delete) || (IsCardPointed && MouseHelper.InputRightButtonPressed()))
            {
                RemoveCopy();
            }
            else if (KeyboardHelper.KeyPressed(FavoriteScreen.OpenKey))
            {
                OpenFavorite();
            }
            else if (KeyboardHelper.KeyPressed(CompanionKey))
            {
                ChangeCompanion();
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape) || KeyboardHelper.KeyPressed(SorcererSimWorld.BookKey))
            {
                Leave();
            }
        }

        private void AddCopy()
        {
            if (ListShownCard.Count == 0 || !Draft.CanAddCopy(ListShownCard[Grid.CursorIndex]))
            {
                sndDeny.Play();
                return;
            }

            ListShownCard[Grid.CursorIndex].BookCount++;
            sndAdd.Play();
        }

        private void RemoveCopy()
        {
            if (ListShownCard.Count == 0 || ListShownCard[Grid.CursorIndex].BookCount == 0)
            {
                sndDeny.Play();
                return;
            }

            ListShownCard[Grid.CursorIndex].BookCount--;
            sndRemove.Play();
        }

        private bool IsFavoriteSelected()
        {
            return ListShownCard.Count > 0 && ListShownCard[Grid.CursorIndex].Favorite != null;
        }

        private void OpenFavorite()
        {
            if (IsFavoriteSelected())
            {
                sndAdd.Play();
                PushScreen(new FavoriteScreen(BookOwner, ListShownCard[Grid.CursorIndex]));
            }
            else
            {
                sndDeny.Play();
            }
        }

        // The card stays in the book: the creature is only in the world while no match is played.
        private void ChangeCompanion()
        {
            if (!IsFavoriteSelected() || !ListShownCard[Grid.CursorIndex].Favorite.CanWalk() || ListShownCard[Grid.CursorIndex].Favorite.IsTired)
            {
                sndDeny.Play();
            }
            else if (BookOwner.Companion == ListShownCard[Grid.CursorIndex].Favorite)
            {
                BookOwner.SendCompanionBack();
                sndRemove.Play();
            }
            else
            {
                BookOwner.CallCompanion(ListShownCard[Grid.CursorIndex].Favorite);
                sndAdd.Play();
            }
        }

        private void Leave()
        {
            if (!Draft.HasChanges())
            {
                Close();
            }
            else if (Draft.IsPlayable())
            {
                Draft.Keep();
                Close();
            }
            else
            {
                IsAskingToLeave = true;
                LeaveChoice = LeaveChoices.KeepEditing;
                sndDeny.Play();
            }
        }

        // The key that closes the screen is still down when the world updates again, and it means something else there.
        private void Close()
        {
            Reader.EndKeys();
            RemoveScreen(this);
        }

        private void UpdateLeaveQuestion()
        {
            bool IsChoiceClicked = false;
            foreach (LeaveChoices OfferedChoice in Enum.GetValues<LeaveChoices>())
            {
                if (GetChoiceBounds(OfferedChoice).Contains(MouseHelper.MouseStateCurrent.Position))
                {
                    if (MouseHelper.MouseMoved())
                    {
                        LeaveChoice = OfferedChoice;
                    }

                    if (MouseHelper.InputLeftButtonPressed())
                    {
                        LeaveChoice = OfferedChoice;
                        IsChoiceClicked = true;
                    }
                }
            }

            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                sndMove.Play();
                if (LeaveChoice == LeaveChoices.KeepEditing)
                {
                    LeaveChoice = LeaveChoices.UndoChanges;
                }
                else
                {
                    LeaveChoice = LeaveChoices.KeepEditing;
                }
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape))
            {
                IsAskingToLeave = false;
            }
            else if (IsChoiceClicked || KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter))
            {
                IsAskingToLeave = false;
                if (LeaveChoice == LeaveChoices.UndoChanges)
                {
                    Close();
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            // The lines and the health bar Life Sim draws there would show through the title and the keys.
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, GetLength(TitleBandHeight)), BandColor);
            g.Draw(sprPixel, new Rectangle(0, Constants.Height - GetLength(HintBandHeight), Constants.Width, GetLength(HintBandHeight)), BandColor);
            g.DrawString(fntTitle, Title, GetPoint(TitleX, TitleY), Color.White);
            string ShownText = "Blank cards: " + BookOwner.BlankCardCount + "      " + FilterTabs.GetFilterName() + "   " + ListShownCard.Count;
            g.DrawStringRightAligned(fntText, ShownText, GetPoint(GridRight, TitleY + 14), Color.LightGray);
            FilterTabs.Draw(g);
            DrawCards(g);
            DrawBookInformation(g);
            DrawHints(g);
            if (IsAskingToLeave)
            {
                DrawLeaveQuestion(g);
            }
        }

        private void DrawCards(CustomSpriteBatch g)
        {
            if (ListShownCard.Count == 0)
            {
                g.DrawString(fntText, "No card of this kind yet.", GetPoint(TitleX, 170), Color.LightGray);
                return;
            }

            for (int C = Grid.GetFirstVisibleCell(); C < Grid.GetEndVisibleCell(); C++)
            {
                if (C != Grid.CursorIndex)
                {
                    DrawCardCell(g, ListShownCard[C], Grid.GetCellBounds(C));
                }
            }

            Grid.DrawScrollbar(g);
            DrawSelectedCard(g);
        }

        // Over the cards beside it, larger than them.
        private void DrawSelectedCard(CustomSpriteBatch g)
        {
            Rectangle CardBounds = Grid.GetCellBounds(Grid.CursorIndex);
            CardBounds.Inflate(GetLength(CursorGrowth), GetLength(CursorGrowth));
            Rectangle BorderBounds = CardBounds;
            BorderBounds.Inflate(GetLength(CursorBorder), GetLength(CursorBorder));
            g.Draw(sprPixel, BorderBounds, CursorColor);
            DrawCardCell(g, ListShownCard[Grid.CursorIndex], CardBounds);

            // The window of a card has its own place on the screen.
            float InfoOffsetX = InfoX * Ratio - Card.InfoWindowX * Constants.Height / 720f;
            float InfoOffsetY = InfoY * Ratio - Card.InfoWindowY * Constants.Height / 720f;
            ListShownCard[Grid.CursorIndex].Card.DrawCardInfo(g, CardSymbols.Symbols, fntTitle, PriceReader, InfoOffsetX, InfoOffsetY);
        }

        private void DrawCardCell(CustomSpriteBatch g, CollectionCard ShownCard, Rectangle CardBounds)
        {
            if (ShownCard.Favorite != null)
            {
                Rectangle FavoriteBounds = CardBounds;
                FavoriteBounds.Inflate(GetLength(FavoriteBorder), GetLength(FavoriteBorder));
                g.Draw(sprPixel, FavoriteBounds, FavoriteColor);
            }

            Color CardColor = Color.White;
            Color CountColor = SelectionColor;
            if (ShownCard.BookCount == 0)
            {
                CardColor = LeftOutColor;
                CountColor = RowColor;
            }

            g.Draw(ShownCard.Card.sprCard, CardBounds, CardColor);
            Rectangle CountBounds = new Rectangle(CardBounds.Right - GetLength(CountWidth), CardBounds.Bottom - GetLength(CountHeight), GetLength(CountWidth), GetLength(CountHeight));
            g.Draw(sprPixel, CountBounds, CountColor);
            string CountText = ShownCard.BookCount + " / " + ShownCard.OwnedCount;
            Vector2 CountSize = fntText.MeasureString(CountText);
            g.DrawString(fntText, CountText, new Vector2(MathF.Round(CountBounds.Center.X - CountSize.X / 2f), MathF.Round(CountBounds.Center.Y - CountSize.Y / 2f)), Color.White);
            if (ShownCard.Favorite != null && ShownCard.Favorite.GetFreePoints() > 0)
            {
                DrawFreePoints(g, ShownCard.Favorite, CardBounds);
            }

            if (ShownCard.Favorite != null && ShownCard.Favorite.IsTired)
            {
                DrawCompanionMark(g, CardBounds, "Resting", MissingColor);
            }
            else if (ShownCard.Favorite != null && ShownCard.Favorite == BookOwner.Companion)
            {
                DrawCompanionMark(g, CardBounds, "With you", ReadyColor);
            }
        }

        // The creature has points its sorcerer did not spend.
        private void DrawFreePoints(CustomSpriteBatch g, FavoriteCreature ShownFavorite, Rectangle CardBounds)
        {
            Rectangle PointBounds = new Rectangle(CardBounds.X, CardBounds.Bottom - GetLength(CountHeight), GetLength(PointWidth), GetLength(CountHeight));
            g.Draw(sprPixel, PointBounds, FavoriteColor);
            g.DrawStringCentered(fntText, "+" + ShownFavorite.GetFreePoints(), new Vector2(PointBounds.Center.X, PointBounds.Center.Y), Color.Black);
        }

        private void DrawCompanionMark(CustomSpriteBatch g, Rectangle CardBounds, string MarkText, Color MarkColor)
        {
            Rectangle MarkBounds = new Rectangle(CardBounds.X, CardBounds.Y, GetLength(MarkWidth), GetLength(CountHeight));
            g.Draw(sprPixel, MarkBounds, MarkColor);
            g.DrawStringCentered(fntText, MarkText, new Vector2(MarkBounds.Center.X, MarkBounds.Center.Y), Color.Black);
        }

        private void DrawBookInformation(CustomSpriteBatch g)
        {
            int BookWidth = Card.InfoWindowWidth * Constants.Height / 720;
            MenuHelper.DrawNamedBox(g, "Book Information", GetPoint(InfoX, BookY), BookWidth, GetLength(BookHeight));

            int CardCount = Draft.GetCardCount();
            Color CountColor = MissingColor;
            string CountHelp = "Ready to play";
            if (CardCount < CardBook.PlayableCardCount)
            {
                CountHelp = "Cards to add: " + (CardBook.PlayableCardCount - CardCount);
            }
            else if (CardCount > CardBook.PlayableCardCount)
            {
                CountHelp = "Cards to remove: " + (CardCount - CardBook.PlayableCardCount);
            }
            else
            {
                CountColor = ReadyColor;
            }

            g.DrawString(fntTitle, CardCount + " / " + CardBook.PlayableCardCount, GetPoint(InfoX + 40, BookY + 8), CountColor);
            g.DrawString(fntText, CountHelp, GetPoint(InfoX + 230, BookY + 20), CountColor);
            if (BookOwner.ListFavorite.Count > 0)
            {
                string FavoriteText = "Favorites: " + Draft.GetFavoriteCount() + " / " + FavoriteCreature.MaximumBookCount;
                g.DrawString(fntText, FavoriteText, GetPoint(InfoX + 480, BookY + 20), FavoriteColor);
            }

            int NextX = InfoX + 40;
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementNeutral, GetBookCount(BoardCardReward.RewardCategories.NeutralCreature), NextX);
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementFire, GetBookCount(BoardCardReward.RewardCategories.FireCreature), NextX);
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementWater, GetBookCount(BoardCardReward.RewardCategories.WaterCreature), NextX);
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementEarth, GetBookCount(BoardCardReward.RewardCategories.EarthCreature), NextX);
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementAir, GetBookCount(BoardCardReward.RewardCategories.AirCreature), NextX);
            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprElementMulti, GetBookCount(BoardCardReward.RewardCategories.MultiElementCreature), NextX);
            int ItemCount = 0;
            int SpellCount = 0;
            foreach (CollectionCard CountedCard in Draft.ListCard)
            {
                if (CountedCard.IsItem())
                {
                    ItemCount += CountedCard.BookCount;
                }
                else if (CountedCard.IsSpell())
                {
                    SpellCount += CountedCard.BookCount;
                }
            }

            NextX = DrawCategoryCount(g, CardSymbols.Symbols.sprItemsWeapon, ItemCount, NextX);
            DrawCategoryCount(g, CardSymbols.Symbols.sprSpellsSingle, SpellCount, NextX);
        }

        private int GetBookCount(BoardCardReward.RewardCategories Category)
        {
            int BookCount = 0;
            foreach (CollectionCard CountedCard in Draft.ListCard)
            {
                if (CountedCard.Category == Category)
                {
                    BookCount += CountedCard.BookCount;
                }
            }

            return BookCount;
        }

        // Returns where the next one goes.
        private int DrawCategoryCount(CustomSpriteBatch g, Texture2D sprIcon, int Count, int X)
        {
            const int IconSize = 32;
            Rectangle IconBounds = new Rectangle(GetLength(X), GetLength(BookY + 78), GetLength(IconSize), GetLength(IconSize));
            g.Draw(sprIcon, IconBounds, Color.White);
            g.DrawString(fntText, Count.ToString(), GetPoint(X + IconSize + 6, BookY + 80), SorcererStreetMap.TextColor);
            return X + 80;
        }

        private void DrawHints(CustomSpriteBatch g)
        {
            string Hints = "Click or Enter: add      Right click or Delete: remove      Q and E: other cards      Escape: keep the book and leave";
            if (IsFavoriteSelected())
            {
                Hints = "Enter: add      Delete: remove      Q and E: other cards      Escape: leave      " + FavoriteScreen.OpenKey + ": spend its points";
                Hints += GetCompanionHint(ListShownCard[Grid.CursorIndex].Favorite);
            }

            g.DrawString(fntText, Hints, GetPoint(TitleX, HintY), Color.LightGray);
        }

        private string GetCompanionHint(FavoriteCreature SelectedFavorite)
        {
            if (!SelectedFavorite.CanWalk())
            {
                return string.Empty;
            }

            if (SelectedFavorite.IsTired)
            {
                return "      It rests until your next match";
            }

            if (SelectedFavorite == BookOwner.Companion)
            {
                return "      " + CompanionKey + ": send it back to its card";
            }

            return "      " + CompanionKey + ": walk with it";
        }

        private Rectangle GetQuestionBounds()
        {
            int Width = GetLength(QuestionWidth);
            int Height = GetLength(QuestionHeight);
            return new Rectangle((Constants.Width - Width) / 2, (Constants.Height - Height) / 2, Width, Height);
        }

        private Rectangle GetChoiceBounds(LeaveChoices OfferedChoice)
        {
            Rectangle QuestionBounds = GetQuestionBounds();
            int ChoiceY = QuestionBounds.Y + GetLength(FirstChoiceY);
            if (OfferedChoice == LeaveChoices.UndoChanges)
            {
                ChoiceY += GetLength(ChoiceHeight);
            }

            return new Rectangle(QuestionBounds.X + GetLength(40), ChoiceY, QuestionBounds.Width - GetLength(80), GetLength(ChoiceHeight - 6));
        }

        private void DrawLeaveQuestion(CustomSpriteBatch g)
        {
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(0, 0, 0, 150));
            Rectangle QuestionBounds = GetQuestionBounds();
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(QuestionBounds.X, QuestionBounds.Y), QuestionBounds.Width, QuestionBounds.Height);
            string Question = "This book has " + Draft.GetCardCount() + " cards. A match needs " + CardBook.PlayableCardCount + ".";
            g.DrawStringMiddleAligned(fntText, Question, new Vector2(QuestionBounds.Center.X, QuestionBounds.Y + GetLength(30)), Color.White);
            DrawChoice(g, LeaveChoices.KeepEditing, "Keep editing");
            DrawChoice(g, LeaveChoices.UndoChanges, "Undo the changes and leave");
        }

        private void DrawChoice(CustomSpriteBatch g, LeaveChoices OfferedChoice, string ChoiceText)
        {
            Rectangle ChoiceBounds = GetChoiceBounds(OfferedChoice);
            Color ChoiceColor = RowColor;
            if (OfferedChoice == LeaveChoice)
            {
                ChoiceColor = SelectionColor;
            }

            g.Draw(sprPixel, ChoiceBounds, ChoiceColor);
            g.DrawStringMiddleAligned(fntText, ChoiceText, new Vector2(ChoiceBounds.Center.X, ChoiceBounds.Y + GetLength(6)), Color.White);
        }

        private int GetLength(int Length)
        {
            return Convert.ToInt32(Length * Ratio);
        }

        private Vector2 GetPoint(int X, int Y)
        {
            return new Vector2(GetLength(X), GetLength(Y));
        }
    }
}
