using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopCharacterScreen : GameScreen
    {
        private const int CharacterX = 2100;
        private const int CharacterY = 400;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly Player ActivePlayer;
        private readonly ShopStock Stock;
        private readonly ShopMoney Money;

        private LobbyMenuList MenuList;
        private LobbyQuestionBox QuestionBox;
        private bool IsAsking;
        private bool IsAskingToBuy;

        public ShopCharacterScreen(Player ActivePlayer, ShopStock Stock, ShopMoney Money)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.Stock = Stock;
            this.Money = Money;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            UpdateRows();
        }

        private void UpdateRows()
        {
            MenuList.ListRow.Clear();
            foreach (PlayerCharacter SoldCharacter in Stock.ListCharacter)
            {
                MenuList.ListRow.Add(SoldCharacter.Name + ": " + SoldCharacter.Price + " cr");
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
                if (MenuList.CursorIndex == Stock.ListCharacter.Count)
                {
                    RemoveScreen(this);
                }
                else
                {
                    AskToBuy(Stock.ListCharacter[MenuList.CursorIndex]);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void AskToBuy(PlayerCharacter SoldCharacter)
        {
            IsAsking = true;
            IsAskingToBuy = Money.CanPay(Convert.ToUInt32(SoldCharacter.Price));
            if (!IsAskingToBuy)
            {
                QuestionBox.Ask("You don't have enough money.", 0);
                QuestionBox.ListChoice.Add("Return");
                return;
            }

            QuestionBox.Ask("Buy " + SoldCharacter.Name + "\nfor " + SoldCharacter.Price + " cr?", 1);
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
                BuyCharacter(Stock.ListCharacter[MenuList.CursorIndex]);
            }
        }

        private void BuyCharacter(PlayerCharacter SoldCharacter)
        {
            PlayerCharacterInfo BoughtCharacter = new PlayerCharacterInfo(SoldCharacter);
            ActivePlayer.Inventory.DicOwnedCharacter.Add(SoldCharacter.CharacterPath, BoughtCharacter);
            ActivePlayer.Inventory.AddCharacter(BoughtCharacter);
            Money.Pay(Convert.ToUInt32(SoldCharacter.Price));

            Stock.ListCharacter.Remove(SoldCharacter);
            UpdateRows();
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

            g.DrawString(fntOxanimumBoldTitle, "CHARACTERS", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);
            MenuList.Draw(g);

            string HelpText = "Return to the shop";
            if (MenuList.CursorIndex < Stock.ListCharacter.Count)
            {
                PlayerCharacter ShownCharacter = Stock.ListCharacter[MenuList.CursorIndex];
                HelpText = ShownCharacter.Name;
                g.Draw(ShownCharacter.SpriteShop, new Vector2((int)(CharacterX * Ratio), (int)(CharacterY * Ratio)), Color.White);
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
