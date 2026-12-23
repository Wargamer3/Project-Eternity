using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterSideScreen : GameScreen
    {
        private enum SideRows
        {
            Creature, Item, Enchant,
            HP, MaxHP, ST, SupportSTBonus,
            CardsInHand, CardsInDeck, Gold, Rank, CompletedLaps,
            FireTerritories, WaterTerritories, EarthTerritories, AirTerritories, SummonedCreatures,
            Return,
        }

        private const int SideX = 2300;
        private const int SideY = 400;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly BattleTesterSetup Setup;
        private readonly BattleTesterSide EditedSide;
        private readonly LobbyNumberInput NumberInput;
        private readonly List<SideRows> ListSideRow;

        private LobbyMenuList MenuList;
        private LobbyQuestionBox CardQuestion;
        private bool IsAskingCard;
        private CardFolderGrid CardGrid;
        private EditBookCardListFilterScreen CardSelectionScreen;
        private SideRows ActiveRow;

        public BattleTesterSideScreen(BattleTesterSetup Setup, BattleTesterSide EditedSide)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Setup = Setup;
            this.EditedSide = EditedSide;
            NumberInput = new LobbyNumberInput();
            ListSideRow = new List<SideRows>();
            foreach (SideRows SideRow in Enum.GetValues(typeof(SideRows)))
            {
                ListSideRow.Add(SideRow);
            }
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            CardQuestion = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            CardGrid = new CardFolderGrid(Content);
            UpdateRows();
        }

        private void UpdateRows()
        {
            MenuList.ListRow.Clear();
            foreach (SideRows ShownRow in ListSideRow)
            {
                MenuList.ListRow.Add(GetRowText(ShownRow));
            }
        }

        private string GetRowText(SideRows ShownRow)
        {
            switch (ShownRow)
            {
                case SideRows.Creature:
                    return "Creature: " + EditedSide.Creature.Name;

                case SideRows.Item:
                    return "Item: " + EditedSide.GetItemName();

                case SideRows.Enchant:
                    return "Enchant: " + EditedSide.GetEnchantNames();

                case SideRows.Return:
                    return "Return";
            }

            int ShownNumber = GetNumber(ShownRow);
            if (NumberInput.IsOpen && ShownRow == ActiveRow)
            {
                ShownNumber = NumberInput.Value;
            }

            return GetNumberName(ShownRow) + ": " + ShownNumber;
        }

        private static string GetNumberName(SideRows NumberRow)
        {
            switch (NumberRow)
            {
                case SideRows.MaxHP:
                    return "Max HP";

                case SideRows.SupportSTBonus:
                    return "Support ST Bonus (x10)";

                case SideRows.CardsInHand:
                    return "Cards in Hand";

                case SideRows.CardsInDeck:
                    return "Cards in Deck";

                case SideRows.CompletedLaps:
                    return "Completed Laps";

                case SideRows.FireTerritories:
                    return "Fire Territories";

                case SideRows.WaterTerritories:
                    return "Water Territories";

                case SideRows.EarthTerritories:
                    return "Earth Territories";

                case SideRows.AirTerritories:
                    return "Air Territories";

                case SideRows.SummonedCreatures:
                    return "Creatures on the Map";

                default:
                    return NumberRow.ToString();
            }
        }

        private int GetNumber(SideRows NumberRow)
        {
            BattleCreatureInfo Combatant = EditedSide.Combatant;
            switch (NumberRow)
            {
                case SideRows.HP:
                    return EditedSide.HP;

                case SideRows.MaxHP:
                    return EditedSide.Creature.MaxHP;

                case SideRows.ST:
                    return EditedSide.ST;

                case SideRows.SupportSTBonus:
                    return EditedSide.SupportSTBonus;

                case SideRows.CardsInHand:
                    return Combatant.Owner.ListCardInHand.Count;

                case SideRows.CardsInDeck:
                    return Combatant.Owner.ListRemainingCardInDeck.Count;

                case SideRows.Gold:
                    return Combatant.Owner.Gold;

                case SideRows.Rank:
                    return Combatant.OwnerTeam.Rank;

                case SideRows.CompletedLaps:
                    return Combatant.Owner.CompletedLaps;

                case SideRows.FireTerritories:
                    return Setup.GetTerritoryCount(CreatureCard.ElementalAffinity.Fire, EditedSide);

                case SideRows.WaterTerritories:
                    return Setup.GetTerritoryCount(CreatureCard.ElementalAffinity.Water, EditedSide);

                case SideRows.EarthTerritories:
                    return Setup.GetTerritoryCount(CreatureCard.ElementalAffinity.Earth, EditedSide);

                case SideRows.AirTerritories:
                    return Setup.GetTerritoryCount(CreatureCard.ElementalAffinity.Air, EditedSide);

                default:
                    return Setup.GetSummonedCreatureCount(EditedSide);
            }
        }

        private void SetNumber(SideRows NumberRow, int ChosenNumber)
        {
            BattleCreatureInfo Combatant = EditedSide.Combatant;
            switch (NumberRow)
            {
                case SideRows.HP:
                    EditedSide.HP = ChosenNumber;
                    break;

                case SideRows.MaxHP:
                    EditedSide.Creature.MaxHP = ChosenNumber;
                    break;

                case SideRows.ST:
                    EditedSide.ST = ChosenNumber;
                    break;

                case SideRows.SupportSTBonus:
                    EditedSide.SupportSTBonus = ChosenNumber;
                    break;

                case SideRows.CardsInHand:
                    SetCardCount(Combatant.Owner.ListCardInHand, ChosenNumber);
                    break;

                case SideRows.CardsInDeck:
                    SetCardCount(Combatant.Owner.ListRemainingCardInDeck, ChosenNumber);
                    break;

                case SideRows.Gold:
                    Combatant.Owner.Gold = ChosenNumber;
                    break;

                case SideRows.Rank:
                    Combatant.OwnerTeam.Rank = ChosenNumber;
                    break;

                case SideRows.CompletedLaps:
                    Combatant.Owner.CompletedLaps = ChosenNumber;
                    break;

                case SideRows.FireTerritories:
                    Setup.SetTerritoryCount(CreatureCard.ElementalAffinity.Fire, EditedSide, ChosenNumber);
                    break;

                case SideRows.WaterTerritories:
                    Setup.SetTerritoryCount(CreatureCard.ElementalAffinity.Water, EditedSide, ChosenNumber);
                    break;

                case SideRows.EarthTerritories:
                    Setup.SetTerritoryCount(CreatureCard.ElementalAffinity.Earth, EditedSide, ChosenNumber);
                    break;

                case SideRows.AirTerritories:
                    Setup.SetTerritoryCount(CreatureCard.ElementalAffinity.Air, EditedSide, ChosenNumber);
                    break;
            }
        }

        private static void SetCardCount(List<Card> ListCard, int CardCount)
        {
            while (ListCard.Count < CardCount)
            {
                ListCard.Add(new CreatureCard("Dummy"));
            }

            while (ListCard.Count > CardCount)
            {
                ListCard.RemoveAt(0);
            }
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (CardSelectionScreen != null)
            {
                UseSelectedCard();
                UpdateRows();
                return;
            }

            if (IsAskingCard)
            {
                UpdateCardQuestion();
                return;
            }

            if (NumberInput.IsOpen)
            {
                NumberInput.Update();
                if (!NumberInput.IsOpen)
                {
                    SetNumber(ActiveRow, NumberInput.Value);
                }

                UpdateRows();
                return;
            }

            MenuList.Update(gameTime);
            ActiveRow = ListSideRow[MenuList.CursorIndex];

            if (InputHelper.InputConfirmPressed())
            {
                OpenActiveRow();
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void OpenActiveRow()
        {
            switch (ActiveRow)
            {
                case SideRows.Creature:
                    OpenCardSelection();
                    break;

                case SideRows.Item:
                    OpenCardChoice(EditedSide.Item != null);
                    break;

                case SideRows.Enchant:
                    OpenCardChoice(EditedSide.HasEnchant());
                    break;

                case SideRows.SummonedCreatures:
                    OpenCardChoice(Setup.GetSummonedCreatureCount(EditedSide) > 0);
                    break;

                case SideRows.Return:
                    RemoveScreen(this);
                    break;

                case SideRows.Gold:
                    NumberInput.Open(GetNumber(ActiveRow), 0, 99990, 10);
                    break;

                case SideRows.Rank:
                    NumberInput.Open(GetNumber(ActiveRow), 1, 4, 1);
                    break;

                case SideRows.HP:
                case SideRows.MaxHP:
                    NumberInput.Open(GetNumber(ActiveRow), 1, 999, 1);
                    break;

                case SideRows.ST:
                    NumberInput.Open(GetNumber(ActiveRow), 0, 999, 1);
                    break;

                default:
                    NumberInput.Open(GetNumber(ActiveRow), 0, 99, 1);
                    break;
            }
        }

        private void OpenCardChoice(bool HasCardToRemove)
        {
            if (!HasCardToRemove)
            {
                OpenCardSelection();
                return;
            }

            IsAskingCard = true;
            CardQuestion.Ask(MenuList.ListRow[MenuList.CursorIndex], 2);
            CardQuestion.ListChoice.Add("Choose a Card");
            CardQuestion.ListChoice.Add("Remove");
            CardQuestion.ListChoice.Add("Return");
        }

        private void UpdateCardQuestion()
        {
            CardQuestion.Update();
            if (CardQuestion.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            IsAskingCard = false;
            switch (CardQuestion.ChosenIndex)
            {
                case 0:
                    OpenCardSelection();
                    break;

                case 1:
                    RemoveActiveCard();
                    UpdateRows();
                    break;
            }
        }

        private void RemoveActiveCard()
        {
            switch (ActiveRow)
            {
                case SideRows.Item:
                    EditedSide.Item = null;
                    break;

                case SideRows.Enchant:
                    EditedSide.RemoveEnchants();
                    break;

                case SideRows.SummonedCreatures:
                    Setup.RemoveSummonedCreatures(EditedSide);
                    break;
            }
        }

        private void OpenCardSelection()
        {
            BookCollectionScreen.Filters CardFilter = BookCollectionScreen.Filters.AllCreatures;
            Card LastCard = null;
            switch (ActiveRow)
            {
                case SideRows.Creature:
                    LastCard = EditedSide.Creature;
                    break;

                case SideRows.Item:
                    CardFilter = BookCollectionScreen.Filters.Items;
                    LastCard = EditedSide.Item;
                    break;

                case SideRows.Enchant:
                    CardFilter = BookCollectionScreen.Filters.Enchants;
                    break;
            }

            SorcererStreetBattleParams Params = Setup.Params;
            CardSelectionScreen = new EditBookCardListFilterScreen(Setup.AllCardsBook, CardGrid, CardFilter, LastCard, true, Params.DicUnitType, Params.DicRequirement, Params.DicEffect,
                Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            PushScreen(CardSelectionScreen);
        }

        private void UseSelectedCard()
        {
            List<Card> ListSelectedCard = CardSelectionScreen.ListSelectedCard;
            CardSelectionScreen = null;
            if (ListSelectedCard == null)
            {
                return;
            }

            Card SelectedCard = ListSelectedCard[0];
            SelectedCard.LoadCardAssets(GameScreen.ContentFallback);
            switch (ActiveRow)
            {
                case SideRows.Creature:
                    EditedSide.SetCreature(SelectedCard as CreatureCard);
                    break;

                case SideRows.Item:
                    EditedSide.Item = SelectedCard;
                    break;

                case SideRows.Enchant:
                    Setup.CastEnchant(EditedSide, SelectedCard as SpellCard);
                    break;

                case SideRows.SummonedCreatures:
                    Setup.SummonCreature(EditedSide, SelectedCard as CreatureCard);
                    break;
            }
        }

        private string GetHelpText()
        {
            if (NumberInput.IsOpen)
            {
                return NumberInput.GetHelpText();
            }

            switch (ActiveRow)
            {
                case SideRows.Creature:
                    return "Choose the creature that fights";

                case SideRows.Item:
                    return "Choose the item used in the battle";

                case SideRows.Enchant:
                    return "Cast an enchantment on this creature and its owner";

                case SideRows.SummonedCreatures:
                    return "Add creatures counted by name or element";

                case SideRows.Return:
                    return "Return to the battle tester";

                default:
                    return "Change this value";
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

            g.DrawString(fntOxanimumBoldTitle, EditedSide.SideName.ToUpper(), new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            MenuList.Draw(g);
            EditedSide.Draw(g, fntOxanimumRegular, SideX, SideY, ColorText);

            g.DrawString(fntOxanimumRegular, GetHelpText(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);

            if (IsAskingCard)
            {
                CardQuestion.Draw(g);
            }
        }
    }
}
