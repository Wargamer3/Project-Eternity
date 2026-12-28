using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BookCollectionScreen : GameScreen
    {
        public enum Filters { AllCreatures, NeutralCreatures, FireCreatures, WaterCreatures, EarthCreatures, AirCreatures, MultiCreatures, Items, Spells, NewCards, AllCards, Catalog, Enchants }

        #region Ressources

        private readonly CardSymbols Symbols;
        private readonly IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly CardBook WorkingBook;
        private readonly Filters Filter;
        private readonly string FilterHelp;
        private readonly CardFolderGrid CardGrid;

        private VisibleCardIllustrations CardIllustrations;
        private LobbyQuestionBox QuestionBox;
        private bool ShowsMessage;
        private bool ShowsInformation = true;

        public BookCollectionScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, CardBook WorkingBook, CardFolderGrid CardGrid, Filters Filter, string FilterHelp)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.WorkingBook = WorkingBook;
            this.CardGrid = CardGrid;
            this.Filter = Filter;
            this.FilterHelp = FilterHelp;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            CardGrid.ShowCards(GetShownCards());
            CardIllustrations = new VisibleCardIllustrations(Content);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
        }

        private List<CardInfo> GetShownCards()
        {
            if (Filter == Filters.Catalog)
            {
                return CardBook.LoadAllCardsBook().ListCard;
            }

            List<CardInfo> ListShownCard = new List<CardInfo>();
            foreach (CardInfo OwnedCard in ActivePlayer.Inventory.GlobalBook.ListCard)
            {
                if (OwnedCard.QuantityOwned > 0 && IsInFilter(OwnedCard, Filter))
                {
                    ListShownCard.Add(OwnedCard);
                }
            }

            return ListShownCard;
        }

        public static bool IsInFilter(CardInfo OwnedCard, Filters Filter)
        {
            CreatureCard OwnedCreature = OwnedCard.Card as CreatureCard;
            switch (Filter)
            {
                case Filters.AllCreatures:
                    return OwnedCreature != null;

                case Filters.NeutralCreatures:
                    return HasSingleElement(OwnedCreature, CreatureCard.ElementalAffinity.Neutral);

                case Filters.FireCreatures:
                    return HasSingleElement(OwnedCreature, CreatureCard.ElementalAffinity.Fire);

                case Filters.WaterCreatures:
                    return HasSingleElement(OwnedCreature, CreatureCard.ElementalAffinity.Water);

                case Filters.EarthCreatures:
                    return HasSingleElement(OwnedCreature, CreatureCard.ElementalAffinity.Earth);

                case Filters.AirCreatures:
                    return HasSingleElement(OwnedCreature, CreatureCard.ElementalAffinity.Air);

                case Filters.MultiCreatures:
                    return OwnedCreature != null && OwnedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length > 1;

                case Filters.Items:
                    return OwnedCard.Card.CardType == ItemCard.ItemCardType;

                case Filters.Spells:
                    return OwnedCard.Card.CardType == SpellCard.SpellCardType;

                case Filters.NewCards:
                    return OwnedCard.IsNewlyAcquired;

                case Filters.Enchants:
                    SpellCard OwnedSpell = OwnedCard.Card as SpellCard;
                    return OwnedSpell != null && OwnedSpell.IsEnchant() && OwnedSpell.ListSpell.Count > 0;

                default:
                    return true;
            }
        }

        private static bool HasSingleElement(CreatureCard OwnedCreature, CreatureCard.ElementalAffinity Element)
        {
            if (OwnedCreature == null)
            {
                return false;
            }

            CreatureCard.ElementalAffinity[] ArrayElement = OwnedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
            return ArrayElement.Length == 1 && ArrayElement[0] == Element;
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (ShowsMessage)
            {
                QuestionBox.Update();
                if (QuestionBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
                {
                    ShowsMessage = false;
                }

                return;
            }

            CardGrid.Update(gameTime);
            CardIllustrations.Update(CardGrid.GetOpenFolder().ListCard, CardGrid.GetFirstVisibleCard(), CardGrid.GetLastVisibleCard());

            if (InputHelper.InputConfirmPressed())
            {
                if (CardGrid.IsCardSelected())
                {
                    OpenCardCount(CardGrid.GetSelectedCard().Card);
                }
                else
                {
                    CardGrid.OpenSelectedFolder();
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                if (Filter == Filters.NewCards)
                {
                    foreach (CardInfo SeenCard in CardGrid.GetOpenFolder().ListCard)
                    {
                        SeenCard.IsNewlyAcquired = false;
                    }
                }

                RemoveScreen(this);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsInformation = !ShowsInformation;
            }
        }

        private void OpenCardCount(Card ChosenCard)
        {
            CardInfo OwnedCard = ActivePlayer.Inventory.GlobalBook.GetCard(ChosenCard);
            if (OwnedCard == null || OwnedCard.QuantityOwned == 0)
            {
                QuestionBox.Ask("You don't have that yet.", 0);
                QuestionBox.ListChoice.Add("Return");
                ShowsMessage = true;
                return;
            }

            CardInfo BookCard = WorkingBook.GetCard(ChosenCard);
            if (BookCard == null && !WorkingBook.HasRoomForCard(ChosenCard))
            {
                QuestionBox.Ask("A book holds up to " + CardBook.MaximumRaisedCreatureCount + "\ncreatures that you raised.", 0);
                QuestionBox.ListChoice.Add("Return");
                ShowsMessage = true;
                return;
            }

            if (BookCard == null)
            {
                BookCard = new CardInfo(OwnedCard.Card.Copy(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget), 0);
                WorkingBook.AddCard(BookCard);
            }

            PushScreen(new EditBookCardScreen(ActivePlayer, WorkingBook, BookCard));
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

            g.DrawString(fntOxanimumBoldTitle, "BOOK EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, ActivePlayer.Name, WorkingBook);

            CardGrid.DrawFolders(g);
            List<CardInfo> ListShownCard = CardGrid.GetOpenFolder().ListCard;
            for (int C = CardGrid.GetFirstVisibleCard(); C < CardGrid.GetLastVisibleCard(); ++C)
            {
                Card ShownCard = ListShownCard[C].Card;
                CardInfo OwnedCard = ActivePlayer.Inventory.GlobalBook.GetCard(ShownCard);
                CardInfo BookCard = WorkingBook.GetCard(ShownCard);
                byte QuantityInBook = 0;
                if (BookCard != null)
                {
                    QuantityInBook = BookCard.QuantityOwned;
                }

                Rectangle Cell = CardGrid.GetCardRectangle(C, Ratio);
                if (OwnedCard == null || OwnedCard.QuantityOwned == 0)
                {
                    g.Draw(MenuHelper.sprCardBack, Cell, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                }
                else
                {
                    g.Draw(CardIllustrations.GetIllustration(OwnedCard.CardSkin), Cell, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                    EditBookCardListScreen.DrawCardCount(g, fntMenuText, QuantityInBook + "/" + OwnedCard.QuantityOwned, Cell, Ratio);
                }
            }

            CardGrid.DrawCursorAndScrollbar(g);

            if (ShowsInformation)
            {
                SorcererStreetInventoryScreen.DrawBookInformationSmall(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, WorkingBook);
            }

            string HelpText;
            if (CardGrid.IsCardSelected())
            {
                HelpText = CardGrid.GetSelectedCard().Card.GetNameWithSeries();
            }
            else
            {
                HelpText = CardGrid.GetFolderHelp(FilterHelp);
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            CardGrid.DrawHints(g, fntMenuText, "Select", ColorText);

            if (ShowsMessage)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
