using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopScreen : GameScreen
    {
        private enum ShopChoices { StarterBooks, AllCards, NeutralCreatures, FireCreatures, WaterCreatures, EarthCreatures, AirCreatures, MultiCreatures, Items, Spells, Characters, Parts, Return }

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly BattleMapOnlineClient OnlineGameClient;
        private readonly Player ActivePlayer;
        private readonly List<ShopChoices> ListShopChoice;

        private ShopStock Stock;
        private ShopMoney Money;
        private CardFolderGrid CardGrid;
        private LobbyMenuList MenuList;
        private LobbyQuestionBox QuestionBox;
        private bool ShowsMessage;

        public ShopScreen(BattleMapOnlineClient OnlineGameClient)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.OnlineGameClient = OnlineGameClient;
            ActivePlayer = (Player)PlayerManager.ListLocalPlayer[0];
            ListShopChoice = new List<ShopChoices>();

            SorcererStreetInventoryScreen.CubeBackground = new CubeBackgroundSmall();
        }

        public override void Load()
        {
            SorcererStreetInventoryScreen.CubeBackground.Load(Content);

            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            Money = new ShopMoney(Content, ActivePlayer);
            Stock = new ShopStock(ActivePlayer);
            CardGrid = new CardFolderGrid(Content);

            AddChoice(ShopChoices.StarterBooks, "Starter Books");
            AddChoice(ShopChoices.AllCards, "All Cards");
            AddChoice(ShopChoices.NeutralCreatures, "Neutral Creatures");
            AddChoice(ShopChoices.FireCreatures, "Fire Creatures");
            AddChoice(ShopChoices.WaterCreatures, "Water Creatures");
            AddChoice(ShopChoices.EarthCreatures, "Earth Creatures");
            AddChoice(ShopChoices.AirCreatures, "Air Creatures");
            AddChoice(ShopChoices.MultiCreatures, "Multi-Element Creatures");
            AddChoice(ShopChoices.Items, "Items");
            AddChoice(ShopChoices.Spells, "Spells");
            if (Stock.ListCharacter.Count > 0)
            {
                AddChoice(ShopChoices.Characters, "Characters");
            }

            if (Stock.ListPartPack.Count > 0)
            {
                AddChoice(ShopChoices.Parts, "Creature Parts");
            }

            AddChoice(ShopChoices.Return, "Return");
        }

        private void AddChoice(ShopChoices ShopChoice, string ChoiceName)
        {
            ListShopChoice.Add(ShopChoice);
            MenuList.ListRow.Add(ChoiceName);
        }

        public override void Unload()
        {
            SorcererStreetInventoryScreen.CubeBackground.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            MenuHelper.UpdateAnimationTimer(gameTime);
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (ShowsMessage)
            {
                QuestionBox.Update();
                ShowsMessage = QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen;
                return;
            }

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                OpenChoice(ListShopChoice[MenuList.CursorIndex], MenuList.ListRow[MenuList.CursorIndex]);
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void OpenChoice(ShopChoices ShopChoice, string ChoiceName)
        {
            if (ShopChoice == ShopChoices.Return)
            {
                RemoveScreen(this);
                return;
            }

            if (OnlineGameClient != null)
            {
                QuestionBox.Ask("The shop is only open offline.", 0);
                QuestionBox.ListChoice.Add("Return");
                ShowsMessage = true;
                return;
            }

            switch (ShopChoice)
            {
                case ShopChoices.StarterBooks:
                    PushScreen(new ShopBookScreen(ActivePlayer, Stock, Money));
                    break;

                case ShopChoices.Characters:
                    PushScreen(new ShopCharacterScreen(ActivePlayer, Stock, Money));
                    break;

                case ShopChoices.Parts:
                    PushScreen(new ShopPartScreen(ActivePlayer, Stock, Money));
                    break;

                default:
                    PushScreen(new ShopCardScreen(ActivePlayer, Stock, Money, CardGrid, GetCardFilter(ShopChoice), ChoiceName));
                    break;
            }
        }

        private static BookCollectionScreen.Filters GetCardFilter(ShopChoices ShopChoice)
        {
            switch (ShopChoice)
            {
                case ShopChoices.NeutralCreatures:
                    return BookCollectionScreen.Filters.NeutralCreatures;

                case ShopChoices.FireCreatures:
                    return BookCollectionScreen.Filters.FireCreatures;

                case ShopChoices.WaterCreatures:
                    return BookCollectionScreen.Filters.WaterCreatures;

                case ShopChoices.EarthCreatures:
                    return BookCollectionScreen.Filters.EarthCreatures;

                case ShopChoices.AirCreatures:
                    return BookCollectionScreen.Filters.AirCreatures;

                case ShopChoices.MultiCreatures:
                    return BookCollectionScreen.Filters.MultiCreatures;

                case ShopChoices.Items:
                    return BookCollectionScreen.Filters.Items;

                case ShopChoices.Spells:
                    return BookCollectionScreen.Filters.Spells;

                default:
                    return BookCollectionScreen.Filters.AllCards;
            }
        }

        private string GetHelpText()
        {
            switch (ListShopChoice[MenuList.CursorIndex])
            {
                case ShopChoices.StarterBooks:
                    return "Buy a complete book of cards";

                case ShopChoices.Characters:
                    return "Buy a character";

                case ShopChoices.Parts:
                    return "Buy parts for the creatures you raise";

                case ShopChoices.Return:
                    return "Return to the lobby";

                default:
                    return "Buy cards one by one";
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

            g.DrawString(fntOxanimumBoldTitle, "SHOP", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);
            MenuList.Draw(g);

            g.DrawString(fntOxanimumRegular, GetHelpText(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);

            if (ShowsMessage)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
