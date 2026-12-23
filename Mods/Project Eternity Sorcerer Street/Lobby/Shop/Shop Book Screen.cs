using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopBookScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;

        #endregion

        private readonly Player ActivePlayer;
        private readonly ShopStock Stock;
        private readonly ShopMoney Money;
        private readonly List<CardBook> ListShownBook;

        private LobbyMenuList MenuList;
        private LobbyQuestionBox QuestionBox;
        private bool IsAsking;
        private bool IsAskingToBuy;

        public ShopBookScreen(Player ActivePlayer, ShopStock Stock, ShopMoney Money)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.Stock = Stock;
            this.Money = Money;

            ListShownBook = new List<CardBook>();
            foreach (StarterBook SoldBook in Stock.ListStarterBook)
            {
                ListShownBook.Add(SoldBook.CreateBook(SoldBook.Name));
            }
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            foreach (StarterBook SoldBook in Stock.ListStarterBook)
            {
                MenuList.ListRow.Add(SoldBook.Name + ": " + Stock.GetPrice(SoldBook) + " cr");
            }

            MenuList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (IsAsking)
            {
                UpdateQuestion();
                return;
            }

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (MenuList.CursorIndex == Stock.ListStarterBook.Count)
                {
                    RemoveScreen(this);
                }
                else
                {
                    AskToBuy(Stock.ListStarterBook[MenuList.CursorIndex]);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void AskToBuy(StarterBook SoldBook)
        {
            IsAsking = true;
            IsAskingToBuy = Money.CanPay(Stock.GetPrice(SoldBook));
            if (!IsAskingToBuy)
            {
                QuestionBox.Ask("You don't have enough money.", 0);
                QuestionBox.ListChoice.Add("Return");
                return;
            }

            QuestionBox.Ask("Buy the " + SoldBook.Name + " book\nfor " + Stock.GetPrice(SoldBook) + " cr?", 1);
            QuestionBox.ListChoice.Add("Yes");
            QuestionBox.ListChoice.Add("No");
        }

        private void UpdateQuestion()
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            IsAsking = false;
            if (IsAskingToBuy && QuestionBox.ChosenIndex == 0)
            {
                BuyBook(Stock.ListStarterBook[MenuList.CursorIndex]);
            }
        }

        private void BuyBook(StarterBook SoldBook)
        {
            string BookName = GetUnusedBookName(SoldBook.Name);
            ActivePlayer.Inventory.AddBook(SoldBook.CreateBook(BookName));
            foreach (CardInfo SoldCard in SoldBook.ListCard)
            {
                int FreeCopyCount = CardBook.MaximumCopyCount - ShopStock.GetOwnedQuantity(ActivePlayer, SoldCard.Card);
                if (FreeCopyCount > 0)
                {
                    ActivePlayer.Inventory.GlobalBook.AddCopies(SoldCard.Card, Convert.ToByte(Math.Min(FreeCopyCount, SoldCard.QuantityOwned)));
                }
            }

            Money.Pay(Stock.GetPrice(SoldBook));

            IsAsking = true;
            IsAskingToBuy = false;
            QuestionBox.Ask(BookName + " was added to your books.", 0);
            QuestionBox.ListChoice.Add("Return");
        }

        private string GetUnusedBookName(string BookName)
        {
            string UnusedBookName = BookName;
            int BookNumber = 2;
            while (ActivePlayer.Inventory.DicOwnedBook.ContainsKey(UnusedBookName))
            {
                UnusedBookName = BookName + " " + BookNumber;
                ++BookNumber;
            }

            return UnusedBookName;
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

            g.DrawString(fntOxanimumBoldTitle, "STARTER BOOKS", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);
            MenuList.Draw(g);

            string HelpText = "Return to the shop";
            if (MenuList.CursorIndex < ListShownBook.Count)
            {
                CardBook ShownBook = ListShownBook[MenuList.CursorIndex];
                HelpText = "Buy this book and its " + ShownBook.TotalCards + " cards";
                SorcererStreetInventoryScreen.DrawBookInformationSmall(g, sprExtraFrame, fntMenuText, "Book Information", CardSymbols.Symbols, IconHolder.Icons, ShownBook);
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Buy", "Return", ColorText);

            if (IsAsking)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
