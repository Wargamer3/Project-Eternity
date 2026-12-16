using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using System;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSymbolShop : ActionPanelSorcererStreet
    {
        private enum ShopSteps { Trade, Area, Element, Quantity }

        private const int MaximumPurchase = 50;

        private int PlayerIndex;
        private int MovementRemaining;
        private bool IsDeficiencySale;//Sells symbols to raise magic during a magic deficiency, then goes back to the deficiency menu.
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
            AreaIndex = Math.Max(0, Map.ListArea.IndexOf(Map.GetTerrainArea(Map.GetTerrain(Owner.GamePiece.Position))));
        }

        /// <summary>The magic deficiency menu sells through the shop's sale, at the market price.</summary>
        public ActionPanelSymbolShop(SorcererStreetMap Map, int ActivePlayerIndex)
            : this(Map, ActivePlayerIndex, 0)
        {
            OpenDeficiencySale();
        }

        public override void OnSelect()
        {
            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime GameTime)
        {
            if (!Owner.IsPlayerControlled)
            {
                if (!AIPlanReady)
                {
                    PlanAITrade();
                    AIPlanReady = true;
                }

                AITimer += GameTime.ElapsedGameTime.TotalSeconds;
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
            if (Owner.Gold < GoldReserve)
            {
                AISelling = true;
                SellForAI(GoldReserve, out ChosenArea, out ChosenElement, out ChosenCount);
            }
            else
            {
                AISelling = false;
                GetBestPurchaseForAI(Map, Owner, Owner.Gold, out ChosenArea, out ChosenElement, out ChosenCount);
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

        public static long GetBestPurchaseForAI(SorcererStreetMap Map, Player Owner, int Gold, out Area BestArea, out ElementalAffinity BestElement, out int BestCount)
        {
            PlayerCharacterAIParameters Preferences = Owner.Inventory.Character.Character.PlayerCharacterAIParameter;
            int GoldReserve = Preferences.GetGoldReserve();
            int DesiredCount = 5 + 5 * Math.Clamp(Convert.ToInt32(Preferences.SymbolBuy), 1, 9);
            int ChainPreference = Math.Clamp(Convert.ToInt32(Preferences.SymbolChainBuy), 1, 9);
            int MinimumChain = ChainPreference - 1;
            if (ChainPreference >= 5)
            {
                MinimumChain = ChainPreference - 3;
            }

            BestArea = null;
            BestElement = ElementalAffinity.Neutral;
            BestCount = 0;
            long BestGain = 0;
            int BestPrice = 0;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Price = Market.GetPrice(Element);
                    int Holding = Owner.GetOwnedSymbols(MarketArea, Element);
                    int Capacity = Math.Min(SymbolMarket.MaximumHolding - Holding, int.MaxValue - Owner.DicOwnedSymbols[Element]);
                    int Count = Math.Max(0, Math.Min(DesiredCount, Math.Min(Capacity, (Gold - GoldReserve) / Price)));
                    if (Count == 0)
                    {
                        continue;
                    }

                    int LargestChain = 0;
                    int LargestPriceIncrease = 0;
                    int GoldForUpgrade = Gold - GoldReserve - Count * Price;
                    string ElementName = Element.ToString();
                    foreach (TerrainSorcererStreet Territory in MarketArea.ListTerrainInArea)
                    {
                        if (Territory.PlayerOwner != Owner || Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex] != ElementName)
                        {
                            continue;
                        }

                        int ChainLevel = Map.GetTerrainChainLevel(Territory);
                        LargestChain = Math.Max(LargestChain, ChainLevel);
                        int UpgradeLevel = Territory.LandLevel + 1;
                        if (ActionPanelTerrainLevelUpCommands.CanUpgrade(Owner, Territory) && ActionPanelTerrainLevelUpCommands.GetFinalUpgradePrice(Territory, UpgradeLevel) <= GoldForUpgrade)
                        {
                            int LandValueGain = Territory.CalculateValue(ChainLevel, UpgradeLevel) - Territory.CalculateValue(ChainLevel);
                            LargestPriceIncrease = Math.Max(LargestPriceIncrease, Math.Min(99 - Price, LandValueGain / 100));
                        }
                    }
                    if (LargestChain < MinimumChain)
                    {
                        continue;
                    }

                    long LapBonusGain = Map.SymbolEconomy.GetLapBonus(Owner, MarketArea, Element, Holding + Count) - Map.SymbolEconomy.GetLapBonus(Owner, MarketArea, Element, Holding);
                    long Gain = Convert.ToInt64(LargestPriceIncrease) * Count + LapBonusGain;
                    int PurchasePrice = Count * Price;
                    if (Gain > BestGain || (Gain > 0 && Gain == BestGain && PurchasePrice < BestPrice))
                    {
                        BestArea = MarketArea;
                        BestElement = Element;
                        BestCount = Count;
                        BestGain = Gain;
                        BestPrice = PurchasePrice;
                    }
                }
            }
            return BestGain;
        }

        private void SellForAI(int GoldReserve, out Area BestArea, out ElementalAffinity BestElement, out int BestCount)
        {
            BestArea = null;
            BestElement = ElementalAffinity.Neutral;
            BestCount = 0;
            long BestGoldRaised = 0;
            long BestBonusLost = long.MaxValue;
            long Shortfall = Convert.ToInt64(GoldReserve) - Owner.Gold;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Price = Market.GetPrice(Element);
                    int Count = Convert.ToInt32(Math.Min(GetTradeLimit(MarketArea, Element, true), (Shortfall + Price - 1) / Price));
                    if (Count == 0)
                    {
                        continue;
                    }

                    long GoldRaised = Math.Min(Shortfall, Convert.ToInt64(Count) * Price);
                    int Holding = Owner.GetOwnedSymbols(MarketArea, Element);
                    long BonusLost = Map.SymbolEconomy.GetLapBonus(Owner, MarketArea, Element, Holding) - Map.SymbolEconomy.GetLapBonus(Owner, MarketArea, Element, Holding - Count);
                    if (GoldRaised > BestGoldRaised || (GoldRaised == BestGoldRaised && BonusLost < BestBonusLost))
                    {
                        BestArea = MarketArea;
                        BestElement = Element;
                        BestCount = Count;
                        BestGoldRaised = GoldRaised;
                        BestBonusLost = BonusLost;
                    }
                }
            }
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

        public override void Draw(CustomSpriteBatch Batch)
        {
            int BoxWidth = Math.Min(580, Constants.Width - 32);
            int BoxX = (Constants.Width - BoxWidth) / 2;
            int BoxY = Constants.Height / 2 - 110;
            int LineHeight = Map.fntMenuText.LineSpacing + 8;
            MenuHelper.DrawBorderlessBox(Batch, new Vector2(BoxX, BoxY), BoxWidth, LineHeight * 8);
            int TextX = BoxX + 18;
            int TextY = BoxY + 8;
            string ShopTitle = "Temple";
            if (IsDeficiencySale)
            {
                ShopTitle = "Insufficient magic";
            }
            Batch.DrawString(Map.fntMenuText, ShopTitle + "   Gold " + Owner.Gold + "G", new Vector2(TextX, TextY), Color.White);
            TextY += LineHeight;

            if (Step == ShopSteps.Trade)
            {
                DrawOption(Batch, "Buy symbols", TextX, TextY, ActionMenuCursor == 0);
                DrawOption(Batch, "Sell symbols", TextX, TextY + LineHeight, ActionMenuCursor == 1);
                DrawOption(Batch, "Leave", TextX, TextY + 2 * LineHeight, ActionMenuCursor == 2);
                return;
            }

            if (Step == ShopSteps.Area)
            {
                int FirstArea = Math.Max(0, Math.Min(AreaIndex - 2, Map.ListArea.Count - 5));
                for (int A = FirstArea; A < Math.Min(Map.ListArea.Count, FirstArea + 5); A++)
                {
                    DrawOption(Batch, Map.ListArea[A].Name, TextX, TextY, A == AreaIndex);
                    TextY += LineHeight;
                }
                return;
            }

            Area Area = Map.ListArea[AreaIndex];
            SymbolMarket Market = Map.SymbolEconomy.GetMarket(Area);
            Batch.DrawString(Map.fntMenuText, Area.Name, new Vector2(TextX, TextY), Color.White);
            TextY += LineHeight;
            if (Step == ShopSteps.Element)
            {
                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    ElementalAffinity Element = SymbolMarket.Elements[E];
                    DrawOption(Batch, Element + "   " + Market.GetPrice(Element) + "G each   Owned " + Owner.GetOwnedSymbols(Area, Element), TextX, TextY, E == ElementIndex);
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
            DrawOption(Batch, TradeLabel + " " + Quantity + " " + SelectedElement + "   " + Convert.ToInt64(Quantity) * UnitPrice + "G", TextX, TextY, true);
            DrawOption(Batch, UnitPrice + "G each   Maximum " + GetTradeLimit(Area, SelectedElement, Selling), TextX, TextY + LineHeight, false);
            DrawOption(Batch, "Up/Down 1   Left/Right 10", TextX, TextY + 2 * LineHeight, false);
        }

        private void DrawOption(CustomSpriteBatch Batch, string Label, int X, int Y, bool Selected)
        {
            if (Selected)
            {
                Label = "> " + Label;
            }
            Batch.DrawString(Map.fntMenuText, Label, new Vector2(X, Y), Color.White);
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
