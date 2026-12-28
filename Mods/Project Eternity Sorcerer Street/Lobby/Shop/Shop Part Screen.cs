using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Sells the parts of raised creatures, in packs of random parts or one by one.
    /// </summary>
    public class ShopPartScreen : GameScreen
    {
        // Measured on a screen 2160 pixels high.
        private const int BoxX = 1500;
        private const int BoxY = 520;
        private const int BoxWidth = 2150;
        private const int BoxHeight = 860;
        private const int BoxMargin = 80;
        private const int PartWidth = 560;
        private const int PartHeight = 700;
        private const int TextX = 720;
        private const int TextWidth = 1330;
        private const int TextLineHeight = 90;
        private const int IconStep = 100;
        private const int DrawnPartWidth = 360;
        private const int DrawnPartHeight = 450;
        private const int DrawnPartStep = 405;

        private const int YesChoice = 0;
        private const int NoChoice = 1;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;
        private SpriteFont fntPartText;

        #endregion

        private readonly Player ActivePlayer;
        private readonly ShopStock Stock;
        private readonly ShopMoney Money;
        private readonly RaisedCreatureSpecies Species;
        private readonly List<string> ListCategory;
        private readonly List<RaisingPart> ListShownPart;
        private readonly List<RaisingPart> ListDrawnPart;//What the last pack gave, until the player has seen it.
        private readonly List<RaisingPart> ListNewPart;

        private LobbyMenuList RowList;
        private LobbyQuestionBox QuestionBox;
        private VisibleCardIllustrations PartIllustrations;
        private DynamicText RulesTextParser;
        private DynamicText RulesText;
        private RaisingPart SelectedPart;//null on a pack, a category or the last row.
        private string OpenCategory;
        private bool HasOpenCategory;
        private bool IsAsking;
        private bool IsAskingToBuy;

        public ShopPartScreen(Player ActivePlayer, ShopStock Stock, ShopMoney Money)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.Stock = Stock;
            this.Money = Money;
            Species = new RaisedCreatureSpecies(Stock.ListPartPack[0].SpeciesPath);
            ListCategory = new List<string>();
            ListShownPart = new List<RaisingPart>();
            ListDrawnPart = new List<RaisingPart>();
            ListNewPart = new List<RaisingPart>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntPartText = Content.Load<SpriteFont>("Fonts/Arial30");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            RowList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            PartIllustrations = new VisibleCardIllustrations(Content);
            RulesTextParser = Card.CreateTextParser(Content, CardSymbols.Symbols, fntPartText, SorcererStreetMap.TextColor, TextWidth * Constants.Height / 2160f);

            foreach (RaisingPart SpeciesPart in Species.ListPart)
            {
                SpeciesPart.LoadCard(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                if (!ListCategory.Contains(GetCategoryName(SpeciesPart)))
                {
                    ListCategory.Add(GetCategoryName(SpeciesPart));
                }
            }

            ShowPacks(0);
        }

        private static string GetCategoryName(RaisingPart SpeciesPart)
        {
            if (SpeciesPart.Category.Length > 0)
            {
                return SpeciesPart.Category;
            }

            return SpeciesPart.PartType.ToString();
        }

        private void ShowPacks(int SelectedRowIndex)
        {
            HasOpenCategory = false;
            ListShownPart.Clear();
            RowList.ListRow.Clear();
            foreach (RaisingPartPack SoldPack in Stock.ListPartPack)
            {
                RowList.ListRow.Add(SoldPack.Name + ": " + SoldPack.Price + " cr");
            }

            foreach (string Category in ListCategory)
            {
                RowList.ListRow.Add(Category);
            }

            RowList.ListRow.Add("Return");
            RowList.SelectRow(SelectedRowIndex);
            UpdateUnaffordableRows();
            ShowSelectedPart();
        }

        private void ShowParts(string Category)
        {
            HasOpenCategory = true;
            OpenCategory = Category;
            ListShownPart.Clear();
            RowList.ListRow.Clear();
            foreach (RaisingPart SpeciesPart in Species.ListPart)
            {
                if (GetCategoryName(SpeciesPart) == Category)
                {
                    ListShownPart.Add(SpeciesPart);
                    RowList.ListRow.Add(SpeciesPart.Card.Name);
                }
            }

            RowList.ListRow.Add("Return");
            RowList.SelectRow(0);
            UpdateUnaffordableRows();
            ShowSelectedPart();
        }

        private void UpdateUnaffordableRows()
        {
            RowList.ListUnavailableRowIndex.Clear();
            if (HasOpenCategory)
            {
                for (int P = 0; P < ListShownPart.Count; ++P)
                {
                    if (!Money.CanPay(Stock.GetPrice(ListShownPart[P])))
                    {
                        RowList.ListUnavailableRowIndex.Add(P);
                    }
                }

                return;
            }

            for (int P = 0; P < Stock.ListPartPack.Count; ++P)
            {
                if (!Money.CanPay(Stock.ListPartPack[P].Price))
                {
                    RowList.ListUnavailableRowIndex.Add(P);
                }
            }
        }

        private void ShowSelectedPart()
        {
            SelectedPart = null;
            if (RowList.CursorIndex < ListShownPart.Count)
            {
                SelectedPart = ListShownPart[RowList.CursorIndex];
                RulesText = RulesTextParser.Copy();
                RulesText.ParseText(SelectedPart.Card.Description);
            }
        }

        private RaisingPartPack GetSelectedPack()
        {
            if (HasOpenCategory || RowList.CursorIndex >= Stock.ListPartPack.Count)
            {
                return null;
            }

            return Stock.ListPartPack[RowList.CursorIndex];
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (IsAsking)
            {
                UpdateQuestion();
                return;
            }

            if (ListDrawnPart.Count > 0)
            {
                if (InputHelper.InputConfirmPressed() || InputHelper.InputCancelPressed())
                {
                    ListDrawnPart.Clear();
                }

                return;
            }

            int PreviousCursorIndex = RowList.CursorIndex;
            RowList.Update(gameTime);
            if (RowList.CursorIndex != PreviousCursorIndex)
            {
                ShowSelectedPart();
            }

            if (InputHelper.InputConfirmPressed())
            {
                OpenSelectedRow();
            }
            else if (InputHelper.InputCancelPressed())
            {
                CloseList();
            }
        }

        private void OpenSelectedRow()
        {
            RaisingPartPack SelectedPack = GetSelectedPack();
            if (RowList.CursorIndex == RowList.ListRow.Count - 1)
            {
                CloseList();
            }
            else if (SelectedPack != null)
            {
                AskToBuy("the " + SelectedPack.Name, SelectedPack.Price);
            }
            else if (SelectedPart == null)
            {
                ShowParts(ListCategory[RowList.CursorIndex - Stock.ListPartPack.Count]);
            }
            else if (ActivePlayer.Inventory.GetRaisingPartQuantity(SelectedPart) >= SorcererStreetInventory.MaximumRaisingPartQuantity)
            {
                ShowMessage("You can't own more of this part.");
            }
            else
            {
                AskToBuy("1 " + SelectedPart.Card.Name, Stock.GetPrice(SelectedPart));
            }
        }

        private void CloseList()
        {
            if (HasOpenCategory)
            {
                ShowPacks(Stock.ListPartPack.Count + ListCategory.IndexOf(OpenCategory));
            }
            else
            {
                RemoveScreen(this);
            }
        }

        private void ShowMessage(string MessageText)
        {
            IsAsking = true;
            IsAskingToBuy = false;
            QuestionBox.Ask(MessageText, 0);
            QuestionBox.ListChoice.Add("Return");
        }

        private void AskToBuy(string SoldName, uint Price)
        {
            if (!Money.CanPay(Price))
            {
                ShowMessage("You don't have enough money.");
                return;
            }

            IsAsking = true;
            IsAskingToBuy = true;
            QuestionBox.Ask("Buy " + SoldName + "\nfor " + Price + " cr?", NoChoice);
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
            if (IsAskingToBuy && QuestionBox.ChosenIndex == YesChoice)
            {
                BuySelectedRow();
            }
        }

        private void BuySelectedRow()
        {
            RaisingPartPack SelectedPack = GetSelectedPack();
            if (SelectedPack == null)
            {
                ActivePlayer.Inventory.AddRaisingPart(SelectedPart, 1);
                Money.Pay(Stock.GetPrice(SelectedPart));
            }
            else
            {
                ListNewPart.Clear();
                ListDrawnPart.AddRange(SelectedPack.DrawParts(Species.ListPart));
                foreach (RaisingPart DrawnPart in ListDrawnPart)
                {
                    if (ActivePlayer.Inventory.GetRaisingPartQuantity(DrawnPart) == 0)
                    {
                        ListNewPart.Add(DrawnPart);
                    }

                    ActivePlayer.Inventory.AddRaisingPart(DrawnPart, 1);
                }

                Money.Pay(SelectedPack.Price);
            }

            UpdateUnaffordableRows();
        }

        private string GetHelpText()
        {
            if (ListDrawnPart.Count > 0)
            {
                return "The parts of this pack are yours";
            }

            if (SelectedPart != null)
            {
                return SelectedPart.Card.Name + " (" + ActivePlayer.Inventory.GetRaisingPartQuantity(SelectedPart) + " in possession)";
            }

            if (GetSelectedPack() != null)
            {
                return "Buy a pack of random parts";
            }

            if (RowList.CursorIndex == RowList.ListRow.Count - 1)
            {
                return "Return to the previous list";
            }

            return "Buy these parts one by one";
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

            g.DrawString(fntOxanimumBoldTitle, "CREATURE PARTS", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            Money.Draw(g);
            RowList.Draw(g);

            Vector2 BoxPosition = new Vector2(BoxX, BoxY) * Ratio;
            RaisingPartPack SelectedPack = GetSelectedPack();
            if (ListDrawnPart.Count > 0)
            {
                DrawBox(g, BoxPosition, Ratio);
                DrawDrawnParts(g, BoxPosition, Ratio);
            }
            else if (SelectedPart != null)
            {
                DrawBox(g, BoxPosition, Ratio);
                DrawSelectedPart(g, BoxPosition, Ratio);
            }
            else if (SelectedPack != null)
            {
                DrawBox(g, BoxPosition, Ratio);
                DrawSelectedPack(g, SelectedPack, BoxPosition, Ratio);
            }

            g.DrawString(fntOxanimumRegular, GetHelpText(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);

            if (IsAsking)
            {
                QuestionBox.Draw(g);
            }
        }

        private static void DrawBox(CustomSpriteBatch g, Vector2 BoxPosition, float Ratio)
        {
            MenuHelper.DrawBox(g, BoxPosition, (int)(BoxWidth * Ratio), (int)(BoxHeight * Ratio));
        }

        private void DrawSelectedPack(CustomSpriteBatch g, RaisingPartPack SelectedPack, Vector2 BoxPosition, float Ratio)
        {
            Vector2 LinePosition = BoxPosition + new Vector2(BoxMargin, BoxMargin) * Ratio;
            Vector2 NextLine = new Vector2(0, TextLineHeight * Ratio);
            g.DrawString(fntPartText, SelectedPack.Name, LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            g.DrawString(fntPartText, "Random parts of these rarities:", LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            foreach (KeyValuePair<Card.CardRarities, int> PartCount in SelectedPack.DicPartCountByRarity)
            {
                for (int P = 0; P < PartCount.Value; ++P)
                {
                    MenuHelper.DrawIcon(g, CardSymbols.Symbols.GetRarityIcon(PartCount.Key), LinePosition);
                    LinePosition.X += IconStep * Ratio;
                }
            }
        }

        private void DrawSelectedPart(CustomSpriteBatch g, Vector2 BoxPosition, float Ratio)
        {
            DrawPart(g, SelectedPart, BoxPosition + new Vector2(BoxMargin, BoxMargin) * Ratio, PartWidth, PartHeight, Ratio);

            Vector2 LinePosition = BoxPosition + new Vector2(TextX, BoxMargin) * Ratio;
            Vector2 NextLine = new Vector2(0, TextLineHeight * Ratio);
            g.DrawString(fntPartText, SelectedPart.Card.Name, LinePosition, SorcererStreetMap.TextColor);
            MenuHelper.DrawIcon(g, CardSymbols.Symbols.GetRarityIcon(SelectedPart.Card.Rarity), BoxPosition + new Vector2(BoxWidth - BoxMargin * 2, BoxMargin) * Ratio);
            LinePosition += NextLine;
            g.DrawString(fntPartText, "Price " + Stock.GetPrice(SelectedPart) + " cr", LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            g.DrawString(fntPartText, "Skill Points " + SelectedPart.SkillPoints, LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            if (SelectedPart.Card.MagicCost != 0)
            {
                g.DrawString(fntPartText, "Cost " + SelectedPart.Card.MagicCost.ToString("+0;-0") + " G", LinePosition, SorcererStreetMap.TextColor);
                LinePosition += NextLine;
            }

            RulesText.Draw(g, LinePosition);
        }

        private void DrawDrawnParts(CustomSpriteBatch g, Vector2 BoxPosition, float Ratio)
        {
            float RowX = (BoxWidth - (ListDrawnPart.Count - 1) * DrawnPartStep - DrawnPartWidth) / 2f;
            for (int P = 0; P < ListDrawnPart.Count; ++P)
            {
                RaisingPart DrawnPart = ListDrawnPart[P];
                Vector2 PartPosition = BoxPosition + new Vector2(RowX + P * DrawnPartStep, BoxMargin * 2) * Ratio;
                DrawPart(g, DrawnPart, PartPosition, DrawnPartWidth, DrawnPartHeight, Ratio);
                if (ListNewPart.Contains(DrawnPart))
                {
                    MenuHelper.DrawNewCardBadge(g, PartPosition - new Vector2(18, 18) * Ratio, Constants.Height / 720f);
                }

                Vector2 QuantityPosition = PartPosition + new Vector2(DrawnPartWidth / 2, DrawnPartHeight + TextLineHeight / 2) * Ratio;
                g.DrawStringCentered(fntPartText, "x" + ActivePlayer.Inventory.GetRaisingPartQuantity(DrawnPart), QuantityPosition, SorcererStreetMap.TextColor);
            }
        }

        private void DrawPart(CustomSpriteBatch g, RaisingPart ShownPart, Vector2 PartPosition, int Width, int Height, float Ratio)
        {
            Rectangle PartArea = new Rectangle((int)PartPosition.X, (int)PartPosition.Y, (int)(Width * Ratio), (int)(Height * Ratio));
            g.Draw(PartIllustrations.LoadIllustration(ShownPart.Card), PartArea, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0f);
        }
    }
}
