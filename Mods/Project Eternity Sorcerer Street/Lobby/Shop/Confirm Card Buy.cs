using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopConfirmBuyCardScreen : GameScreen
    {
        private const int CardWidth = 816;
        private const int CardHeight = 1020;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntQuantity;
        private SpriteFont fntCardInfo;
        private SpriteFont fntMenuText;

        private Texture2D sprSoldCard;

        #endregion

        private readonly Player ActivePlayer;
        private readonly ShopMoney Money;
        private readonly Card SoldCard;
        private readonly uint Price;
        private readonly byte OwnedQuantity;
        private byte Quantity;

        public ShopConfirmBuyCardScreen(Player ActivePlayer, ShopMoney Money, Card SoldCard, uint Price)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.Money = Money;
            this.SoldCard = SoldCard;
            this.Price = Price;
            OwnedQuantity = ShopStock.GetOwnedQuantity(ActivePlayer, SoldCard);
            if (CanAddCopy())
            {
                Quantity = 1;
            }
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntCardInfo = Content.Load<SpriteFont>("Fonts/Arial30");
            fntQuantity = Content.Load<SpriteFont>("Fonts/Arial26");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");
            sprSoldCard = SoldCard.LoadIllustration(Content);
        }

        private bool CanAddCopy()
        {
            return OwnedQuantity + Quantity < CardBook.MaximumCopyCount && Money.CanPay(Price * (Quantity + 1u));
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (InputHelper.InputUpPressed() && CanAddCopy())
            {
                ++Quantity;
            }
            else if (InputHelper.InputDownPressed() && Quantity > 1)
            {
                --Quantity;
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (Quantity > 0)
                {
                    BuyCard();
                }

                RemoveScreen(this);
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void BuyCard()
        {
            CardBook GlobalBook = ActivePlayer.Inventory.GlobalBook;
            Card BoughtCard = SoldCard;
            if (GlobalBook.GetCard(SoldCard) == null)
            {
                BoughtCard = Card.FromType(SoldCard.CardType, SoldCard.Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            }

            GlobalBook.AddCopies(BoughtCard, Quantity);
            Money.Pay(Price * Quantity);
        }

        private string GetPriceText()
        {
            if (OwnedQuantity >= CardBook.MaximumCopyCount)
            {
                return "You can't own more of this card.";
            }

            if (Quantity == 0)
            {
                return "Costs " + Price + " cr: not enough money";
            }

            return "Total: " + Price * Quantity + " cr";
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            int CenterX = Convert.ToInt32(1860 * Ratio);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "BUY A CARD", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);

            int DrawnCardWidth = Convert.ToInt32(CardWidth * Ratio);
            int DrawnCardHeight = Convert.ToInt32(CardHeight * Ratio);
            g.Draw(sprSoldCard, new Rectangle(CenterX / 2 - DrawnCardWidth / 2, Constants.Height / 2 - DrawnCardHeight / 2, DrawnCardWidth, DrawnCardHeight), Color.White);
            SorcererStreetInventoryScreen.DrawCardInformation(g, CardSymbols.Symbols, fntCardInfo, ActivePlayer, SoldCard);

            int BoxWidth = (int)(1000 * Ratio);
            g.Draw(sprPixel, new Rectangle(CenterX - BoxWidth / 2, (int)(1430 * Ratio), BoxWidth, (int)(440 * Ratio)), ColorBox);

            g.DrawStringCentered(fntOxanimumRegular, "Buy how many cards?", new Vector2(CenterX, (int)(1510 * Ratio)), ColorText);
            g.DrawStringCentered(fntQuantity, Quantity + " card(s)", new Vector2(CenterX, (int)(1610 * Ratio)), ColorText);
            g.DrawStringCentered(fntOxanimumRegular, GetPriceText(), new Vector2(CenterX, (int)(1710 * Ratio)), ColorText);
            g.DrawStringCentered(fntOxanimumRegular, OwnedQuantity + " card(s) in possession", new Vector2(CenterX, (int)(1810 * Ratio)), ColorText);

            g.DrawString(fntOxanimumRegular, "Up/Down Adjust Card Count", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Buy", "Return", ColorText);
        }
    }
}
