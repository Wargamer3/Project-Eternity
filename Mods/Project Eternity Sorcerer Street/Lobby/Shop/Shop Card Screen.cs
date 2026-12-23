using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopCardScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;
        private SpriteFont fntCardInfo;

        #endregion

        private readonly Player ActivePlayer;
        private readonly ShopStock Stock;
        private readonly ShopMoney Money;
        private readonly string Title;
        private readonly CardFolderGrid CardGrid;

        private VisibleCardIllustrations CardIllustrations;

        public ShopCardScreen(Player ActivePlayer, ShopStock Stock, ShopMoney Money, CardFolderGrid CardGrid, BookCollectionScreen.Filters Filter, string Title)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.Stock = Stock;
            this.Money = Money;
            this.CardGrid = CardGrid;
            this.Title = Title.ToUpper();

            List<CardInfo> ListShownCard = new List<CardInfo>();
            foreach (CardInfo SoldCard in Stock.ListCard)
            {
                if (BookCollectionScreen.IsInFilter(SoldCard, Filter))
                {
                    ListShownCard.Add(SoldCard);
                }
            }

            CardGrid.ShowCards(ListShownCard);
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntCardInfo = Content.Load<SpriteFont>("Fonts/Arial30");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            CardIllustrations = new VisibleCardIllustrations(Content, CardGrid);
        }

        public override void Unload()
        {
            CardIllustrations.Release();
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);
            CardGrid.Update(gameTime);
            CardIllustrations.Update();

            if (InputHelper.InputConfirmPressed())
            {
                if (CardGrid.IsCardSelected())
                {
                    Card SelectedCard = CardGrid.GetSelectedCard().Card;
                    CardIllustrations.LoadIllustration(SelectedCard);
                    PushScreen(new ShopConfirmBuyCardScreen(ActivePlayer, Money, SelectedCard, Stock.GetPrice(SelectedCard)));
                }
                else
                {
                    CardGrid.OpenSelectedFolder();
                }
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

            g.DrawString(fntOxanimumBoldTitle, Title, new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);

            CardGrid.DrawFolders(g);
            List<CardInfo> ListShownCard = CardGrid.GetOpenFolder().ListCard;
            for (int C = CardGrid.GetFirstVisibleCard(); C < CardGrid.GetLastVisibleCard(); ++C)
            {
                uint Price = Stock.GetPrice(ListShownCard[C].Card);
                Color ColorCard = Color.White;
                if (!Money.CanPay(Price))
                {
                    ColorCard = Color.Gray;
                }

                Rectangle Cell = CardGrid.GetCardRectangle(C, Ratio);
                g.Draw(VisibleCardIllustrations.GetIllustration(ListShownCard[C].Card), Cell, null, ColorCard, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                EditBookCardListScreen.DrawCardCount(g, fntMenuText, Price + " cr", Cell, Ratio);
            }

            CardGrid.DrawCursorAndScrollbar(g);

            string HelpText;
            if (CardGrid.IsCardSelected())
            {
                Card SelectedCard = CardGrid.GetSelectedCard().Card;
                HelpText = SelectedCard.Name + " (" + ShopStock.GetOwnedQuantity(ActivePlayer, SelectedCard) + " in possession)";
                SorcererStreetInventoryScreen.DrawCardInformation(g, CardSymbols.Symbols, fntCardInfo, ActivePlayer, SelectedCard);
            }
            else
            {
                HelpText = CardGrid.GetFolderHelp("Nothing is on sale");
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            CardGrid.DrawHints(g, fntMenuText, "Buy", ColorText);
        }
    }
}
