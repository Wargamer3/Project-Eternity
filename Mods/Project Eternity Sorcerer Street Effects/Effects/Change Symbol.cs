using System;
using System.IO;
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

        public enum SymbolSelections { Terrain, Random, TargetMostNumerous, Neutral, Fire, Water, Earth, Air }

        public static string Name = "Sorcerer Street Change Symbols";

        private Targets _Target;
        private SymbolSelections _SymbolSelection;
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
            _SignOperator = (SignOperators)BR.ReadByte();
            _NumberType = (NumberTypes)BR.ReadByte();
            _Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_SymbolSelection);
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
            ElementalAffinity Element = ElementalAffinity.Neutral;
            if (_SymbolSelection == SymbolSelections.TargetMostNumerous)
            {
                int LargestHolding = 0;
                foreach (Area SymbolArea in Map.ListArea)
                {
                    foreach (ElementalAffinity SymbolElement in SymbolMarket.Elements)
                    {
                        int SymbolCount = SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolElement);
                        if (SymbolCount > LargestHolding)
                        {
                            LargestHolding = SymbolCount;
                            MarketArea = SymbolArea;
                            Element = SymbolElement;
                        }
                    }
                }
                if (LargestHolding == 0)
                {
                    return "No symbols to change";
                }
            }
            else if (_SymbolSelection == SymbolSelections.Terrain)
            {
                Element = Map.SymbolEconomy.GetSymbolElement(TargetTerritory);
                if (Element == ElementalAffinity.Neutral)
                {
                    return "The battle territory has no elemental symbols";
                }
            }
            else if (_SymbolSelection == SymbolSelections.Random)
            {
                Element = SymbolMarket.Elements[RandomHelper.Next(SymbolMarket.Elements.Count)];
            }
            else
            {
                Element = (ElementalAffinity)((int)_SymbolSelection - (int)SymbolSelections.Neutral);
            }
            if (MarketArea == null || !SymbolMarket.IsMarketElement(Element))
            {
                return null;
            }

            int PreviousSymbolCount = SymbolOwner.GetOwnedSymbols(MarketArea, Element);
            decimal SymbolOperand = decimal.Parse(Params.ActiveParser.Evaluate(_Value), CultureInfo.InvariantCulture);
            if (_NumberType != NumberTypes.Absolute)
            {
                SymbolOperand = SymbolOperand * PreviousSymbolCount / 100m;
            }

            int NewSymbolCount;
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

                default:
                    return null;
            }

            SymbolOwner.ChangeOwnedSymbols(MarketArea, Element, Math.Max(0, NewSymbolCount) - PreviousSymbolCount);
            Map.UpdateTotalMagic();

            return "Own " + Math.Max(0, NewSymbolCount) + " " + Element + " symbols";
        }

        protected override BaseEffect DoCopy()
        {
            ChangeSymbolsEffect NewEffect = new ChangeSymbolsEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._SymbolSelection = _SymbolSelection;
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
        [Description("The element or rule used to choose which symbols change.")]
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
