using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user takes one random symbol from the target player.
    /// </summary>
    public sealed class StealSymbolEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Steal Symbol";

        public StealSymbolEffect()
            : this(null)
        {
        }

        public StealSymbolEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            int SymbolCount = Params.Map.SymbolEconomy.GetHoldingCount(SpellContext.Target);
            if (SymbolCount > 0)
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(2L * Params.Map.SymbolEconomy.GetHoldingValue(SpellContext.Target) / SymbolCount);
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SymbolOwner = LocalContext.SelfCreature.Owner;
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            List<Area> ListSymbolArea = new List<Area>();
            List<CreatureCard.ElementalAffinity> ListSymbolElement = new List<CreatureCard.ElementalAffinity>();
            foreach (Area SymbolArea in Params.Map.ListArea)
            {
                foreach (CreatureCard.ElementalAffinity SymbolElement in SymbolMarket.Elements)
                {
                    for (int S = 0; S < SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolElement); S++)
                    {
                        ListSymbolArea.Add(SymbolArea);
                        ListSymbolElement.Add(SymbolElement);
                    }
                }
            }

            if (ListSymbolArea.Count == 0)
            {
                return null;
            }

            int StolenIndex = RandomHelper.Next(ListSymbolArea.Count);
            SymbolOwner.ChangeOwnedSymbols(ListSymbolArea[StolenIndex], ListSymbolElement[StolenIndex], -1);
            SpellUser.ChangeOwnedSymbols(ListSymbolArea[StolenIndex], ListSymbolElement[StolenIndex], 1);
            Params.Map.UpdateTotalMagic();
            return "Steal a symbol of " + ListSymbolElement[StolenIndex];
        }

        protected override BaseEffect DoCopy()
        {
            return new StealSymbolEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
