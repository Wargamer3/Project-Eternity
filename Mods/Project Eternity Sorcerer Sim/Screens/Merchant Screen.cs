using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The counter of a merchant. One side has blank cards and the cards of the day, the other the cards of the sorcerer that are not in their book.
    /// </summary>
    public sealed class MerchantScreen : GameScreen
    {
        private enum Counters { Buy, Sell }

        private static readonly Color BackgroundColor = Color.FromNonPremultiplied(24, 20, 34, 236);
        private static readonly Color BandColor = new Color(24, 20, 34);
        private static readonly Color CursorColor = new Color(255, 214, 110);
        private static readonly Color PriceColor = new Color(255, 214, 110);
        private static readonly Color DearColor = new Color(255, 120, 110);

        // Measured on a screen 1080 pixels high.
        private const int TitleX = 48;
        private const int TitleY = 36;
        private const int GridRight = 1084;
        private const int InfoX = 1170;
        private const int InfoY = 104;
        private const int HintY = 1036;
        private const int TitleBandHeight = 88;
        private const int HintBandHeight = 64;
        private const int TabY = 104;
        private const int TabWidth = 220;
        private const int TabHeight = 44;
        private const int TabGap = 12;
        private const int CursorBorder = 5;
        private const int CursorGrowth = 9;
        private const int PriceHeight = 30;
        private const int CopyWidth = 44;

        private readonly Shop OpenedShop;
        private readonly Sorcerer Customer;
        private readonly PlayerOverseer Reader;
        private readonly Player PriceReader;
        private readonly List<ShopOffer> ListOffer;
        private readonly float Ratio;
        private Counters Counter;
        private CardGrid Grid;
        private bool HasTraded;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndTrade;
        private FMODSound sndDeny;

        public MerchantScreen(Shop OpenedShop, Sorcerer Customer, PlayerOverseer Reader)
        {
            this.OpenedShop = OpenedShop;
            this.Customer = Customer;
            this.Reader = Reader;
            PriceReader = new Player(string.Empty, Customer.Name, false);
            ListOffer = new List<ShopOffer>();
            Ratio = Constants.Height / 1080f;
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndTrade = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
            Grid = new CardGrid();
            ShowCounter();
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndTrade);
            SoundSystem.ReleaseSound(sndDeny);
        }

        private void ShowCounter()
        {
            ListOffer.Clear();
            if (Counter == Counters.Buy)
            {
                ListOffer.Add(new ShopOffer(null, OpenedShop.BlankCardPrice, Customer.BlankCardCount));
                foreach (Card DailyCard in OpenedShop.ListDailyCard)
                {
                    ListOffer.Add(new ShopOffer(DailyCard, OpenedShop.GetPrice(DailyCard), Customer.Collection.GetCopyCount(DailyCard.CardType, DailyCard.Path)));
                }
            }
            else
            {
                AddResoldCards();
            }

            Grid.ShowCells(ListOffer.Count);
            LoadVisibleCards();
        }

        private void AddResoldCards()
        {
            foreach (CardInfo OwnedCard in Customer.Collection.CreateMatchBook(string.Empty, Content).ListCard)
            {
                Card ResoldCard = OwnedCard.Card;
                int SpareCount = Customer.GetSpareCopyCount(ResoldCard.CardType, ResoldCard.Path);
                uint Price = OpenedShop.GetResalePrice(ResoldCard);
                if (SpareCount > 0 && Price > 0)
                {
                    ListOffer.Add(new ShopOffer(ResoldCard, Price, SpareCount));
                }
            }
        }

        private void LoadVisibleCards()
        {
            for (int C = Grid.GetFirstVisibleCell(); C < Grid.GetEndVisibleCell(); C++)
            {
                if (!ListOffer[C].IsBlankCard() && ListOffer[C].OfferedCard.sprCard == null)
                {
                    ListOffer[C].OfferedCard.LoadCardAssets(Content);
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            UpdateTabs();
            int PreviousCursorIndex = Grid.CursorIndex;
            Grid.Update(gameTime);
            LoadVisibleCards();
            if (Grid.CursorIndex != PreviousCursorIndex)
            {
                sndMove.Play();
            }

            if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || (Grid.GetPointedCell() >= 0 && MouseHelper.InputLeftButtonPressed()))
            {
                Trade();
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape))
            {
                Leave();
            }
        }

        private void UpdateTabs()
        {
            Counters ChosenCounter = Counter;
            foreach (Counters OfferedCounter in Enum.GetValues<Counters>())
            {
                if (GetTabBounds(OfferedCounter).Contains(MouseHelper.MouseStateCurrent.Position) && MouseHelper.InputLeftButtonPressed())
                {
                    ChosenCounter = OfferedCounter;
                }
            }

            if (InputHelper.InputLButtonPressed() || KeyboardHelper.KeyPressed(Keys.Q))
            {
                ChosenCounter = Counters.Buy;
            }
            else if (InputHelper.InputRButtonPressed() || KeyboardHelper.KeyPressed(Keys.E))
            {
                ChosenCounter = Counters.Sell;
            }

            if (ChosenCounter != Counter)
            {
                Counter = ChosenCounter;
                sndMove.Play();
                ShowCounter();
            }
        }

        private void Trade()
        {
            if (ListOffer.Count == 0 || !CanTrade(ListOffer[Grid.CursorIndex]))
            {
                sndDeny.Play();
                return;
            }

            ShopOffer ChosenOffer = ListOffer[Grid.CursorIndex];
            if (Counter == Counters.Sell)
            {
                Customer.SellCard(ChosenOffer.OfferedCard.CardType, ChosenOffer.OfferedCard.Path, ChosenOffer.Price);
                ChosenOffer.CopyCount--;
            }
            else
            {
                Buy(ChosenOffer);
            }

            HasTraded = true;
            sndTrade.Play();
        }

        private bool CanTrade(ShopOffer ChosenOffer)
        {
            if (Counter == Counters.Sell)
            {
                return ChosenOffer.CopyCount > 0;
            }

            return Customer.Money >= ChosenOffer.Price;
        }

        private void Buy(ShopOffer ChosenOffer)
        {
            if (ChosenOffer.IsBlankCard())
            {
                Customer.BuyBlankCard(ChosenOffer.Price);
            }
            else
            {
                Customer.BuyCard(ChosenOffer.OfferedCard.CardType, ChosenOffer.OfferedCard.Path, ChosenOffer.Price);
            }

            ChosenOffer.CopyCount++;
        }

        // The key that closes the screen is still down when the world updates again, and it means something else there.
        private void Leave()
        {
            if (HasTraded)
            {
                Customer.FinishTrade();
            }

            Reader.EndKeys();
            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            // The lines and the health bar Life Sim draws there would show through the title and the keys.
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, GetLength(TitleBandHeight)), BandColor);
            g.Draw(sprPixel, new Rectangle(0, Constants.Height - GetLength(HintBandHeight), Constants.Width, GetLength(HintBandHeight)), BandColor);
            g.DrawString(fntTitle, OpenedShop.Title, GetPoint(TitleX, TitleY), Color.White);
            g.DrawStringRightAligned(fntTitle, "Money: " + Customer.Money + " cr", GetPoint(GridRight, TitleY), PriceColor);
            DrawTab(g, Counters.Buy, "Buy");
            DrawTab(g, Counters.Sell, "Sell");
            DrawOffers(g);
            string Hints = "Click or Enter: buy      Q and E: buy or sell      Escape: leave      The cards change every day";
            if (Counter == Counters.Sell)
            {
                Hints = "Click or Enter: sell one      Q and E: buy or sell      Escape: leave      The cards of your book are not for sale";
            }

            g.DrawString(fntText, Hints, GetPoint(TitleX, HintY), Color.LightGray);
        }

        private void DrawTab(CustomSpriteBatch g, Counters DrawnCounter, string Label)
        {
            Rectangle TabBounds = GetTabBounds(DrawnCounter);
            Color TabColor = BookScreen.RowColor;
            if (DrawnCounter == Counter)
            {
                TabColor = BookScreen.SelectionColor;
            }

            g.Draw(sprPixel, TabBounds, TabColor);
            g.DrawStringCentered(fntText, Label, new Vector2(TabBounds.Center.X, TabBounds.Center.Y), Color.White);
        }

        private void DrawOffers(CustomSpriteBatch g)
        {
            if (ListOffer.Count == 0)
            {
                g.DrawString(fntText, "Every card you own is in your book.", GetPoint(TitleX, 170), Color.LightGray);
                return;
            }

            for (int C = Grid.GetFirstVisibleCell(); C < Grid.GetEndVisibleCell(); C++)
            {
                if (C != Grid.CursorIndex)
                {
                    DrawOffer(g, ListOffer[C], Grid.GetCellBounds(C));
                }
            }

            Grid.DrawScrollbar(g);
            DrawSelectedOffer(g);
        }

        // Over the cards beside it, larger than them.
        private void DrawSelectedOffer(CustomSpriteBatch g)
        {
            ShopOffer SelectedOffer = ListOffer[Grid.CursorIndex];
            Rectangle CardBounds = Grid.GetCellBounds(Grid.CursorIndex);
            CardBounds.Inflate(GetLength(CursorGrowth), GetLength(CursorGrowth));
            Rectangle BorderBounds = CardBounds;
            BorderBounds.Inflate(GetLength(CursorBorder), GetLength(CursorBorder));
            g.Draw(sprPixel, BorderBounds, CursorColor);
            DrawOffer(g, SelectedOffer, CardBounds);
            if (SelectedOffer.IsBlankCard())
            {
                g.DrawString(fntTitle, "Blank card", GetPoint(InfoX, InfoY), Color.White);
                g.DrawString(fntText, "Holds a creature you weakened in a fight.\nEach try uses one.\n\nYou have " + SelectedOffer.CopyCount + ".", GetPoint(InfoX, InfoY + 60), Color.LightGray);
                return;
            }

            // The window of a card has its own place on the screen.
            float InfoOffsetX = InfoX * Ratio - Card.InfoWindowX * Constants.Height / 720f;
            float InfoOffsetY = InfoY * Ratio - Card.InfoWindowY * Constants.Height / 720f;
            SelectedOffer.OfferedCard.DrawCardInfo(g, CardSymbols.Symbols, fntTitle, PriceReader, InfoOffsetX, InfoOffsetY);
        }

        private void DrawOffer(CustomSpriteBatch g, ShopOffer DrawnOffer, Rectangle CardBounds)
        {
            if (DrawnOffer.IsBlankCard())
            {
                g.Draw(MenuHelper.sprCardBack, CardBounds, Color.White);
            }
            else
            {
                g.Draw(DrawnOffer.OfferedCard.sprCard, CardBounds, Color.White);
            }

            Color ShownPriceColor = PriceColor;
            if (!CanTrade(DrawnOffer))
            {
                ShownPriceColor = DearColor;
            }

            Rectangle PriceBounds = new Rectangle(CardBounds.X, CardBounds.Bottom - GetLength(PriceHeight), CardBounds.Width - GetLength(CopyWidth), GetLength(PriceHeight));
            Rectangle CopyBounds = new Rectangle(PriceBounds.Right, PriceBounds.Y, GetLength(CopyWidth), PriceBounds.Height);
            g.Draw(sprPixel, PriceBounds, BandColor);
            g.Draw(sprPixel, CopyBounds, BookScreen.SelectionColor);
            g.DrawStringCentered(fntText, DrawnOffer.Price.ToString(), new Vector2(PriceBounds.Center.X, PriceBounds.Center.Y), ShownPriceColor);
            g.DrawStringCentered(fntText, DrawnOffer.CopyCount.ToString(), new Vector2(CopyBounds.Center.X, CopyBounds.Center.Y), Color.White);
        }

        private Rectangle GetTabBounds(Counters DrawnCounter)
        {
            int TabX = TitleX;
            if (DrawnCounter == Counters.Sell)
            {
                TabX += TabWidth + TabGap;
            }

            return new Rectangle(GetLength(TabX), GetLength(TabY), GetLength(TabWidth), GetLength(TabHeight));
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
