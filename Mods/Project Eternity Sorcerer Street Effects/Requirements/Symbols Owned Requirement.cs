using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SymbolsOwnedRequirement : SorcererStreetRequirement
    {
        private int _MinimumCount = 1;

        public SymbolsOwnedRequirement()
            : this(null)
        {
        }

        public SymbolsOwnedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Symbols Owned", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumCount);
        }

        public override bool CanActivatePassive()
        {
            int OwnedSymbolCount = 0;
            Player TargetPlayer = Params.GlobalSpellContext.Target;
            foreach (Area MarketArea in Params.Map.ListArea)
            {
                foreach (CreatureCard.ElementalAffinity Element in SymbolMarket.Elements)
                {
                    OwnedSymbolCount += TargetPlayer.GetOwnedSymbols(MarketArea, Element);
                }
            }
            return OwnedSymbolCount >= _MinimumCount;
        }

        public override BaseSkillRequirement Copy()
        {
            SymbolsOwnedRequirement NewRequirement = new SymbolsOwnedRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SymbolsOwnedRequirement CopyRequirement = (SymbolsOwnedRequirement)Copy;
            _MinimumCount = CopyRequirement._MinimumCount;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Minimum number of symbols the selected player must own in the map markets.")]
        [DefaultValue(1)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }
            set
            {
                _MinimumCount = value;
            }
        }

        #endregion
    }
}
