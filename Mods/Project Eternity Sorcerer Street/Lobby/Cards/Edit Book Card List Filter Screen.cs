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
        public enum Filters { All, Creatures, Neutral, Fire, Water, Earth, Air, Dual, Item, Spell, EnchantPlayer, EnchantCreature, }


        #region Ressources

        private SpriteFont fntMenuText;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntOxanimumBoldTitle;

        private Texture2D sprExtraFrame;

        #endregion

        private readonly string ActivePlayerName;
        private readonly CardBook ActiveBook;
        private readonly CardBook GlobalBook;
        private string Category;
        private readonly List<CardInfo> ListAvailableCard;
        private readonly List<CardInfo> ListFilteredCard;
        private readonly List<int> ListLoadedCell;
        public List<Card> ListSelectedCard;

        private readonly LobbyCardGrid CardGrid;
        private bool DrawBackground;

        private CardSymbols Symbols;
        private IconHolder Icons;

        public Dictionary<string, Unit> DicUnitType;
        public Dictionary<string, BaseSkillRequirement> DicRequirement;
        public Dictionary<string, BaseEffect> DicEffect;
        public Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;
        public Dictionary<string, ManualSkillTarget> DicManualSkillTarget;

        public EditBookCardListFilterScreen(CardBook GlobalBook, Filters Filter, Card LastCard, bool DrawBackground, Dictionary<string, Unit> DicUnitType, Dictionary<string,
            BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string,
            ManualSkillTarget> DicManualSkillTarget)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.GlobalBook = ActiveBook = GlobalBook;
            this.DrawBackground = DrawBackground;
            this.Category = ActiveBook.Category;
            ActivePlayerName = string.Empty;
            ListAvailableCard = new List<CardInfo>();
            ListFilteredCard = new List<CardInfo>();
            ListLoadedCell = new List<int>();
            ListSelectedCard = new List<Card>();
            CardGrid = new LobbyCardGrid();
            SetAvailableCards();
            FillCardList(Filter, LastCard);
            CardGrid.CellCount = ListFilteredCard.Count;
            CardGrid.SelectCell(CardGrid.CursorIndex);

            Symbols = CardSymbols.Symbols;
            Icons = IconHolder.Icons;

            this.DicUnitType = DicUnitType;
            this.DicRequirement = DicRequirement;
            this.DicEffect = DicEffect;
            this.DicAutomaticSkillTarget = DicAutomaticSkillTarget;
            this.DicManualSkillTarget = DicManualSkillTarget;
        }

        private void SetAvailableCards()
        {
            if (string.IsNullOrEmpty(Category))
            {
                ListAvailableCard.AddRange(GlobalBook.ListCard);
            }
            else
            {
                foreach (CardInfo ActiveCard in GlobalBook.ListCard)
                {
                    if (ActiveCard.Card.Category != Category)
                    {
                        continue;
                    }

                    ListAvailableCard.Add(ActiveCard);
                }
            }
        }

        private void FillCardList(Filters Filter, Card LastCard)
        {
            switch (Filter)
            {
                case Filters.All:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        if (!string.IsNullOrEmpty(Category) && ActiveCard.Card.Category != Category)
                        {
                            continue;
                        }

                        if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                        {
                            CardGrid.CursorIndex = ListFilteredCard.Count;
                        }

                        ListFilteredCard.Add(ActiveCard);
                    }
                    break;

                #region Creatures

                case Filters.Creatures:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                            {
                                CardGrid.CursorIndex = ListFilteredCard.Count;
                            }

                            ListFilteredCard.Add(ActiveCard);
                        }
                    }
                    break;

                case Filters.Neutral:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length == 1
                                && ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Neutral)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Fire:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length == 1
                                && ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Fire)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Water:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length == 1
                                && ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Water)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Earth:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length == 1
                                && ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Earth)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Air:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length == 1
                                && ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Air)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Dual:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        CreatureCard ActiveCreatureCard = ActiveCard.Card as CreatureCard;
                        if (ActiveCreatureCard != null)
                        {
                            if (ActiveCreatureCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Length > 1)
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.Item:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        ItemCard ActiveItemCard = ActiveCard.Card as ItemCard;
                        if (ActiveItemCard != null)
                        {
                            if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                            {
                                CardGrid.CursorIndex = ListFilteredCard.Count;
                            }

                            ListFilteredCard.Add(ActiveCard);
                        }
                    }
                    break;

                #endregion

                case Filters.Spell:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        SpellCard ActiveSpellCard = ActiveCard.Card as SpellCard;
                        if (ActiveSpellCard != null)
                        {
                            if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                            {
                                CardGrid.CursorIndex = ListFilteredCard.Count;
                            }

                            ListFilteredCard.Add(ActiveCard);
                        }
                    }
                    break;

                case Filters.EnchantPlayer:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        SpellCard ActiveSpellCard = ActiveCard.Card as SpellCard;
                        if (ActiveSpellCard != null)
                        {
                            if (ActiveSpellCard.TargetsAllPlayers())
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;

                case Filters.EnchantCreature:
                    foreach (CardInfo ActiveCard in ListAvailableCard)
                    {
                        SpellCard ActiveSpellCard = ActiveCard.Card as SpellCard;
                        if (ActiveSpellCard != null)
                        {
                            {
                                if (LastCard != null && ActiveCard.Card.Name == LastCard.Name)
                                {
                                    CardGrid.CursorIndex = ListFilteredCard.Count;
                                }

                                ListFilteredCard.Add(ActiveCard);
                            }
                        }
                    }
                    break;
            }
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
        }

        public override void Unload()
        {
            foreach (int LoadedCell in ListLoadedCell)
            {
                ListFilteredCard[LoadedCell].Card.sprCard = null;
            }

            ListLoadedCell.Clear();
        }

        private void LoadNextVisibleIllustration()
        {
            for (int C = CardGrid.GetFirstVisibleCell(); C < CardGrid.GetLastVisibleCell(); ++C)
            {
                Card VisibleCard = ListFilteredCard[C].Card;
                if (VisibleCard.sprCard == null)
                {
                    VisibleCard.LoadCardAssets(Content);
                    ListLoadedCell.Add(C);
                    return;
                }
            }
        }

        private void UnloadHiddenIllustrations()
        {
            for (int L = ListLoadedCell.Count - 1; L >= 0; --L)
            {
                int LoadedCell = ListLoadedCell[L];
                if (LoadedCell >= CardGrid.GetFirstVisibleCell() && LoadedCell < CardGrid.GetLastVisibleCell())
                {
                    continue;
                }

                Card HiddenCard = ListFilteredCard[LoadedCell].Card;
                Content.UnloadAsset(HiddenCard.sprCard.Name);
                HiddenCard.sprCard = null;
                ListLoadedCell.RemoveAt(L);
            }
        }

        public override void Update(GameTime gameTime)
        {
            CardGrid.Update(gameTime);
            UnloadHiddenIllustrations();
            LoadNextVisibleIllustration();

            if (InputHelper.InputConfirmPressed() && ListFilteredCard.Count > 0)
            {
                Card SelectedCard = ListFilteredCard[CardGrid.CursorIndex].Card;
                Card CopyCard = ActiveBook.DicCardsByType[SelectedCard.CardType][SelectedCard.Path].Card.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                ListSelectedCard.Add(CopyCard);

                RemoveScreen(this);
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

            for (int C = CardGrid.GetFirstVisibleCell(); C < CardGrid.GetLastVisibleCell(); ++C)
            {
                Texture2D sprIllustration = ListFilteredCard[C].Card.sprCard;
                if (sprIllustration == null)
                {
                    sprIllustration = MenuHelper.sprCardBack;
                }

                Rectangle Cell = CardGrid.GetCellRectangle(C, Ratio);
                g.Draw(sprIllustration, Cell, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                EditBookCardListScreen.DrawCardCount(g, fntMenuText, ListFilteredCard[C].QuantityOwned.ToString(), Cell, Ratio);
            }

            CardGrid.DrawCursorAndScrollbar(g);

            float DrawX = (int)(210 * Ratio);
            float DrawY = (int)(58 * Ratio);
            g.DrawString(fntOxanimumBoldTitle, "BOOK EDIT", new Vector2(DrawX, DrawY), ColorText);

            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, ActivePlayerName, ActiveBook);

            SorcererStreetInventoryScreen.DrawBookInformationSmall(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, GlobalBook);

            DrawX = (int)(212 * Ratio);
            DrawY = (int)(2008 * Ratio);
            string HelpText = "Choose a card";
            if (ListFilteredCard.Count > 0)
            {
                HelpText = ListFilteredCard[CardGrid.CursorIndex].Card.Name;
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2(DrawX, DrawY), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);
        }
    }
}
