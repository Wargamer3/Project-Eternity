using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player loses between 1 and the maximum loss of the symbols they hold in one area and element picked at random.
    public sealed class LoseRandomSymbolsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Lose Random Symbols";

        private int _MaximumLoss;

        public LoseRandomSymbolsEffect()
            : this(null)
        {
        }

        public LoseRandomSymbolsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumLoss = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumLoss);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player SymbolOwner = LocalContext.SelfCreature.Owner;
            List<Area> ListHoldingArea = new List<Area>();
            List<ElementalAffinity> ListHoldingElement = new List<ElementalAffinity>();
            foreach (Area MarketArea in Map.ListArea)
            {
                foreach (ElementalAffinity MarketElement in SymbolMarket.Elements)
                {
                    if (SymbolOwner.GetOwnedSymbols(MarketArea, MarketElement) > 0)
                    {
                        ListHoldingArea.Add(MarketArea);
                        ListHoldingElement.Add(MarketElement);
                    }
                }
            }

            if (ListHoldingArea.Count == 0)
            {
                return null;
            }

            int HoldingIndex = RandomHelper.Next(ListHoldingArea.Count);
            Area LostArea = ListHoldingArea[HoldingIndex];
            ElementalAffinity LostElement = ListHoldingElement[HoldingIndex];
            int LostSymbols = Math.Min(SymbolOwner.GetOwnedSymbols(LostArea, LostElement), RandomHelper.Next(_MaximumLoss) + 1);
            SymbolOwner.ChangeOwnedSymbols(LostArea, LostElement, -LostSymbols);
            Map.UpdateTotalMagic();
            return "Lost " + LostSymbols + " " + LostElement + " symbols";
        }

        protected override BaseEffect DoCopy()
        {
            LoseRandomSymbolsEffect NewEffect = new LoseRandomSymbolsEffect(Params);
            NewEffect._MaximumLoss = _MaximumLoss;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LoseRandomSymbolsEffect SourceEffect = (LoseRandomSymbolsEffect)Copy;
            _MaximumLoss = SourceEffect._MaximumLoss;
        }

        #region Properties

        [Category("Effects")]
        [Description("The most symbols the player can lose. The loss is picked at random from 1 to this value.")]
        [DefaultValue(0)]
        public int MaximumLoss
        {
            get
            {
                return _MaximumLoss;
            }
            set
            {
                _MaximumLoss = value;
            }
        }

        #endregion
    }
}
