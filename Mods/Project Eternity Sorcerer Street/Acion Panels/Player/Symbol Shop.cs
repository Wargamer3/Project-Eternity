using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using System;
using System.Collections.Generic;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSymbolShop : ActionPanelSorcererStreet
    {
        private enum ShopSteps { Trade, Area, Element, Quantity, Confirmation }
        private enum Trades { Buy, Sell, Steal }

        private const int MaximumPurchase = 50;
        private const int AffordablePriceMultiplier = 10;
        private const int TeamLandCountSetting = 5;
        private const int DeficiencySaleReserveMultiplier = 2;

        private int ActivePlayerIndex;
        private int MovementRemaining;
        private bool IsDeficiencySale;
        private bool CanSteal;
        private Player ActivePlayer;
        private ShopSteps Step;
        private Trades ChosenTrade;
        private int VictimIndex;
        private int AreaIndex;
        private int ElementIndex;
        private int Quantity;
        private int ConfirmationCursor;
        private bool AIPlanReady;
        private bool AILeave;
        private bool AISelling;
        private int AIAreaIndex;
        private int AIElementIndex;
        private int AIQuantity;
        private double AITimer;

        public ActionPanelSymbolShop(SorcererStreetMap Map)
            : base("Symbol Shop", Map, false)
        {
        }

        public ActionPanelSymbolShop(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining, bool AllowsTheft)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.MovementRemaining = MovementRemaining;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            AreaIndex = Map.ListArea.IndexOf(Map.GetTerrainArea(Map.GetTerrain(ActivePlayer.GamePiece.Position)));
            VictimIndex = ActivePlayerIndex;
            MoveVictim(1);
            CanSteal = AllowsTheft && VictimIndex != ActivePlayerIndex;
        }

        public ActionPanelSymbolShop(SorcererStreetMap Map, int ActivePlayerIndex)
            : this(Map, ActivePlayerIndex, 0, false)
        {
            OpenDeficiencySale();
        }

        public override void OnSelect()
        {
            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActivePlayer.IsAIControlled())
            {
                if (!AIPlanReady)
                {
                    PlanAITrade();
                    AIPlanReady = true;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer < 0.6)
                {
                    return;
                }

                AITimer = 0;
                AdvanceAIShop();
                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (CanConfirmChoice())
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmChoice();
                }
                else
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                }
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                Back();
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                if (IsChoosingVictim())
                {
                    MoveVictim(-1);
                }
                else
                {
                    MoveSelection(-1, 1);
                }
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                if (IsChoosingVictim())
                {
                    MoveVictim(1);
                }
                else
                {
                    MoveSelection(1, -1);
                }
            }
            else if (ActiveInputManager.InputLeftPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                MoveSelection(-1, -10);
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                MoveSelection(1, 10);
            }
        }

        private bool IsChoosingVictim()
        {
            return Step == ShopSteps.Element && ChosenTrade == Trades.Steal;
        }

        private void MoveVictim(int Direction)
        {
            for (int P = 1; P <= Map.ListPlayer.Count; P++)
            {
                int NextVictimIndex = (VictimIndex + (Direction + Map.ListPlayer.Count) * P) % Map.ListPlayer.Count;
                Player NextVictim = Map.ListPlayer[NextVictimIndex];
                if (NextVictim.TeamIndex >= 0 && NextVictim.TeamIndex != ActivePlayer.TeamIndex)
                {
                    VictimIndex = NextVictimIndex;
                    return;
                }
            }
        }

        private int GetTradeChoiceCount()
        {
            if (CanSteal)
            {
                return 4;
            }

            return 3;
        }

        private void MoveSelection(int Direction, int QuantityChange)
        {
            switch (Step)
            {
                case ShopSteps.Trade:
                    ActionMenuCursor = (ActionMenuCursor + Direction + GetTradeChoiceCount()) % GetTradeChoiceCount();
                    break;

                case ShopSteps.Area:
                    AreaIndex = (AreaIndex + Direction + Map.ListArea.Count) % Map.ListArea.Count;
                    break;

                case ShopSteps.Element:
                    ElementIndex = (ElementIndex + Direction + SymbolMarket.Elements.Count) % SymbolMarket.Elements.Count;
                    break;

                case ShopSteps.Quantity:
                    int Maximum = GetTradeLimit(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex]);
                    Quantity = Convert.ToInt32(Math.Clamp(Convert.ToInt64(Quantity) + QuantityChange, Math.Min(1, Maximum), Maximum));
                    break;

                case ShopSteps.Confirmation:
                    ConfirmationCursor = (ConfirmationCursor + 1) % 2;
                    break;
            }
        }

        private bool CanConfirmChoice()
        {
            return Step != ShopSteps.Element || GetTradeLimit(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex]) > 0;
        }

        private void ConfirmChoice()
        {
            switch (Step)
            {
                case ShopSteps.Trade:
                    if (ActionMenuCursor == GetTradeChoiceCount() - 1)
                    {
                        Leave();
                        return;
                    }

                    ChosenTrade = Trades.Buy;
                    if (ActionMenuCursor == 1)
                    {
                        ChosenTrade = Trades.Sell;
                    }
                    else if (ActionMenuCursor == 2)
                    {
                        ChosenTrade = Trades.Steal;
                    }

                    Step = ShopSteps.Area;
                    break;

                case ShopSteps.Area:
                    Step = ShopSteps.Element;
                    break;

                case ShopSteps.Element:
                    Quantity = Math.Min(1, GetTradeLimit(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex]));
                    Step = ShopSteps.Quantity;
                    break;

                case ShopSteps.Quantity:
                    ConfirmationCursor = 0;
                    Step = ShopSteps.Confirmation;
                    break;

                case ShopSteps.Confirmation:
                    if (ConfirmationCursor == 0 && Trade(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex], Quantity))
                    {
                        Leave();
                    }
                    else
                    {
                        Step = ShopSteps.Quantity;
                    }
                    break;
            }
        }

        private void Back()
        {
            switch (Step)
            {
                case ShopSteps.Confirmation:
                    Step = ShopSteps.Quantity;
                    break;

                case ShopSteps.Quantity:
                    Step = ShopSteps.Element;
                    break;

                case ShopSteps.Element:
                    Step = ShopSteps.Area;
                    break;

                case ShopSteps.Area:
                    if (IsDeficiencySale)
                    {
                        Leave();
                    }
                    else
                    {
                        Step = ShopSteps.Trade;
                    }
                    break;

                default:
                    Leave();
                    break;
            }
        }

        private int GetPrice(Area Area, ElementalAffinity Element)
        {
            if (ChosenTrade == Trades.Steal)
            {
                return Map.SymbolEconomy.GetTheftPrice(Area, Element);
            }

            return Map.SymbolEconomy.GetMarket(Area).GetPrice(Element);
        }

        private int GetTradeLimit(Area Area, ElementalAffinity Element)
        {
            int Price = GetPrice(Area, Element);
            int Holding = ActivePlayer.GetOwnedSymbols(Area, Element);
            if (ChosenTrade == Trades.Sell)
            {
                long SellLimit = (int.MaxValue - Convert.ToInt64(ActivePlayer.Gold)) / Price;
                return Convert.ToInt32(Math.Min(Holding, SellLimit));
            }

            int Capacity = Math.Min(SymbolMarket.MaximumHolding - Holding, int.MaxValue - ActivePlayer.DicOwnedSymbols[Element]);
            if (ChosenTrade == Trades.Steal)
            {
                Capacity = Math.Min(Capacity, Map.ListPlayer[VictimIndex].GetOwnedSymbols(Area, Element));
            }

            return Math.Max(0, Math.Min(MaximumPurchase, Math.Min(Capacity, ActivePlayer.Gold / Price)));
        }

        private bool Trade(Area Area, ElementalAffinity Element, int Count)
        {
            Map.UpdateTotalMagic();
            if (Count <= 0 || Count > GetTradeLimit(Area, Element))
            {
                return false;
            }

            switch (ChosenTrade)
            {
                case Trades.Sell:
                    return Map.SymbolEconomy.Sell(ActivePlayer, Area, Element, Count);

                case Trades.Steal:
                    return Map.SymbolEconomy.Steal(ActivePlayer, Map.ListPlayer[VictimIndex], Area, Element, Count);

                default:
                    return Map.SymbolEconomy.Buy(ActivePlayer, Area, Element, Count);
            }
        }

        private void PlanAITrade()
        {
            AILeave = true;
            PlayerCharacterAIParameters Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            int GoldReserve = Preferences.GetGoldReserve();
            Area ChosenArea = null;
            ElementalAffinity ChosenElement = ElementalAffinity.Neutral;
            int ChosenCount = 0;
            AISelling = false;
            if (IsDeficiencySale)
            {
                AISelling = true;
                GetHighestPricedHoldingForAI(out ChosenArea, out ChosenElement);
                if (ChosenArea != null)
                {
                    ChosenCount = GetDeficiencySaleCountForAI(ChosenArea, ChosenElement, GoldReserve);
                }
            }
            else
            {
                if (Preferences.IsWillingToBuySymbols(ActivePlayer.Gold))
                {
                    GetPurchaseForAI(Preferences, GoldReserve, out ChosenArea, out ChosenElement, out ChosenCount);
                }

                if (ChosenArea == null && Preferences.IsWillingToSellSymbols(ActivePlayer.Gold))
                {
                    AISelling = true;
                    GetHighestPricedHoldingForAI(out ChosenArea, out ChosenElement);
                    if (ChosenArea != null)
                    {
                        ChosenCount = Math.Min(Preferences.GetSymbolSaleCount(), ActivePlayer.GetOwnedSymbols(ChosenArea, ChosenElement));
                    }
                }
            }

            if (ChosenArea == null || ChosenCount <= 0)
            {
                return;
            }

            AILeave = false;
            AIAreaIndex = Map.ListArea.IndexOf(ChosenArea);
            AIElementIndex = 0;
            for (int E = 0; E < SymbolMarket.Elements.Count; E++)
            {
                if (SymbolMarket.Elements[E] == ChosenElement)
                {
                    AIElementIndex = E;
                    break;
                }
            }
            AIQuantity = ChosenCount;
        }

        private void AdvanceAIShop()
        {
            if (Step == ShopSteps.Trade)
            {
                int TargetCursor = GetTradeChoiceCount() - 1;
                if (!AILeave)
                {
                    TargetCursor = 0;
                    if (AISelling)
                    {
                        TargetCursor = 1;
                    }
                }
                if (ActionMenuCursor < TargetCursor)
                {
                    ++ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }
                if (ActionMenuCursor > TargetCursor)
                {
                    --ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }

                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice();
                return;
            }

            if (Step == ShopSteps.Area)
            {
                if (AreaIndex != AIAreaIndex)
                {
                    int Direction = 1;
                    if (AIAreaIndex < AreaIndex)
                    {
                        Direction = -1;
                    }
                    MoveSelection(Direction, 1);
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }

                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice();
                return;
            }

            if (Step == ShopSteps.Element)
            {
                if (ElementIndex != AIElementIndex)
                {
                    int Direction = 1;
                    if (AIElementIndex < ElementIndex)
                    {
                        Direction = -1;
                    }
                    MoveSelection(Direction, 1);
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }

                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice();
                return;
            }

            if (Step == ShopSteps.Confirmation)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice();
                return;
            }

            if (Quantity < AIQuantity)
            {
                int Change = 1;
                if (AIQuantity - Quantity >= 10)
                {
                    Change = 10;
                }
                MoveSelection(1, Change);
                SorcererStreetAudio.PlayMenuCursor(Map);
                return;
            }
            if (Quantity > AIQuantity)
            {
                int Change = 1;
                if (Quantity - AIQuantity >= 10)
                {
                    Change = 10;
                }
                MoveSelection(-1, -Change);
                SorcererStreetAudio.PlayMenuCursor(Map);
                return;
            }

            SorcererStreetAudio.PlayMenuConfirm(Map);
            ConfirmChoice();
        }

        private void GetPurchaseForAI(PlayerCharacterAIParameters Preferences, int GoldReserve, out Area ChosenArea, out ElementalAffinity ChosenElement, out int ChosenCount)
        {
            ChosenArea = null;
            ChosenElement = ElementalAffinity.Neutral;
            ChosenCount = 0;
            int MinimumLandCount = Preferences.SymbolChainBuy - 1;
            bool CountsLandsByTeam = Preferences.SymbolChainBuy >= TeamLandCountSetting;
            if (CountsLandsByTeam)
            {
                MinimumLandCount = Preferences.SymbolChainBuy - 3;
            }

            int LowestPrice = int.MaxValue;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Price = Market.GetPrice(Element);
                    if (Price * AffordablePriceMultiplier > ActivePlayer.Gold || ActivePlayer.GetOwnedSymbols(MarketArea, Element) >= SymbolMarket.MaximumHolding)
                    {
                        continue;
                    }

                    if (GetOccupiedLandCountForAI(MarketArea, Element, CountsLandsByTeam) < MinimumLandCount || Price > LowestPrice || (Price == LowestPrice && RandomHelper.Next(100) < 50))
                    {
                        continue;
                    }

                    ChosenArea = MarketArea;
                    ChosenElement = Element;
                    LowestPrice = Price;
                }
            }

            if (ChosenArea == null)
            {
                return;
            }

            int Holding = ActivePlayer.GetOwnedSymbols(ChosenArea, ChosenElement);
            ChosenCount = Math.Min(Preferences.GetSymbolPurchaseCount(), (ActivePlayer.Gold - GoldReserve) / LowestPrice);
            ChosenCount = Math.Min(ChosenCount, SymbolMarket.MaximumHolding - Holding);
        }

        private int GetOccupiedLandCountForAI(Area MarketArea, ElementalAffinity Element, bool CountsLandsByTeam)
        {
            string ElementName = Element.ToString();
            Dictionary<int, int> DicLandCountByTeam = new Dictionary<int, int>();
            int OccupiedLandCount = 0;
            int LargestTeamLandCount = 0;
            foreach (TerrainSorcererStreet Territory in MarketArea.ListTerrainInArea)
            {
                if (Territory.PlayerOwner == null || Territory.DefendingCreature == null || Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex] != ElementName)
                {
                    continue;
                }

                ++OccupiedLandCount;
                int TeamIndex = Territory.PlayerOwner.TeamIndex;
                int TeamLandCount;
                DicLandCountByTeam.TryGetValue(TeamIndex, out TeamLandCount);
                DicLandCountByTeam[TeamIndex] = TeamLandCount + 1;
                LargestTeamLandCount = Math.Max(LargestTeamLandCount, TeamLandCount + 1);
            }

            if (CountsLandsByTeam)
            {
                return LargestTeamLandCount;
            }

            return OccupiedLandCount;
        }

        private void GetHighestPricedHoldingForAI(out Area HoldingArea, out ElementalAffinity HoldingElement)
        {
            HoldingArea = null;
            HoldingElement = ElementalAffinity.Neutral;
            int HighestPrice = 0;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Price = Market.GetPrice(Element);
                    if (Price > HighestPrice && ActivePlayer.GetOwnedSymbols(MarketArea, Element) > 0)
                    {
                        HoldingArea = MarketArea;
                        HoldingElement = Element;
                        HighestPrice = Price;
                    }
                }
            }
        }

        private int GetDeficiencySaleCountForAI(Area HoldingArea, ElementalAffinity HoldingElement, int GoldReserve)
        {
            int Price = Map.SymbolEconomy.GetMarket(HoldingArea).GetPrice(HoldingElement);
            int Holding = ActivePlayer.GetOwnedSymbols(HoldingArea, HoldingElement);
            long NeededGold = Convert.ToInt64(GoldReserve) * DeficiencySaleReserveMultiplier - ActivePlayer.Gold;
            if (NeededGold > Convert.ToInt64(Holding) * Price)
            {
                return Holding;
            }

            int SaleCount = Convert.ToInt32(NeededGold / Price);
            if (SaleCount < Holding)
            {
                ++SaleCount;
            }

            return SaleCount;
        }

        private void OpenDeficiencySale()
        {
            IsDeficiencySale = true;
            ChosenTrade = Trades.Sell;
            Step = ShopSteps.Area;
        }

        private void Leave()
        {
            RemoveFromPanelList(this);
            if (IsDeficiencySale)
            {
                return;
            }

            if (MovementRemaining <= 0)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            if (Step == ShopSteps.Trade)
            {
                DrawTradeMenu(g, Ratio);
                return;
            }

            DrawAreaWindow(g, Ratio);
            DrawMarketWindow(g, Ratio);
            if (Step == ShopSteps.Quantity || Step == ShopSteps.Confirmation)
            {
                DrawQuantityWindow(g, Ratio);
            }

            if (Step == ShopSteps.Confirmation)
            {
                DrawTradeConfirmation(g, Ratio);
            }
        }

        private void DrawTradeMenu(CustomSpriteBatch g, float Ratio)
        {
            float WindowX = 465 * Ratio;
            float WindowY = 305 * Ratio;
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            string Title = "Stopped at a temple";
            float LastChoiceY = WindowY + 132 * Ratio;
            if (CanSteal)
            {
                Title = "Stopped at a gem store";
                LastChoiceY += 36 * Ratio;
            }

            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(350 * Ratio), (int)(LastChoiceY - WindowY + 53 * Ratio));

            g.DrawString(Map.fntMenuText, Title, new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "Buy symbols", new Vector2(WindowX + 70 * Ratio, WindowY + 60 * Ratio), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "Sell symbols", new Vector2(WindowX + 70 * Ratio, WindowY + 96 * Ratio), SorcererStreetMap.TextColor);
            if (CanSteal)
            {
                g.DrawString(Map.fntMenuText, "Steal symbols", new Vector2(WindowX + 70 * Ratio, WindowY + 132 * Ratio), SorcererStreetMap.TextColor);
            }

            g.DrawString(Map.fntMenuText, "Do nothing", new Vector2(WindowX + 70 * Ratio, LastChoiceY), SorcererStreetMap.TextColor);
            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + (60 + 36 * ActionMenuCursor) * Ratio), Ratio);
        }

        private void DrawAreaWindow(CustomSpriteBatch g, float Ratio)
        {
            float WindowX = 425 * Ratio;
            float WindowY = 33 * Ratio;
            float TextY = WindowY + 15 * Ratio;
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(430 * Ratio), (int)(60 * Ratio));

            g.DrawString(Map.fntMenuText, "Area " + (AreaIndex + 1) + "/" + Map.ListArea.Count, new Vector2(WindowX + 50 * Ratio, TextY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, Map.ListArea[AreaIndex].Name, new Vector2(WindowX + 230 * Ratio, TextY), SorcererStreetMap.TextColor);
            if (Step == ShopSteps.Area)
            {
                MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 46 * Ratio, TextY), Ratio);
            }
        }

        private void DrawMarketWindow(CustomSpriteBatch g, float Ratio)
        {
            Area SelectedArea = Map.ListArea[AreaIndex];
            SymbolMarket Market = Map.SymbolEconomy.GetMarket(SelectedArea);
            float WindowX = 185 * Ratio;
            float WindowY = 123 * Ratio;
            float HeaderY = WindowY + 15 * Ratio;
            int IconWidth = (int)(17 * Ratio);
            int IconHeight = (int)(32 * Ratio);
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(910 * Ratio), (int)(384 * Ratio));

            g.DrawString(Map.fntMenuText, SelectedArea.Name, new Vector2(WindowX + 50 * Ratio, HeaderY), SorcererStreetMap.TextColor);
            for (int E = 0; E < SymbolMarket.Elements.Count; E++)
            {
                float ColumnX = WindowX + (350 + 135 * E) * Ratio;
                g.Draw(GetElementIcon(Map.Symbols, SymbolMarket.Elements[E]), new Rectangle((int)ColumnX, (int)HeaderY, IconHeight, IconHeight), Color.White);
                g.DrawString(Map.fntMenuText, Market.GetPrice(SymbolMarket.Elements[E]).ToString(), new Vector2(ColumnX + 45 * Ratio, HeaderY), SorcererStreetMap.TextColor);
            }

            int PointedPlayerIndex = ActivePlayerIndex;
            if (ChosenTrade == Trades.Steal)
            {
                PointedPlayerIndex = VictimIndex;
            }

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player SymbolOwner = Map.ListPlayer[P];
                float NameY = WindowY + (60 + 81 * P) * Ratio;
                float MagicY = NameY + 36 * Ratio;
                g.Draw(GameScreen.sprPixel, new Rectangle((int)(235 * Ratio), (int)(NameY - 9 * Ratio), (int)(810 * Ratio), (int)(3 * Ratio)), new Color(170, 170, 170));
                g.DrawString(Map.fntMenuText, SymbolOwner.Name, new Vector2(WindowX + 50 * Ratio, NameY), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuG, new Rectangle((int)(WindowX + 104 * Ratio), (int)MagicY, IconWidth, IconHeight), Color.White);
                g.DrawString(Map.fntMenuText, SymbolOwner.Gold.ToString(), new Vector2(WindowX + 125 * Ratio, MagicY), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuTG, new Rectangle((int)(WindowX + 224 * Ratio), (int)MagicY, IconWidth, IconHeight), Color.White);
                g.DrawString(Map.fntMenuText, Map.DicTeam[SymbolOwner.TeamIndex].TotalMagic.ToString(), new Vector2(WindowX + 245 * Ratio, MagicY), SorcererStreetMap.TextColor);

                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    int Holding = SymbolOwner.GetOwnedSymbols(SelectedArea, SymbolMarket.Elements[E]);
                    g.DrawString(Map.fntMenuText, Holding.ToString(), new Vector2(WindowX + (395 + 135 * E) * Ratio, NameY), SorcererStreetMap.TextColor);
                }

                if (P == PointedPlayerIndex && Step != ShopSteps.Area)
                {
                    MenuHelper.DrawFingerIcon(g, new Vector2(WindowX + (299 + 135 * ElementIndex) * Ratio, NameY), Ratio);
                }
            }
        }

        private void DrawQuantityWindow(CustomSpriteBatch g, float Ratio)
        {
            Area SelectedArea = Map.ListArea[AreaIndex];
            ElementalAffinity SelectedElement = SymbolMarket.Elements[ElementIndex];
            long TotalPrice = Convert.ToInt64(Quantity) * GetPrice(SelectedArea, SelectedElement);
            float WindowX = 425 * Ratio;
            float WindowY = 537 * Ratio;
            float QuantityY = WindowY + 51 * Ratio;
            float TotalY = WindowY + 87 * Ratio;
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(430 * Ratio), (int)(132 * Ratio));

            string Prompt = "How many will you buy?";
            if (ChosenTrade == Trades.Sell)
            {
                Prompt = "How many will you sell?";
            }
            else if (ChosenTrade == Trades.Steal)
            {
                Prompt = "How many will you steal?";
            }

            g.DrawString(Map.fntMenuText, Prompt, new Vector2(WindowX + 50 * Ratio, WindowY + 15 * Ratio), SorcererStreetMap.TextColor);
            g.DrawStringRightAligned(Map.fntMenuText, "1", new Vector2(WindowX + 182 * Ratio, QuantityY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "~", new Vector2(WindowX + 192 * Ratio, QuantityY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, GetTradeLimit(SelectedArea, SelectedElement).ToString(), new Vector2(WindowX + 215 * Ratio, QuantityY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, Quantity.ToString(), new Vector2(WindowX + 330 * Ratio, QuantityY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, "Total", new Vector2(WindowX + 88 * Ratio, TotalY), SorcererStreetMap.TextColor);
            g.Draw(Map.Symbols.sprMenuG, new Rectangle((int)(WindowX + 165 * Ratio), (int)TotalY, (int)(17 * Ratio), (int)(32 * Ratio)), Color.White);
            g.DrawString(Map.fntMenuText, TotalPrice.ToString(), new Vector2(WindowX + 186 * Ratio, TotalY), SorcererStreetMap.TextColor);
            if (Step == ShopSteps.Quantity)
            {
                MenuHelper.DrawFingerIcon(g, new Vector2(WindowX + 260 * Ratio, QuantityY), Ratio);
            }
        }

        private void DrawTradeConfirmation(CustomSpriteBatch g, float Ratio)
        {
            ElementalAffinity SelectedElement = SymbolMarket.Elements[ElementIndex];
            int Price = GetPrice(Map.ListArea[AreaIndex], SelectedElement);
            int WindowWidth = (int)(400 * Ratio);
            int WindowHeight = (int)(204 * Ratio);
            int WindowX = (Constants.Width - WindowWidth) / 2;
            int WindowY = (Constants.Height - WindowHeight) / 2;
            float CenterX = Constants.Width / 2;
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), WindowWidth, WindowHeight);

            string TradeLabel = "Purchase ";
            if (ChosenTrade == Trades.Sell)
            {
                TradeLabel = "Sell ";
            }
            else if (ChosenTrade == Trades.Steal)
            {
                TradeLabel = "Steal ";
            }

            string SymbolLabel = " symbols";
            if (Quantity == 1)
            {
                SymbolLabel = " symbol";
            }

            g.DrawStringMiddleAligned(Map.fntMenuText, TradeLabel + Quantity + " " + SelectedElement + SymbolLabel, new Vector2(CenterX, WindowY + 12 * Ratio), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, "for " + Price + "G each,", new Vector2(CenterX, WindowY + 48 * Ratio), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, "for a total of " + Convert.ToInt64(Quantity) * Price + "G?", new Vector2(CenterX, WindowY + 84 * Ratio), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, "Yes", new Vector2(CenterX, WindowY + 120 * Ratio), SorcererStreetMap.TextColor);
            g.DrawStringMiddleAligned(Map.fntMenuText, "No", new Vector2(CenterX, WindowY + 156 * Ratio), SorcererStreetMap.TextColor);
            MenuHelper.DrawFingerIcon(g, new Vector2(CenterX - 150 * Ratio, WindowY + (120 + 36 * ConfirmationCursor) * Ratio), Ratio);
        }

        public override void DoRead(ByteReader Reader)
        {
            ActivePlayerIndex = Reader.ReadInt32();
            MovementRemaining = Reader.ReadInt32();
            AreaIndex = Reader.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            if (Reader.ReadBoolean())
            {
                OpenDeficiencySale();
            }
        }

        public override void DoWrite(ByteWriter Writer)
        {
            Writer.AppendInt32(ActivePlayerIndex);
            Writer.AppendInt32(MovementRemaining);
            Writer.AppendInt32(AreaIndex);
            Writer.AppendBoolean(IsDeficiencySale);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSymbolShop(Map);
        }
    }
}
