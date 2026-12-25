using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelInfo : ActionPanelSorcererStreet
    {
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private int CursorIndex;
        private DynamicText WorldEnchantDescription;
        private readonly TextWrapCache WeatherWrap;
        private static readonly string[] ArrayMenuLabel = new string[] { "Hand Info", "Player Info", "Symbol Info", "Land Info", "Return" };

        public ActionPanelInfo(SorcererStreetMap Map)
            : base("Info", Map, true)
        {
            WeatherWrap = new TextWrapCache();
        }

        public ActionPanelInfo(SorcererStreetMap Map, int ActivePlayerIndex)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                if (CursorIndex == 1)
                {
                    AddToPanelListAndSelect(new ActionPanelPlayerSheet(Map));
                }
                else if (CursorIndex == 4)
                {
                    RemoveFromPanelList(this);
                }
            }
            else if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = 4;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++CursorIndex;
                if (CursorIndex > 4)
                {
                    CursorIndex = 0;
                }
            }
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelInfo(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            float MenuX = 126 * Ratio;
            float MenuY = 52 * Ratio;
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(MenuX, MenuY), Convert.ToInt32(300 * Ratio), Convert.ToInt32(257 * Ratio));
            g.DrawString(Map.fntMenuText, "Information Menu", new Vector2(MenuX + 40 * Ratio, MenuY + 24 * Ratio), SorcererStreetMap.TextColor);
            for (int M = 0; M < ArrayMenuLabel.Length; M++)
            {
                g.DrawString(Map.fntMenuText, ArrayMenuLabel[M], new Vector2(MenuX + 70 * Ratio, MenuY + (60 + 36 * M) * Ratio), SorcererStreetMap.TextColor);
            }

            MenuHelper.DrawNamedBox(g, "Information", new Vector2(434, 52) * Ratio, Convert.ToInt32(740 * Ratio), Convert.ToInt32(517 * Ratio));
            switch (CursorIndex)
            {
                case 0:
                    DrawHandInfo(g);
                    break;

                case 1:
                    DrawPlayerInfo(g);
                    break;

                case 2:
                    DrawSymbolInfo(g);
                    break;

                default:
                    Map.MiniMap.Draw(g, Map);
                    break;
            }

            DrawMatchInfo(g, Map, 434 * Ratio);
            DrawRemainingRounds(g);
            if (Map.ActiveWorldEnchant != null || Map.ActiveWeatherAbility != null)
            {
                DrawBoardAbilities(g);
            }

            MenuHelper.DrawFingerIcon(g, new Vector2(MenuX - 26 * Ratio, MenuY + (60 + 36 * CursorIndex) * Ratio), Ratio);
        }

        public static void DrawMatchInfo(CustomSpriteBatch g, SorcererStreetMap Map, float WindowX)
        {
            float Ratio = Constants.Height / 720f;
            float WindowY = 582 * Ratio;
            float TextY = WindowY + 24 * Ratio;
            MenuHelper.DrawNamedBox(g, "Game Information", new Vector2(WindowX, WindowY), Convert.ToInt32(740 * Ratio), Convert.ToInt32(77 * Ratio));

            g.DrawString(Map.fntMenuText, "Round: " + Map.GameTurn, new Vector2(WindowX + 40 * Ratio, TextY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "Objective", new Vector2(WindowX + 205 * Ratio, TextY), SorcererStreetMap.TextColor);
            MenuHelper.DrawIcon(g, Map.Symbols.sprMenuTG, new Vector2(WindowX + 340 * Ratio, TextY - Ratio));
            g.DrawStringRightAligned(Map.fntMenuText, Map.MagicGoal.ToString(), new Vector2(WindowX + 450 * Ratio, TextY), SorcererStreetMap.TextColor);
        }

        private void DrawRemainingRounds(CustomSpriteBatch g)
        {
            string RoundsLabel = "Unlimited Rounds";
            if (Map.RoundLimit > 0)
            {
                RoundsLabel = Math.Max(0, Map.RoundLimit - Map.GameTurn + 1) + " Rounds Remaining";
            }
            g.DrawString(Map.fntMenuText, RoundsLabel, new Vector2(904, 606) * Constants.Height / 720f, SorcererStreetMap.TextColor);
        }

        /// <summary>
        /// The weather comes first and leaves the rest of the box to the enchantment of the world.
        /// </summary>
        private void DrawBoardAbilities(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float TextX = 156 * Ratio;
            float TextY = 346 * Ratio;
            MenuHelper.DrawBox(g, new Vector2(126, 322) * Ratio, Convert.ToInt32(300 * Ratio), Convert.ToInt32(337 * Ratio));
            if (Map.ActiveWeatherAbility != null)
            {
                string WeatherText = Map.ActiveWeatherAbility.Name + ": " + Map.ActiveWeatherAbility.Description;
                foreach (string WeatherLine in WeatherWrap.WrapToWidth(Map.fntMenuText, WeatherText, Convert.ToInt32(240 * Ratio)))
                {
                    g.DrawString(Map.fntMenuText, WeatherLine, new Vector2(TextX, TextY), SorcererStreetMap.TextColor);
                    TextY += Map.fntMenuText.LineSpacing;
                }
                TextY += 6 * Ratio;
            }

            if (Map.ActiveWorldEnchant != null)
            {
                DrawWorldEnchant(g, Map.ActiveWorldEnchant, TextX, TextY);
            }
        }

        private void DrawWorldEnchant(CustomSpriteBatch g, WorldEnchant ShownWorldEnchant, float TextX, float TextY)
        {
            float Ratio = Constants.Height / 720f;
            if (WorldEnchantDescription == null)
            {
                WorldEnchantDescription = Card.CreateTextParser(Map.Content, Map.Symbols, Map.fntMenuText, SorcererStreetMap.TextColor, 240 * Ratio);
                WorldEnchantDescription.ParseText(ShownWorldEnchant.SourceDescription.Replace('\n', ' '));
            }

            g.DrawString(Map.fntMenuText, ShownWorldEnchant.SourceName, new Vector2(TextX, TextY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, ShownWorldEnchant.RemainingRounds + " R remaining", new Vector2(TextX, TextY + 30 * Ratio), SorcererStreetMap.TextColor);
            WorldEnchantDescription.Draw(g, new Vector2(TextX, TextY + 62 * Ratio));
        }

        private void DrawHandInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float X = 474 * Ratio;
            g.DrawString(Map.fntMenuText, "Hand " + ActivePlayer.ListCardInHand.Count + " Cards", new Vector2(X, 76 * Ratio), SorcererStreetMap.TextColor);
            MenuHelper.DrawSeparator(g, new Vector2(X, 112 * Ratio), Convert.ToInt32(630 * Ratio));

            float RowY = 121 * Ratio;
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                float NameX = X;
                foreach (Texture2D ActiveIcon in HandCard.GetIcons(Map.Symbols))
                {
                    MenuHelper.DrawIcon(g, ActiveIcon, new Vector2(NameX, RowY - Ratio));
                    NameX += 36 * Ratio;
                }

                g.DrawString(Map.fntMenuText, HandCard.Name, new Vector2(NameX, RowY), SorcererStreetMap.TextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(X + 360 * Ratio, RowY - Ratio));
                g.DrawStringRightAligned(Map.fntMenuText, ActivePlayer.GetFinalCardCost(HandCard, Map).ToString(), new Vector2(X + 440 * Ratio, RowY), SorcererStreetMap.TextColor);
                RowY += 36 * Ratio;
            }
        }

        private void DrawPlayerInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float X = 474 * Ratio;
            float Y = 76 * Ratio;
            bool IsAllianceMatch = Map.HasAlliedPlayers();

            foreach (Player SeatedPlayer in Map.ListPlayer)
            {
                if (SeatedPlayer.TeamIndex < 0)
                {
                    continue;
                }

                if (Y > 76 * Ratio)
                {
                    MenuHelper.DrawSeparator(g, new Vector2(X, Y - 9 * Ratio), Convert.ToInt32(630 * Ratio));
                }

                ActionPanelPlayerDefault.DrawPlayerRank(g, Map, SeatedPlayer, X, Y);
                g.DrawString(Map.fntMenuText, SeatedPlayer.Name, new Vector2(X + 38 * Ratio, Y), SorcererStreetMap.TextColor);

                float MagicY = Y + 36 * Ratio;
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(X, MagicY - Ratio));
                g.DrawString(Map.fntMenuText, SeatedPlayer.Gold.ToString(), new Vector2(X + 21 * Ratio, MagicY), SorcererStreetMap.TextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuTG, new Vector2(X + 140 * Ratio, MagicY - Ratio));
                g.DrawString(Map.fntMenuText, Map.DicTeam[SeatedPlayer.TeamIndex].TotalMagic.ToString(), new Vector2(X + 161 * Ratio, MagicY), SorcererStreetMap.TextColor);

                ActionPanelPlayerDefault.DrawPassedCheckpoints(g, Map, SeatedPlayer, X + 280 * Ratio, MagicY - Ratio);

                float StatusY = Y + 72 * Ratio;
                if (IsAllianceMatch)
                {
                    MenuHelper.DrawIcon(g, Map.ListTeamIcon[SeatedPlayer.TeamIndex], new Vector2(X, StatusY - Ratio));
                }

                if (SeatedPlayer.Enchant != null)
                {
                    DrawPlayerEnchant(g, SeatedPlayer.Enchant, X, StatusY);
                }

                Y += 123 * Ratio;
            }
        }

        private void DrawPlayerEnchant(CustomSpriteBatch g, Enchant ActiveEnchant, float X, float Y)
        {
            float Ratio = Constants.Height / 720f;
            if (ActiveEnchant.sprIcon != null)
            {
                MenuHelper.DrawIcon(g, ActiveEnchant.sprIcon, new Vector2(X + 59 * Ratio, Y));
            }

            g.DrawString(Map.fntMenuText, "Effect of " + ActiveEnchant.SourceName, new Vector2(X + 90 * Ratio, Y), SorcererStreetMap.TextColor);
        }

        private void DrawSymbolInfo(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float X = 474 * Ratio;
            g.DrawString(Map.fntMenuText, "Symbol Value", new Vector2(X, 76 * Ratio), SorcererStreetMap.TextColor);
            MenuHelper.DrawSeparator(g, new Vector2(X, 112 * Ratio), Convert.ToInt32(630 * Ratio));

            float RowY = 121 * Ratio;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                g.DrawString(Map.fntMenuText, MarketArea.Name, new Vector2(X, RowY), SorcererStreetMap.TextColor);

                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    float ColumnX = X + (240 + 90 * E) * Ratio;
                    MenuHelper.DrawIcon(g, CreatureCard.GetElementIcon(Map.Symbols, SymbolMarket.Elements[E]), new Vector2(ColumnX, RowY - Ratio));
                    g.DrawString(Map.fntMenuText, Market.GetPrice(SymbolMarket.Elements[E]).ToString(), new Vector2(ColumnX + 40 * Ratio, RowY), SorcererStreetMap.TextColor);
                }

                RowY += 36 * Ratio;
            }
        }

        public override string ToString()
        {
            return "Allows you to view a variety of data, such as your objective value, your current status, the areas, and the players.";
        }
    }
}
