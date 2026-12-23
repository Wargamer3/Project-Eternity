using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.UI;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditBookCardListFilterScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntMenuText;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntOxanimumBoldTitle;

        private Texture2D sprExtraFrame;

        #endregion

        private readonly CardBook GlobalBook;
        public List<Card> ListSelectedCard;

        private readonly CardFolderGrid CardGrid;
        private VisibleCardIllustrations CardIllustrations;
        private bool DrawBackground;

        private CardSymbols Symbols;
        private IconHolder Icons;

        public Dictionary<string, Unit> DicUnitType;
        public Dictionary<string, BaseSkillRequirement> DicRequirement;
        public Dictionary<string, BaseEffect> DicEffect;
        public Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;
        public Dictionary<string, ManualSkillTarget> DicManualSkillTarget;

        public EditBookCardListFilterScreen(CardBook GlobalBook, CardFolderGrid CardGrid, BookCollectionScreen.Filters Filter, Card LastCard, bool DrawBackground,
            Dictionary<string, Unit> DicUnitType, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.GlobalBook = GlobalBook;
            this.CardGrid = CardGrid;
            this.DrawBackground = DrawBackground;
            ListSelectedCard = new List<Card>();
            CardGrid.ShowCards(GetFilteredCards(Filter));
            if (LastCard != null)
            {
                CardGrid.SelectCard(LastCard);
            }

            Symbols = CardSymbols.Symbols;
            Icons = IconHolder.Icons;

            this.DicUnitType = DicUnitType;
            this.DicRequirement = DicRequirement;
            this.DicEffect = DicEffect;
            this.DicAutomaticSkillTarget = DicAutomaticSkillTarget;
            this.DicManualSkillTarget = DicManualSkillTarget;
        }

        private List<CardInfo> GetFilteredCards(BookCollectionScreen.Filters Filter)
        {
            List<CardInfo> ListFilteredCard = new List<CardInfo>();
            foreach (CardInfo ActiveCard in GlobalBook.ListCard)
            {
                if (!string.IsNullOrEmpty(GlobalBook.Category) && ActiveCard.Card.Category != GlobalBook.Category)
                {
                    continue;
                }

                if (BookCollectionScreen.IsInFilter(ActiveCard, Filter))
                {
                    ListFilteredCard.Add(ActiveCard);
                }
            }

            return ListFilteredCard;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            CardIllustrations = new VisibleCardIllustrations(Content, CardGrid);
        }

        public override void Unload()
        {
            CardIllustrations.Release();
        }

        public override void Update(GameTime gameTime)
        {
            CardGrid.Update(gameTime);
            CardIllustrations.Update();

            if (InputHelper.InputConfirmPressed())
            {
                if (CardGrid.IsCardSelected())
                {
                    ListSelectedCard.Add(CardGrid.GetSelectedCard().Card.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget));
                    RemoveScreen(this);
                }
                else
                {
                    CardGrid.OpenSelectedFolder();
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                if (ListSelectedCard != null)
                {
                    ListSelectedCard.Clear();
                }

                ListSelectedCard = null;
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (DrawBackground)
            {
                SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);
            }

            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            CardGrid.DrawFolders(g);
            List<CardInfo> ListShownCard = CardGrid.GetOpenFolder().ListCard;
            for (int C = CardGrid.GetFirstVisibleCard(); C < CardGrid.GetLastVisibleCard(); ++C)
            {
                Rectangle Cell = CardGrid.GetCardRectangle(C, Ratio);
                g.Draw(VisibleCardIllustrations.GetIllustration(ListShownCard[C].Card), Cell, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                EditBookCardListScreen.DrawCardCount(g, fntMenuText, ListShownCard[C].QuantityOwned.ToString(), Cell, Ratio);
            }

            CardGrid.DrawCursorAndScrollbar(g);

            float DrawX = (int)(210 * Ratio);
            float DrawY = (int)(58 * Ratio);
            g.DrawString(fntOxanimumBoldTitle, "CHOOSE A CARD", new Vector2(DrawX, DrawY), ColorText);

            SorcererStreetInventoryScreen.DrawBookInformationSmall(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, GlobalBook);

            DrawX = (int)(212 * Ratio);
            DrawY = (int)(2008 * Ratio);
            string HelpText;
            if (CardGrid.IsCardSelected())
            {
                HelpText = CardGrid.GetSelectedCard().Card.GetNameWithSeries();
            }
            else
            {
                HelpText = CardGrid.GetFolderHelp("Choose a card");
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2(DrawX, DrawY), ColorText);
            CardGrid.DrawHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
