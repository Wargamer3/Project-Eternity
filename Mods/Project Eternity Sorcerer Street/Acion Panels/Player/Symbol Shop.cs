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
        private enum ShopSteps { Trade, Area, Element, Quantity }

        private const int MaximumPurchase = 50;
        private const int AffordablePriceMultiplier = 10;
        private const int TeamLandCountSetting = 5;
        private const int DeficiencySaleReserveMultiplier = 2;

        private int PlayerIndex;
        private int MovementRemaining;
        private bool IsDeficiencySale;
        private Player Owner;
        private ShopSteps Step;
        private bool Selling;
        private int AreaIndex;
        private int ElementIndex;
        private int Quantity;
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

        public ActionPanelSymbolShop(SorcererStreetMap Map, int PlayerIndex, int MovementRemaining)
            : this(Map)
        {
            this.PlayerIndex = PlayerIndex;
            this.MovementRemaining = MovementRemaining;
            Owner = Map.ListPlayer[PlayerIndex];
            AreaIndex = Map.ListArea.IndexOf(Map.GetTerrainArea(Map.GetTerrain(Owner.GamePiece.Position)));
        }

        public ActionPanelSymbolShop(SorcererStreetMap Map, int ActivePlayerIndex)
            : this(Map, ActivePlayerIndex, 0)
        {
            OpenDeficiencySale();
        }

        public override void OnSelect()
        {
            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!Owner.IsPlayerControlled)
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
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice();
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                Back();
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                MoveSelection(-1, 1);
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                MoveSelection(1, -1);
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

        private void MoveSelection(int Direction, int QuantityChange)
        {
            switch (Step)
            {
                case ShopSteps.Trade:
                    ActionMenuCursor = (ActionMenuCursor + Direction + 3) % 3;
                    break;

                case ShopSteps.Area:
                    AreaIndex = (AreaIndex + Direction + Map.ListArea.Count) % Map.ListArea.Count;
                    break;

                case ShopSteps.Element:
                    ElementIndex = (ElementIndex + Direction + SymbolMarket.Elements.Count) % SymbolMarket.Elements.Count;
                    break;

                case ShopSteps.Quantity:
                    int Maximum = GetTradeLimit(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex], Selling);
                    Quantity = Convert.ToInt32(Math.Clamp(Convert.ToInt64(Quantity) + QuantityChange, Math.Min(1, Maximum), Maximum));
                    break;
            }
        }

        private void ConfirmChoice()
        {
            switch (Step)
            {
                case ShopSteps.Trade:
                    if (ActionMenuCursor == 2)
                    {
                        Leave();
                        return;
                    }
                    Selling = ActionMenuCursor == 1;
                    Step = ShopSteps.Area;
                    break;

                case ShopSteps.Area:
                    Step = ShopSteps.Element;
                    break;

                case ShopSteps.Element:
                    Quantity = Math.Min(1, GetTradeLimit(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex], Selling));
                    Step = ShopSteps.Quantity;
                    break;

                case ShopSteps.Quantity:
                    if (Trade(Map.ListArea[AreaIndex], SymbolMarket.Elements[ElementIndex], Quantity, Selling))
                    {
                        Leave();
                    }
                    break;
            }
        }

        private void Back()
        {
            switch (Step)
            {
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

        private int GetTradeLimit(Area Area, ElementalAffinity Element, bool Selling)
        {
            int Price = Map.SymbolEconomy.GetMarket(Area).GetPrice(Element);
            int Holding = Owner.GetOwnedSymbols(Area, Element);
            if (Selling)
            {
                long SellLimit = (int.MaxValue - Convert.ToInt64(Owner.Gold)) / Price;
                return Convert.ToInt32(Math.Min(Holding, SellLimit));
            }

            int Capacity = Math.Min(SymbolMarket.MaximumHolding - Holding, int.MaxValue - Owner.DicOwnedSymbols[Element]);
            return Math.Max(0, Math.Min(MaximumPurchase, Math.Min(Capacity, Owner.Gold / Price)));
        }

        private bool Trade(Area Area, ElementalAffinity Element, int Count, bool Selling)
        {
            Map.UpdateTotalMagic();
            if (Count <= 0 || Count > GetTradeLimit(Area, Element, Selling))
            {
                return false;
            }

            if (Selling)
            {
                return Map.SymbolEconomy.Sell(Owner, Area, Element, Count);
            }
            return Map.SymbolEconomy.Buy(Owner, Area, Element, Count);
        }

        private void PlanAITrade()
        {
            AILeave = true;
            PlayerCharacterAIParameters Preferences = Owner.Inventory.Character.Character.PlayerCharacterAIParameter;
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
                if (Preferences.IsWillingToBuySymbols(Owner.Gold))
                {
                    GetPurchaseForAI(Preferences, GoldReserve, out ChosenArea, out ChosenElement, out ChosenCount);
                }

                if (ChosenArea == null && Preferences.IsWillingToSellSymbols(Owner.Gold))
                {
                    AISelling = true;
                    GetHighestPricedHoldingForAI(out ChosenArea, out ChosenElement);
                    if (ChosenArea != null)
                    {
                        ChosenCount = Math.Min(Preferences.GetSymbolSaleCount(), Owner.GetOwnedSymbols(ChosenArea, ChosenElement));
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
                int TargetCursor = 2;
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
                    if (Price * AffordablePriceMultiplier > Owner.Gold || Owner.GetOwnedSymbols(MarketArea, Element) >= SymbolMarket.MaximumHolding)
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

            int Holding = Owner.GetOwnedSymbols(ChosenArea, ChosenElement);
            ChosenCount = Math.Min(Preferences.GetSymbolPurchaseCount(), (Owner.Gold - GoldReserve) / LowestPrice);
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
                    if (Price > HighestPrice && Owner.GetOwnedSymbols(MarketArea, Element) > 0)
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
            int Holding = Owner.GetOwnedSymbols(HoldingArea, HoldingElement);
            long NeededGold = Convert.ToInt64(GoldReserve) * DeficiencySaleReserveMultiplier - Owner.Gold;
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
            Selling = true;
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
                bool AllTerritory = Owner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AllowTerrainCommands;
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, PlayerIndex, AllTerritory));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int BoxWidth = Math.Min(580, Constants.Width - 32);
            int BoxX = (Constants.Width - BoxWidth) / 2;
            int BoxY = Constants.Height / 2 - 110;
            int LineHeight = Map.fntMenuText.LineSpacing + 8;
            MenuHelper.DrawBorderlessBox(g, new Vector2(BoxX, BoxY), BoxWidth, LineHeight * 8);
            int TextX = BoxX + 18;
            int TextY = BoxY + 8;
            string ShopTitle = "Temple";
            if (IsDeficiencySale)
            {
                ShopTitle = "Insufficient magic";
            }
            g.DrawString(Map.fntMenuText, ShopTitle + "   Gold " + Owner.Gold + "G", new Vector2(TextX, TextY), Color.White);
            TextY += LineHeight;

            if (Step == ShopSteps.Trade)
            {
                DrawOption(g, "Buy symbols", TextX, TextY, ActionMenuCursor == 0);
                DrawOption(g, "Sell symbols", TextX, TextY + LineHeight, ActionMenuCursor == 1);
                DrawOption(g, "Leave", TextX, TextY + 2 * LineHeight, ActionMenuCursor == 2);
                return;
            }

            if (Step == ShopSteps.Area)
            {
                int FirstArea = Math.Max(0, Math.Min(AreaIndex - 2, Map.ListArea.Count - 5));
                for (int A = FirstArea; A < Math.Min(Map.ListArea.Count, FirstArea + 5); A++)
                {
                    DrawOption(g, Map.ListArea[A].Name, TextX, TextY, A == AreaIndex);
                    TextY += LineHeight;
                }
                return;
            }

            Area Area = Map.ListArea[AreaIndex];
            SymbolMarket Market = Map.SymbolEconomy.GetMarket(Area);
            g.DrawString(Map.fntMenuText, Area.Name, new Vector2(TextX, TextY), Color.White);
            TextY += LineHeight;
            if (Step == ShopSteps.Element)
            {
                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    ElementalAffinity Element = SymbolMarket.Elements[E];
                    DrawOption(g, Element + "   " + Market.GetPrice(Element) + "G each   Owned " + Owner.GetOwnedSymbols(Area, Element), TextX, TextY, E == ElementIndex);
                    TextY += LineHeight;
                }
                return;
            }

            ElementalAffinity SelectedElement = SymbolMarket.Elements[ElementIndex];
            string TradeLabel = "Buy";
            if (Selling)
            {
                TradeLabel = "Sell";
            }
            int UnitPrice = Market.GetPrice(SelectedElement);
            DrawOption(g, TradeLabel + " " + Quantity + " " + SelectedElement + "   " + Convert.ToInt64(Quantity) * UnitPrice + "G", TextX, TextY, true);
            DrawOption(g, UnitPrice + "G each   Maximum " + GetTradeLimit(Area, SelectedElement, Selling), TextX, TextY + LineHeight, false);
            DrawOption(g, "Up/Down 1   Left/Right 10", TextX, TextY + 2 * LineHeight, false);
        }

        private void DrawOption(CustomSpriteBatch g, string Label, int X, int Y, bool Selected)
        {
            if (Selected)
            {
                Label = "> " + Label;
            }
            g.DrawString(Map.fntMenuText, Label, new Vector2(X, Y), Color.White);
        }

        public override void DoRead(ByteReader Reader)
        {
            PlayerIndex = Reader.ReadInt32();
            MovementRemaining = Reader.ReadInt32();
            AreaIndex = Reader.ReadInt32();
            Owner = Map.ListPlayer[PlayerIndex];
            if (Reader.ReadBoolean())
            {
                OpenDeficiencySale();
            }
        }

        public override void DoWrite(ByteWriter Writer)
        {
            Writer.AppendInt32(PlayerIndex);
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
