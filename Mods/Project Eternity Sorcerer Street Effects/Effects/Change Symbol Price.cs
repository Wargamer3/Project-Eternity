using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Raises or lowers the price of one element's symbols by a percentage, in one area picked at random or in every area.
    public sealed class ChangeSymbolPriceEffect : SorcererStreetEffect
    {
        public enum SymbolElements { Fire, Water, Earth, Air }

        public enum AreaSelections { Random, Every }

        public static string Name = "Sorcerer Street Change Symbol Price";

        private SymbolElements _SymbolElement = SymbolElements.Fire;
        private AreaSelections _AreaSelection = AreaSelections.Random;
        private int _Percent;

        public ChangeSymbolPriceEffect()
            : this(null)
        {
        }

        public ChangeSymbolPriceEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SymbolElement = (SymbolElements)BR.ReadByte();
            _AreaSelection = (AreaSelections)BR.ReadByte();
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SymbolElement);
            BW.Write((byte)_AreaSelection);
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            if (Map.ListArea.Count == 0)
            {
                return null;
            }

            ElementalAffinity Element = GetElement();
            if (_AreaSelection == AreaSelections.Random)
            {
                ChangePrice(Map.SymbolEconomy.GetMarket(Map.ListArea[RandomHelper.Next(Map.ListArea.Count)]), Element);
            }
            else
            {
                foreach (Area MarketArea in Map.ListArea)
                {
                    ChangePrice(Map.SymbolEconomy.GetMarket(MarketArea), Element);
                }
            }

            Map.UpdateTotalMagic();
            return Element + " symbol price changed by " + _Percent + "%";
        }

        private void ChangePrice(SymbolMarket Market, ElementalAffinity Element)
        {
            int Price = Market.GetPrice(Element);
            Market.SetPrice(Element, Price + Price * _Percent / 100);
        }

        private ElementalAffinity GetElement()
        {
            switch (_SymbolElement)
            {
                case SymbolElements.Water:
                    return ElementalAffinity.Water;

                case SymbolElements.Earth:
                    return ElementalAffinity.Earth;

                case SymbolElements.Air:
                    return ElementalAffinity.Air;

                default:
                    return ElementalAffinity.Fire;
            }
        }

        protected override BaseEffect DoCopy()
        {
            ChangeSymbolPriceEffect NewEffect = new ChangeSymbolPriceEffect(Params);
            NewEffect._SymbolElement = _SymbolElement;
            NewEffect._AreaSelection = _AreaSelection;
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeSymbolPriceEffect SourceEffect = (ChangeSymbolPriceEffect)Copy;
            _SymbolElement = SourceEffect._SymbolElement;
            _AreaSelection = SourceEffect._AreaSelection;
            _Percent = SourceEffect._Percent;
        }

        #region Properties

        [Category("Effects")]
        [Description("The element whose symbol price changes.")]
        [DefaultValue(SymbolElements.Fire)]
        public SymbolElements SymbolElement
        {
            get
            {
                return _SymbolElement;
            }
            set
            {
                _SymbolElement = value;
            }
        }

        [Category("Effects")]
        [Description("Change the price in one area picked at random or in every area.")]
        [DefaultValue(AreaSelections.Random)]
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
        [Description("The percentage added to the price. A negative value lowers it.")]
        [DefaultValue(0)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
