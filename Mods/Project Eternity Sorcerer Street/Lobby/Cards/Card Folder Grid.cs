using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A card list with the folders of its cards first. It keeps the same folder open when another card list is shown.
    /// </summary>
    public class CardFolderGrid
    {
        private const string LastFolderText = "Last Folder";

        private readonly SpriteFont fntCardCount;
        private readonly SpriteFont fntFolderName;
        private readonly SpriteFont fntOpenFolder;
        private readonly LobbyCardGrid CellGrid;
        private readonly List<CardFolder> ListOpenFolder;//From the folder of every card to the folder shown on screen
        private readonly List<string> ListOpenFolderName;//Kept when the shown cards have no such folder

        public CardFolderGrid(ContentManager Content)
        {
            fntCardCount = Content.Load<SpriteFont>("Fonts/Arial18");
            fntFolderName = Content.Load<SpriteFont>("Fonts/Arial15");
            fntOpenFolder = Content.Load<SpriteFont>("Fonts/Oxanium Regular");

            CellGrid = new LobbyCardGrid();
            ListOpenFolder = new List<CardFolder>();
            ListOpenFolderName = new List<string>();
        }

        public void ShowCards(List<CardInfo> ListShownCard)
        {
            CardFolder AllCardsFolder = new CardFolder(string.Empty);
            foreach (CardInfo ShownCard in ListShownCard)
            {
                AllCardsFolder.AddCardToSeriesFolder(ShownCard);
            }

            ListOpenFolder.Clear();
            ListOpenFolder.Add(AllCardsFolder);
            foreach (string OpenFolderName in ListOpenFolderName)
            {
                CardFolder ReopenedFolder;
                if (!GetOpenFolder().DicFolderByName.TryGetValue(OpenFolderName, out ReopenedFolder))
                {
                    break;
                }

                ListOpenFolder.Add(ReopenedFolder);
            }

            ShowOpenFolder(GetFirstFolderCell());
        }

        private void ShowOpenFolder(int SelectedCell)
        {
            CellGrid.ShowCells(GetFirstCardCell() + GetOpenFolder().ListCard.Count, SelectedCell);
        }

        public void Update(GameTime gameTime)
        {
            CellGrid.Update(gameTime);

            if (InputHelper.InputCommand1Pressed() && IsInsideFolder())
            {
                LeaveFolder();
            }
        }

        public void SelectCard(Card SelectedCard)
        {
            List<CardInfo> ListCard = GetOpenFolder().ListCard;
            for (int C = 0; C < ListCard.Count; ++C)
            {
                if (ListCard[C].Card.CardType == SelectedCard.CardType && ListCard[C].Card.Path == SelectedCard.Path)
                {
                    ShowOpenFolder(GetFirstCardCell() + C);
                }
            }
        }

        public void OpenSelectedFolder()
        {
            if (CellGrid.CursorIndex < GetFirstFolderCell())
            {
                LeaveFolder();
            }
            else if (CellGrid.CursorIndex < GetFirstCardCell())
            {
                ListOpenFolder.Add(GetSelectedFolder());
                RememberOpenFolders();
                ShowOpenFolder(GetFirstFolderCell());
            }
        }

        private void LeaveFolder()
        {
            CardFolder LeftFolder = GetOpenFolder();
            ListOpenFolder.RemoveAt(ListOpenFolder.Count - 1);
            RememberOpenFolders();
            ShowOpenFolder(GetFirstFolderCell() + GetOpenFolder().ListFolder.IndexOf(LeftFolder));
        }

        private void RememberOpenFolders()
        {
            ListOpenFolderName.Clear();
            for (int F = 1; F < ListOpenFolder.Count; ++F)
            {
                ListOpenFolderName.Add(ListOpenFolder[F].Name);
            }
        }

        public CardFolder GetOpenFolder()
        {
            return ListOpenFolder[ListOpenFolder.Count - 1];
        }

        private bool IsInsideFolder()
        {
            return ListOpenFolder.Count > 1;
        }

        private int GetFirstFolderCell()
        {
            if (IsInsideFolder())
            {
                return 1;
            }

            return 0;
        }

        private int GetFirstCardCell()
        {
            return GetFirstFolderCell() + GetOpenFolder().ListFolder.Count;
        }

        public bool IsCardSelected()
        {
            return CellGrid.CellCount > 0 && CellGrid.CursorIndex >= GetFirstCardCell();
        }

        public CardInfo GetSelectedCard()
        {
            return GetOpenFolder().ListCard[CellGrid.CursorIndex - GetFirstCardCell()];
        }

        private CardFolder GetSelectedFolder()
        {
            return GetOpenFolder().ListFolder[CellGrid.CursorIndex - GetFirstFolderCell()];
        }

        public int GetFirstVisibleCard()
        {
            return Math.Max(0, CellGrid.GetFirstVisibleCell() - GetFirstCardCell());
        }

        public int GetLastVisibleCard()
        {
            return CellGrid.GetLastVisibleCell() - GetFirstCardCell();
        }

        public Rectangle GetCardRectangle(int CardIndex, float Ratio)
        {
            return CellGrid.GetCellRectangle(GetFirstCardCell() + CardIndex, Ratio);
        }

        /// <summary>
        /// The help shown at the bottom of the screen when the cursor is not on a card.
        /// </summary>
        /// <param name="EmptyListHelp">The help used when there is no card to show.</param>
        public string GetFolderHelp(string EmptyListHelp)
        {
            if (CellGrid.CellCount == 0)
            {
                return EmptyListHelp;
            }

            if (CellGrid.CursorIndex < GetFirstFolderCell())
            {
                return "Return to the last folder";
            }

            CardFolder SelectedFolder = GetSelectedFolder();
            return "Open " + SelectedFolder.Name + ": " + SelectedFolder.ListCard.Count + " card(s)";
        }

        public void DrawFolders(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            int LastVisibleFolderCell = Math.Min(CellGrid.GetLastVisibleCell(), GetFirstCardCell());
            for (int C = CellGrid.GetFirstVisibleCell(); C < LastVisibleFolderCell; ++C)
            {
                Rectangle Cell = CellGrid.GetCellRectangle(C, Ratio);
                if (C < GetFirstFolderCell())
                {
                    DrawFolder(g, LastFolderText, Cell, Ratio);
                }
                else
                {
                    CardFolder ShownFolder = GetOpenFolder().ListFolder[C - GetFirstFolderCell()];
                    DrawFolder(g, ShownFolder.Name, Cell, Ratio);
                    EditBookCardListScreen.DrawCardCount(g, fntCardCount, ShownFolder.ListCard.Count.ToString(), Cell, Ratio);
                }
            }

            string OpenFolderPath = string.Empty;
            for (int F = 1; F < ListOpenFolder.Count; ++F)
            {
                if (F > 1)
                {
                    OpenFolderPath += " / ";
                }

                OpenFolderPath += ListOpenFolder[F].Name;
            }

            g.DrawString(fntOpenFolder, OpenFolderPath, new Vector2(210, 240) * Ratio, Color.FromNonPremultiplied(65, 70, 65, 255));
        }

        private void DrawFolder(CustomSpriteBatch g, string FolderName, Rectangle Cell, float Ratio)
        {
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            int TabHeight = (int)(30 * Ratio);
            g.Draw(GameScreen.sprPixel, new Rectangle(Cell.X, Cell.Y, Cell.Width / 2, TabHeight), null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            g.Draw(GameScreen.sprPixel, new Rectangle(Cell.X, Cell.Y + TabHeight, Cell.Width, Cell.Height - TabHeight), null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);

            List<string> ListNameLine = TextHelper.FitToWidth(fntFolderName, FolderName, Cell.Width - (int)(8 * Ratio));
            float LineY = Cell.Y + 75 * Ratio;
            foreach (string NameLine in ListNameLine)
            {
                g.DrawStringCentered(fntFolderName, NameLine.Trim(), new Vector2(Cell.Center.X, LineY), ColorText);
                LineY += fntFolderName.LineSpacing;
            }
        }

        public void DrawHints(CustomSpriteBatch g, SpriteFont HintFont, string ConfirmCardText, Color ColorText)
        {
            string ConfirmText = "Open";
            if (IsCardSelected())
            {
                ConfirmText = ConfirmCardText;
            }

            float HintX = SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, HintFont, ConfirmText, "Return", ColorText);
            if (IsInsideFolder())
            {
                SorcererStreetInventoryScreen.DrawNextHint(g, HintFont, MenuHelper.ButtonHints.Command, LastFolderText, HintX, ColorText);
            }
        }

        public void DrawCursorAndScrollbar(CustomSpriteBatch g)
        {
            CellGrid.DrawCursorAndScrollbar(g);
        }
    }
}
