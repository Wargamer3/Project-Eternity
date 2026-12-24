using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelPlayerSheet : ActionPanelSorcererStreet
    {
        private readonly List<Player> ListSeatedPlayer;
        private int SeatedPlayerIndex;//The player shown on the page
        private DynamicText EnchantDescription;

        public ActionPanelPlayerSheet(SorcererStreetMap Map)
            : base("Player Sheet", Map, true)
        {
            ListSeatedPlayer = new List<Player>();
            foreach (Player MatchPlayer in Map.ListPlayer)
            {
                if (MatchPlayer.TeamIndex >= 0)
                {
                    ListSeatedPlayer.Add(MatchPlayer);
                }
            }
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputUpPressed())
            {
                ShowPlayer(SeatedPlayerIndex - 1);
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ShowPlayer(SeatedPlayerIndex + 1);
            }
        }

        private void ShowPlayer(int NewSeatedPlayerIndex)
        {
            SorcererStreetAudio.PlayMenuCursor(Map);
            SeatedPlayerIndex = (NewSeatedPlayerIndex + ListSeatedPlayer.Count) % ListSeatedPlayer.Count;
            EnchantDescription = null;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPlayerSheet(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            for (int P = 0; P < ListSeatedPlayer.Count; P++)
            {
                ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ListSeatedPlayer[P], 96 * Ratio, (52 + 148 * P) * Ratio);
            }

            Player ShownPlayer = ListSeatedPlayer[SeatedPlayerIndex];
            MenuHelper.DrawNamedBox(g, "Player Information", new Vector2(449, 52) * Ratio, Convert.ToInt32(740 * Ratio), Convert.ToInt32(517 * Ratio));
            DrawProgress(g, ShownPlayer);
            MenuHelper.DrawSeparator(g, new Vector2(489, 150) * Ratio, Convert.ToInt32(660 * Ratio));
            DrawHoldings(g, ShownPlayer);
            MenuHelper.DrawSeparator(g, new Vector2(489, 339) * Ratio, Convert.ToInt32(660 * Ratio));
            if (ShownPlayer.Enchant != null)
            {
                DrawEnchant(g, ShownPlayer.Enchant);
            }

            ActionPanelInfo.DrawMatchInfo(g, Map, 449 * Ratio);
            DrawLastRound(g);
            MenuHelper.DrawFingerIcon(g, new Vector2(63, 89 + 148 * SeatedPlayerIndex) * Ratio, Ratio);
        }

        private void DrawProgress(CustomSpriteBatch g, Player ShownPlayer)
        {
            float Ratio = Constants.Height / 720f;
            ActionPanelPlayerDefault.DrawPlayerRank(g, Map, ShownPlayer, 489 * Ratio, 75 * Ratio);
            DrawText(g, ShownPlayer.Name, 519, 76);
            DrawTextRightAligned(g, "Lap #" + (ShownPlayer.CompletedLaps + 1), 1149, 76);

            DrawText(g, "Remaining Cards", 489, 112);
            DrawTextRightAligned(g, ShownPlayer.ListRemainingCardInDeck.Count.ToString(), 754, 112);
            DrawText(g, "/", 754, 112);
            DrawTextRightAligned(g, ShownPlayer.ListCardInDeck.Count.ToString(), 793, 112);
            DrawTextRightAligned(g, "Completion Ratio " + GetCompletionRatio(ShownPlayer) + "%", 1149, 112);
        }

        private int GetCompletionRatio(Player ShownPlayer)
        {
            if (Map.MagicGoal <= 0)
            {
                return 0;
            }

            int CompletionRatio = Map.DicTeam[ShownPlayer.TeamIndex].TotalMagic * 100 / Map.MagicGoal;
            return Math.Max(0, Math.Min(100, CompletionRatio));
        }

        private void DrawHoldings(CustomSpriteBatch g, Player ShownPlayer)
        {
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawIcon(g, Map.Symbols.sprElementNeutral, new Vector2(623, 156) * Ratio);
            DrawText(g, "+", 658, 157);
            MenuHelper.DrawIcon(g, Map.Symbols.sprElementMulti, new Vector2(679, 156) * Ratio);

            DrawHoldingRow(g, "Magic", ShownPlayer.Gold, 193);
            DrawHoldingRow(g, "Symbols", Map.SymbolEconomy.GetHoldingValue(ShownPlayer), 229);
            DrawHoldingRow(g, "Territory", GetLandValue(ShownPlayer), 265);
            DrawHoldingRow(g, "Total Magic", Map.DicTeam[ShownPlayer.TeamIndex].TotalMagic, 301);

            DrawTextRightAligned(g, GetLandCount(ShownPlayer, CreatureCard.ElementalAffinity.Neutral).ToString(), 665, 265);
            for (int E = 0; E < SymbolMarket.Elements.Count; E++)
            {
                CreatureCard.ElementalAffinity Element = SymbolMarket.Elements[E];
                MenuHelper.DrawIcon(g, CreatureCard.GetElementIcon(Map.Symbols, Element), new Vector2(723 + 84 * E, 156) * Ratio);
                DrawTextRightAligned(g, ShownPlayer.DicOwnedSymbols[Element].ToString(), 749 + 84 * E, 229);
                DrawTextRightAligned(g, GetLandCount(ShownPlayer, Element).ToString(), 749 + 84 * E, 265);
            }
        }

        private void DrawHoldingRow(CustomSpriteBatch g, string Label, int Value, float Y)
        {
            float Ratio = Constants.Height / 720f;
            DrawText(g, Label, 489, Y);
            MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(1029, Y - 1) * Ratio);
            DrawTextRightAligned(g, Value.ToString(), 1149, Y);
        }

        //Neutral lands and lands of every element are counted together.
        private int GetLandCount(Player LandOwner, CreatureCard.ElementalAffinity Element)
        {
            int LandCount = 0;
            foreach (TerrainSorcererStreet OwnedLand in LandOwner.ListSummonedCreature)
            {
                if (Map.SymbolEconomy.GetSymbolElement(OwnedLand) == Element)
                {
                    ++LandCount;
                }
            }

            return LandCount;
        }

        private int GetLandValue(Player LandOwner)
        {
            int LandValue = 0;
            foreach (TerrainSorcererStreet OwnedLand in LandOwner.ListSummonedCreature)
            {
                LandValue += OwnedLand.CurrentValue;
            }

            return LandValue;
        }

        private void DrawEnchant(CustomSpriteBatch g, Enchant ShownEnchant)
        {
            float Ratio = Constants.Height / 720f;
            if (EnchantDescription == null)
            {
                EnchantDescription = Card.CreateTextParser(Map.Content, Map.Symbols, Map.fntMenuText, SorcererStreetMap.TextColor, 630 * Ratio);
                EnchantDescription.ParseText(ShownEnchant.SourceDescription.Replace('\n', ' '));
            }

            if (ShownEnchant.sprIcon != null)
            {
                MenuHelper.DrawIcon(g, ShownEnchant.sprIcon, new Vector2(489, 346) * Ratio);
            }

            DrawText(g, "Effect of " + ShownEnchant.SourceName, 519, 346);
            if (ShownEnchant.HasTurnLimit())
            {
                DrawText(g, ShownEnchant.GetRemainingTurns() + " R remaining", 519, 382);
            }

            EnchantDescription.Draw(g, new Vector2(519, 412) * Ratio);
        }

        private void DrawLastRound(CustomSpriteBatch g)
        {
            if (Map.RoundLimit > 0)
            {
                DrawText(g, "Last Round:", 919, 606);
                DrawTextRightAligned(g, Map.RoundLimit.ToString(), 1114, 606);
            }
            else
            {
                DrawText(g, "Unlimited Rounds", 919, 606);
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, float X, float Y)
        {
            g.DrawString(Map.fntMenuText, Text, new Vector2(X, Y) * Constants.Height / 720f, SorcererStreetMap.TextColor);
        }

        private void DrawTextRightAligned(CustomSpriteBatch g, string Text, float RightX, float Y)
        {
            g.DrawStringRightAligned(Map.fntMenuText, Text, new Vector2(RightX, Y) * Constants.Height / 720f, SorcererStreetMap.TextColor);
        }

        public override string ToString()
        {
            return "View the magic, symbols, lands and enchantment of each player.";
        }
    }
}
