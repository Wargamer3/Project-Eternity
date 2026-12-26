using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The row of tabs that chooses which cards of a collection are shown.
    /// </summary>
    public sealed class CardFilterTabs
    {
        private enum CardFilters { All, Book, Favorites, Neutral, Fire, Water, Earth, Air, MultiElement, Items, Spells }

        // Measured on a screen 1080 pixels high.
        private const int FirstTabX = 48;
        private const int TabY = 96;
        private const int TabWidth = 91;
        private const int TabHeight = 44;
        private const int TabStep = 94;

        private readonly SpriteFont fntTab;
        private readonly CardFilters[] ArrayFilter;
        private readonly float Ratio;
        private int FilterIndex;

        public CardFilterTabs(SpriteFont fntTab)
        {
            this.fntTab = fntTab;
            ArrayFilter = Enum.GetValues<CardFilters>();
            Ratio = Constants.Height / 1080f;
        }

        // True when another tab was chosen.
        public bool Update()
        {
            int PreviousFilterIndex = FilterIndex;
            if (InputHelper.InputLButtonPressed() || KeyboardHelper.KeyPressed(Keys.Q))
            {
                FilterIndex = (FilterIndex + ArrayFilter.Length - 1) % ArrayFilter.Length;
            }
            else if (InputHelper.InputRButtonPressed() || KeyboardHelper.KeyPressed(Keys.E))
            {
                FilterIndex = (FilterIndex + 1) % ArrayFilter.Length;
            }
            else if (MouseHelper.InputLeftButtonPressed())
            {
                for (int F = 0; F < ArrayFilter.Length; F++)
                {
                    if (GetTabBounds(F).Contains(MouseHelper.MouseStateCurrent.Position))
                    {
                        FilterIndex = F;
                    }
                }
            }

            return FilterIndex != PreviousFilterIndex;
        }

        public bool IsShown(CollectionCard FilteredCard)
        {
            switch (ArrayFilter[FilterIndex])
            {
                case CardFilters.Book:
                    return FilteredCard.BookCount > 0;

                case CardFilters.Favorites:
                    return FilteredCard.Favorite != null;

                case CardFilters.Neutral:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.NeutralCreature;

                case CardFilters.Fire:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.FireCreature;

                case CardFilters.Water:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.WaterCreature;

                case CardFilters.Earth:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.EarthCreature;

                case CardFilters.Air:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.AirCreature;

                case CardFilters.MultiElement:
                    return FilteredCard.Category == BoardCardReward.RewardCategories.MultiElementCreature;

                case CardFilters.Items:
                    return FilteredCard.IsItem();

                case CardFilters.Spells:
                    return FilteredCard.IsSpell();

                default:
                    return true;
            }
        }

        // What the chosen tab shows, for the title of the screen.
        public string GetFilterName()
        {
            switch (ArrayFilter[FilterIndex])
            {
                case CardFilters.Book:
                    return "Cards in the book";

                case CardFilters.Favorites:
                    return "Favorite creatures";

                case CardFilters.Neutral:
                    return "Neutral creatures";

                case CardFilters.Fire:
                    return "Fire creatures";

                case CardFilters.Water:
                    return "Water creatures";

                case CardFilters.Earth:
                    return "Earth creatures";

                case CardFilters.Air:
                    return "Air creatures";

                case CardFilters.MultiElement:
                    return "Multi-element creatures";

                case CardFilters.Items:
                    return "Items";

                case CardFilters.Spells:
                    return "Spells";

                default:
                    return "All cards";
            }
        }

        private Rectangle GetTabBounds(int TabIndex)
        {
            int TabX = FirstTabX + TabIndex * TabStep;
            return new Rectangle(Convert.ToInt32(TabX * Ratio), Convert.ToInt32(TabY * Ratio), Convert.ToInt32(TabWidth * Ratio), Convert.ToInt32(TabHeight * Ratio));
        }

        public void Draw(CustomSpriteBatch g)
        {
            for (int F = 0; F < ArrayFilter.Length; F++)
            {
                Rectangle TabBounds = GetTabBounds(F);
                Color TabColor = BookScreen.RowColor;
                if (F == FilterIndex)
                {
                    TabColor = BookScreen.SelectionColor;
                }

                g.Draw(GameScreen.sprPixel, TabBounds, TabColor);
                switch (ArrayFilter[F])
                {
                    case CardFilters.All:
                        DrawLabel(g, "All", TabBounds);
                        break;

                    case CardFilters.Book:
                        DrawLabel(g, "Book", TabBounds);
                        break;

                    case CardFilters.Favorites:
                        DrawLabel(g, "Mine", TabBounds);
                        break;

                    case CardFilters.Neutral:
                        DrawIcon(g, CardSymbols.Symbols.sprElementNeutral, TabBounds);
                        break;

                    case CardFilters.Fire:
                        DrawIcon(g, CardSymbols.Symbols.sprElementFire, TabBounds);
                        break;

                    case CardFilters.Water:
                        DrawIcon(g, CardSymbols.Symbols.sprElementWater, TabBounds);
                        break;

                    case CardFilters.Earth:
                        DrawIcon(g, CardSymbols.Symbols.sprElementEarth, TabBounds);
                        break;

                    case CardFilters.Air:
                        DrawIcon(g, CardSymbols.Symbols.sprElementAir, TabBounds);
                        break;

                    case CardFilters.MultiElement:
                        DrawIcon(g, CardSymbols.Symbols.sprElementMulti, TabBounds);
                        break;

                    case CardFilters.Items:
                        DrawIcon(g, CardSymbols.Symbols.sprItemsWeapon, TabBounds);
                        break;

                    case CardFilters.Spells:
                        DrawIcon(g, CardSymbols.Symbols.sprSpellsSingle, TabBounds);
                        break;
                }
            }
        }

        private void DrawLabel(CustomSpriteBatch g, string Label, Rectangle TabBounds)
        {
            Vector2 LabelSize = fntTab.MeasureString(Label);
            g.DrawString(fntTab, Label, new Vector2(MathF.Round(TabBounds.Center.X - LabelSize.X / 2f), MathF.Round(TabBounds.Center.Y - LabelSize.Y / 2f)), Color.White);
        }

        private static void DrawIcon(CustomSpriteBatch g, Texture2D sprIcon, Rectangle TabBounds)
        {
            int IconHeight = TabBounds.Height * 3 / 4;
            int IconWidth = sprIcon.Width * IconHeight / sprIcon.Height;
            g.Draw(sprIcon, new Rectangle(TabBounds.Center.X - IconWidth / 2, TabBounds.Center.Y - IconHeight / 2, IconWidth, IconHeight), Color.White);
        }
    }
}
