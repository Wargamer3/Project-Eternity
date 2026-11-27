using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player gains symbols in one area picked at random, up to the holding limit.
    public sealed class GainSymbolsInRandomAreaEffect : SorcererStreetEffect
    {
        public enum SymbolSelections { Random, Every, Fire, Water, Earth, Air }

        public static string Name = "Sorcerer Street Gain Symbols In Random Area";

        private SymbolSelections _SymbolSelection = SymbolSelections.Random;
        private int _Amount;

        public GainSymbolsInRandomAreaEffect()
            : this(null)
        {
        }

        public GainSymbolsInRandomAreaEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SymbolSelection = (SymbolSelections)BR.ReadByte();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SymbolSelection);
            BW.Write(_Amount);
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

            Player SymbolOwner = LocalContext.SelfCreature.Owner;
            Area RandomArea = Map.ListArea[RandomHelper.Next(Map.ListArea.Count)];
            switch (_SymbolSelection)
            {
                case SymbolSelections.Random:
                    GainSymbols(SymbolOwner, RandomArea, SymbolMarket.Elements[RandomHelper.Next(SymbolMarket.Elements.Count)]);
                    break;

                case SymbolSelections.Every:
                    foreach (ElementalAffinity MarketElement in SymbolMarket.Elements)
                    {
                        GainSymbols(SymbolOwner, RandomArea, MarketElement);
                    }
                    break;

                case SymbolSelections.Fire:
                    GainSymbols(SymbolOwner, RandomArea, ElementalAffinity.Fire);
                    break;

                case SymbolSelections.Water:
                    GainSymbols(SymbolOwner, RandomArea, ElementalAffinity.Water);
                    break;

                case SymbolSelections.Earth:
                    GainSymbols(SymbolOwner, RandomArea, ElementalAffinity.Earth);
                    break;

                case SymbolSelections.Air:
                    GainSymbols(SymbolOwner, RandomArea, ElementalAffinity.Air);
                    break;
            }

            Map.UpdateTotalMagic();
            return "Gain symbols";
        }

        private void GainSymbols(Player SymbolOwner, Area SymbolArea, ElementalAffinity Element)
        {
            int GainedSymbols = Math.Clamp(SymbolMarket.MaximumHolding - SymbolOwner.GetOwnedSymbols(SymbolArea, Element), 0, _Amount);
            SymbolOwner.ChangeOwnedSymbols(SymbolArea, Element, GainedSymbols);
        }

        protected override BaseEffect DoCopy()
        {
            GainSymbolsInRandomAreaEffect NewEffect = new GainSymbolsInRandomAreaEffect(Params);
            NewEffect._SymbolSelection = _SymbolSelection;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GainSymbolsInRandomAreaEffect SourceEffect = (GainSymbolsInRandomAreaEffect)Copy;
            _SymbolSelection = SourceEffect._SymbolSelection;
            _Amount = SourceEffect._Amount;
        }

        #region Properties

        [Category("Effects")]
        [Description("The symbols gained: one element picked at random, every element, or one element.")]
        [DefaultValue(SymbolSelections.Random)]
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
        [Description("How many symbols of each selected element the player gains.")]
        [DefaultValue(0)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
