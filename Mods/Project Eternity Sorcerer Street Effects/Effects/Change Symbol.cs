using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using ProjectEternity.Core;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeSymbolsEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }
        public enum SymbolSelections { Terrain, Random, TargetMostNumerous, Neutral, Fire, Water, Earth, Air, Every, RandomHolding }
        public enum AreaSelections { Terrain, Random }

        public static string Name = "Sorcerer Street Change Symbols";
        private const int SymbolsPerEffectiveness = 10;

        private Targets _Target;
        private SymbolSelections _SymbolSelection;
        private AreaSelections _AreaSelection;
        private SignOperators _SignOperator;
        private NumberTypes _NumberType;
        private string _Value;

        public ChangeSymbolsEffect()
            : base(Name, false)
        {
            _SignOperator = SignOperators.PlusEqual;
            _Value = string.Empty;
        }

        public ChangeSymbolsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _SignOperator = SignOperators.PlusEqual;
            _Value = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _SymbolSelection = (SymbolSelections)BR.ReadByte();
            _AreaSelection = (AreaSelections)BR.ReadByte();
            _SignOperator = (SignOperators)BR.ReadByte();
            _NumberType = (NumberTypes)BR.ReadByte();
            _Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_SymbolSelection);
            BW.Write((byte)_AreaSelection);
            BW.Write((byte)_SignOperator);
            BW.Write((byte)_NumberType);
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            if (Map == null)
            {
                return null;
            }

            Player SymbolOwner = LocalContext.SelfCreature.Owner;
            if (_Target == Targets.Opponent)
            {
                SymbolOwner = LocalContext.OpponentCreature.Owner;
            }

            TerrainSorcererStreet TargetTerritory = LocalContext.ActiveTerrain;
            if (TargetTerritory == null)
            {
                TargetTerritory = Map.GetTerrain(SymbolOwner.GamePiece.Position);
            }

            Area MarketArea = Map.GetTerrainArea(TargetTerritory);
            if (_AreaSelection == AreaSelections.Random)
            {
                MarketArea = Map.ListArea[RandomHelper.Next(Map.ListArea.Count)];
            }

            List<ElementalAffinity> ListElement = new List<ElementalAffinity>();
            if (_SymbolSelection == SymbolSelections.TargetMostNumerous)
            {
                int LargestHolding = 0;
                ElementalAffinity LargestElement = ElementalAffinity.Neutral;
                foreach (Area SymbolArea in Map.ListArea)
                {
                    foreach (ElementalAffinity SymbolElement in SymbolMarket.Elements)
                    {
                        int SymbolCount = SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolElement);
                        if (SymbolCount > LargestHolding)
                        {
                            LargestHolding = SymbolCount;
                            MarketArea = SymbolArea;
                            LargestElement = SymbolElement;
                        }
                    }
                }

                if (LargestHolding == 0)
                {
                    return "No symbols to change";
                }

                ListElement.Add(LargestElement);
            }
            else if (_SymbolSelection == SymbolSelections.RandomHolding)
            {
                List<Area> ListHoldingArea = new List<Area>();
                List<ElementalAffinity> ListHoldingElement = new List<ElementalAffinity>();
                foreach (Area SymbolArea in Map.ListArea)
                {
                    foreach (ElementalAffinity SymbolElement in SymbolMarket.Elements)
                    {
                        if (SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolElement) > 0)
                        {
                            ListHoldingArea.Add(SymbolArea);
                            ListHoldingElement.Add(SymbolElement);
                        }
                    }
                }

                if (ListHoldingArea.Count == 0)
                {
                    return "No symbols to change";
                }

                int HoldingIndex = RandomHelper.Next(ListHoldingArea.Count);
                MarketArea = ListHoldingArea[HoldingIndex];
                ListElement.Add(ListHoldingElement[HoldingIndex]);
            }
            else if (_SymbolSelection == SymbolSelections.Terrain)
            {
                ElementalAffinity TerrainElement = Map.SymbolEconomy.GetSymbolElement(TargetTerritory);
                if (TerrainElement == ElementalAffinity.Neutral)
                {
                    return "The battle territory has no elemental symbols";
                }

                ListElement.Add(TerrainElement);
            }
            else if (_SymbolSelection == SymbolSelections.Random)
            {
                ListElement.Add(SymbolMarket.Elements[RandomHelper.Next(SymbolMarket.Elements.Count)]);
            }
            else if (_SymbolSelection == SymbolSelections.Every)
            {
                ListElement.AddRange(SymbolMarket.Elements);
            }
            else
            {
                ListElement.Add((ElementalAffinity)((int)_SymbolSelection - (int)SymbolSelections.Neutral));
            }

            string Result = null;
            foreach (ElementalAffinity Element in ListElement)
            {
                if (SymbolMarket.IsMarketElement(Element))
                {
                    int NewSymbolCount = ChangeHolding(SymbolOwner, MarketArea, Element);
                    Result = "Own " + NewSymbolCount + " " + Element + " symbols";
                }
            }

            Map.UpdateTotalMagic();
            return Result;
        }

        private int ChangeHolding(Player SymbolOwner, Area MarketArea, ElementalAffinity Element)
        {
            int PreviousSymbolCount = SymbolOwner.GetOwnedSymbols(MarketArea, Element);
            int NewSymbolCount = GetChangedSymbolCount(PreviousSymbolCount, decimal.Parse(Params.ActiveParser.Evaluate(_Value), CultureInfo.InvariantCulture));
            SymbolOwner.ChangeOwnedSymbols(MarketArea, Element, NewSymbolCount - PreviousSymbolCount);
            return NewSymbolCount;
        }

        private int GetChangedSymbolCount(int PreviousSymbolCount, decimal SymbolValue)
        {
            decimal SymbolOperand = SymbolValue;
            if (_NumberType != NumberTypes.Absolute)
            {
                SymbolOperand = SymbolOperand * PreviousSymbolCount / 100m;
            }

            int NewSymbolCount = PreviousSymbolCount;
            switch (_SignOperator)
            {
                case SignOperators.Equal:
                    NewSymbolCount = (int)SymbolOperand;
                    break;

                case SignOperators.PlusEqual:
                    NewSymbolCount = PreviousSymbolCount + (int)SymbolOperand;
                    break;

                case SignOperators.MinusEqual:
                    NewSymbolCount = PreviousSymbolCount - (int)SymbolOperand;
                    break;

                case SignOperators.MultiplicatedEqual:
                    NewSymbolCount = (int)(PreviousSymbolCount * SymbolOperand);
                    break;

                case SignOperators.DividedEqual:
                    NewSymbolCount = (int)(PreviousSymbolCount / SymbolOperand);
                    break;

                case SignOperators.ModuloEqual:
                    NewSymbolCount = (int)(PreviousSymbolCount % SymbolOperand);
                    break;
            }

            return Math.Clamp(NewSymbolCount, 0, SymbolMarket.MaximumHolding);
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null || _AreaSelection == AreaSelections.Random || _SymbolSelection == SymbolSelections.Terrain || _SymbolSelection == SymbolSelections.Random
                || _SymbolSelection == SymbolSelections.RandomHolding || !decimal.TryParse(_Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal SymbolValue))
            {
                return false;
            }

            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Preview.SpellContext;
            Player SymbolOwner = SpellContext.SpellUser;
            if (_Target == Targets.Opponent)
            {
                SymbolOwner = SpellContext.Target;
            }

            bool IsEnemyOwner = SymbolOwner.TeamIndex != SpellContext.SpellUser.TeamIndex;
            if (IsEnemyOwner && Map.SymbolEconomy.GetHoldingCount(SymbolOwner) <= Preview.SpellUserPreferences.SpellEffectiveness * SymbolsPerEffectiveness)
            {
                Preview.TargetExcludedByAI = true;
            }

            long GoldChange = 0;
            if (_SymbolSelection == SymbolSelections.TargetMostNumerous)
            {
                int LargestHolding = 0;
                Area LargestArea = null;
                ElementalAffinity LargestElement = ElementalAffinity.Neutral;
                foreach (Area SymbolArea in Map.ListArea)
                {
                    foreach (ElementalAffinity SymbolElement in SymbolMarket.Elements)
                    {
                        int SymbolCount = SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolElement);
                        if (SymbolCount > LargestHolding)
                        {
                            LargestHolding = SymbolCount;
                            LargestArea = SymbolArea;
                            LargestElement = SymbolElement;
                        }
                    }
                }

                if (LargestArea != null)
                {
                    GoldChange = GetHoldingGoldChange(SymbolOwner, LargestArea, LargestElement, SymbolValue);
                }
            }
            else
            {
                Area MarketArea = Map.GetTerrainArea(Map.GetTerrain(SymbolOwner.GamePiece.Position));
                foreach (ElementalAffinity SymbolElement in SymbolMarket.Elements)
                {
                    if (_SymbolSelection == SymbolSelections.Every || IsSelectedElement(SymbolElement))
                    {
                        GoldChange += GetHoldingGoldChange(SymbolOwner, MarketArea, SymbolElement, SymbolValue);
                    }
                }
            }

            if (IsEnemyOwner)
            {
                GoldChange = -GoldChange;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(GoldChange);
            return true;
        }

        private long GetHoldingGoldChange(Player SymbolOwner, Area MarketArea, ElementalAffinity Element, decimal SymbolValue)
        {
            int PreviousSymbolCount = SymbolOwner.GetOwnedSymbols(MarketArea, Element);
            int SymbolCountChange = GetChangedSymbolCount(PreviousSymbolCount, SymbolValue) - PreviousSymbolCount;
            return Convert.ToInt64(SymbolCountChange) * Params.Map.SymbolEconomy.GetMarket(MarketArea).GetPrice(Element);
        }

        private bool IsSelectedElement(ElementalAffinity Element)
        {
            switch (_SymbolSelection)
            {
                case SymbolSelections.Fire:
                    return Element == ElementalAffinity.Fire;

                case SymbolSelections.Water:
                    return Element == ElementalAffinity.Water;

                case SymbolSelections.Earth:
                    return Element == ElementalAffinity.Earth;

                case SymbolSelections.Air:
                    return Element == ElementalAffinity.Air;

                default:
                    return false;
            }
        }

        protected override BaseEffect DoCopy()
        {
            ChangeSymbolsEffect NewEffect = new ChangeSymbolsEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._SymbolSelection = _SymbolSelection;
            NewEffect._AreaSelection = _AreaSelection;
            NewEffect._SignOperator = _SignOperator;
            NewEffect._NumberType = _NumberType;
            NewEffect._Value = _Value;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeSymbolsEffect NewEffect = (ChangeSymbolsEffect)Copy;

            _Target = NewEffect._Target;
            _SymbolSelection = NewEffect._SymbolSelection;
            _AreaSelection = NewEffect._AreaSelection;
            _SignOperator = NewEffect._SignOperator;
            _NumberType = NewEffect._NumberType;
            _Value = NewEffect._Value;
        }

        #region Properties

        [Category("Effects")]
        [Description("The player whose symbols change.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Effects")]
        [Description("The element or rule used to choose which symbols change. Every changes all four elements; Random Holding picks one of the owner's nonempty holdings.")]
        [DefaultValue(SymbolSelections.Terrain)]
        public SymbolSelections SymbolSelection
        {
            get
            {
                return _SymbolSelection;
            }
            set
            {
                _SymbolSelection = value;
            }
        }

        [Category("Effects")]
        [Description("Terrain uses the area of the effect's land, or of the owner's square. Random picks an area at random. Ignored by Target Most Numerous and Random Holding, which choose their own area.")]
        [DefaultValue(AreaSelections.Terrain)]
        public AreaSelections AreaSelection
        {
            get
            {
                return _AreaSelection;
            }
            set
            {
                _AreaSelection = value;
            }
        }

        [Category("Effects")]
        [Description("The arithmetic operation to apply to the symbol count.")]
        [DefaultValue(SignOperators.PlusEqual)]
        public SignOperators SignOperator
        {
            get
            {
                return _SignOperator;
            }
            set
            {
                _SignOperator = value;
            }
        }

        [Category("Effects")]
        [Description("Whether the formula gives a fixed number of symbols or a percentage of the current count.")]
        [DefaultValue(NumberTypes.Absolute)]
        public NumberTypes NumberType
        {
            get
            {
                return _NumberType;
            }
            set
            {
                _NumberType = value;
            }
        }

        [Category("Effects")]
        [Description("The formula that supplies the symbol count or percentage used by the arithmetic operation.")]
        [DefaultValue("")]
        public string Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        #endregion
    }
}
