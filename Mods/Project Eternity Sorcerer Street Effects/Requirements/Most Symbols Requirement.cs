using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MostSymbolsRequirement : SorcererStreetRequirement
    {
        public MostSymbolsRequirement()
            : this(null)
        {
        }

        public MostSymbolsRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Most Symbols", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetMap Map = Params.Map;
            int TargetSymbolCount = Map.SymbolEconomy.GetHoldingCount(Params.GlobalSpellContext.Target);
            foreach (Player OtherPlayer in Map.ListPlayer)
            {
                if (OtherPlayer.TeamIndex >= 0 && Map.SymbolEconomy.GetHoldingCount(OtherPlayer) > TargetSymbolCount)
                {
                    return false;
                }
            }

            return TargetSymbolCount > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new MostSymbolsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
