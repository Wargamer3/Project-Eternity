using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureExchange : ActionPanelSpellChoice
    {
        private readonly int OwnerIndex;
        private readonly Player Owner;
        private readonly TerrainSorcererStreet Territory;
        private readonly CreatureCard OutgoingCreature;
        private readonly List<CreatureCard> ListReplacement;
        private readonly CreatureCard AIReplacement;

        internal ActionPanelCreatureExchange(SorcererStreetMap Map, int OwnerIndex, TerrainSorcererStreet Territory, List<CreatureCard> ListReplacement, CreatureCard AIReplacement = null)
            : base(Map, Map.ListPlayer[OwnerIndex], "Exchange " + Territory.DefendingCreature.Name + " for which creature?", ListReplacement.Count)
        {
            this.OwnerIndex = OwnerIndex;
            Owner = Map.ListPlayer[OwnerIndex];
            this.Territory = Territory;
            OutgoingCreature = Territory.DefendingCreature;
            this.ListReplacement = ListReplacement;
            this.AIReplacement = AIReplacement;
        }

        internal static List<CreatureCard> GetReplacements(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            List<CreatureCard> ListReplacement = new List<CreatureCard>();
            if (!CanExchange(Map, Owner, Territory))
            {
                return ListReplacement;
            }

            for (int C = 0; C < Owner.ListCardInHand.Count; C++)
            {
                CreatureCard Replacement = Owner.GetCreatureInHand(C);
                if (Replacement != null && Map.CanSummonCreature(Owner, Replacement, Territory))
                {
                    ListReplacement.Add(Replacement);
                }
            }
            return ListReplacement;
        }

        private static bool CanExchange(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            return !Map.IsOnlineClient && Map.OnlineServer == null && Territory.PlayerOwner == Owner && Territory.DefendingCreature != null && Owner.ListSummonedCreature.Contains(Territory)
                && Map.ListSummonedCreature.Contains(Territory) && !Map.GetGlobalCreatureAbilities().DisableMoveAndExchange;
        }

        protected override int GetPreferredChoiceIndex()
        {
            if (AIReplacement == null)
            {
                return 0;
            }

            for (int C = 0; C < ListReplacement.Count; C++)
            {
                if (ListReplacement[C] == AIReplacement)
                {
                    return C;
                }
            }
            return 0;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            CreatureCard Replacement = ListReplacement[ChoiceIndex];
            return Replacement.Name + " (" + Owner.GetFinalCardCost(Replacement, Map) + "G)";
        }

        protected override void Choose(int ChoiceIndex)
        {
            CreatureCard Replacement = ListReplacement[ChoiceIndex];
            if (!CanReplace(Replacement))
            {
                return;
            }

            ChooseSacrifices(Replacement, new List<Card>());
        }

        private bool CanReplace(CreatureCard Replacement)
        {
            return Territory.DefendingCreature == OutgoingCreature && CanExchange(Map, Owner, Territory) && Map.CanSummonCreature(Owner, Replacement, Territory);
        }

        private void ChooseSacrifices(CreatureCard Replacement, List<Card> ListSacrifice)
        {
            if (!CanReplace(Replacement))
            {
                return;
            }

            int SacrificeCount = Map.GetSummonDiscardCount(Replacement);
            if (ListSacrifice.Count > SacrificeCount)
            {
                return;
            }

            foreach (Card Sacrifice in ListSacrifice)
            {
                if (!Owner.ListCardInHand.Contains(Sacrifice))
                {
                    return;
                }
            }

            if (ListSacrifice.Count < SacrificeCount)
            {
                List<Card> ListSacrificeChoice = new List<Card>();
                foreach (Card HandCard in Owner.ListCardInHand)
                {
                    if (HandCard != Replacement && !ListSacrifice.Contains(HandCard))
                    {
                        ListSacrificeChoice.Add(HandCard);
                    }
                }

                AddToPanelListAndSelect(new ExchangeSacrifice(this, Replacement, SacrificeCount, ListSacrificeChoice, ListSacrifice));
                return;
            }

            CreatureCard ReturnedCreature = OutgoingCreature.CopyForHand(Map.SorcererStreetParams);
            Map.PayCreatureSummon(Owner, Replacement, Territory, ListSacrifice);
            Map.RemoveSummonedCreature(Territory);
            Owner.ListCardInHand.Add(ReturnedCreature);
            Replacement.ClearEnchant();
            Map.PlaceSpellCreature(Territory, Owner, Replacement, true);

            if (Territory.DefendingCreature == Replacement && Territory.PlayerOwner == Owner && Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Immediate)
            {
                Map.Camera3DOverride = null;
                Map.ListActionMenuChoice.RemoveAllActionPanels();
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, OwnerIndex, false, Territory));
            }
            else
            {
                Map.EndPlayerPhase();
            }
        }

        internal static double GetExchangeValue(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, CreatureCard Replacement)
        {
            int Price = Owner.GetFinalCardCost(Replacement, Map);
            int SacrificeCount = Map.GetSummonDiscardCount(Replacement);
            foreach (Card Sacrifice in ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(Owner, Replacement, SacrificeCount))
            {
                Price += Sacrifice.MagicCost;
            }

            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            CreatureCard Defender = Territory.DefendingCreature;
            CardAbilities DefenderAbilities = Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            CardAbilities ReplacementAbilities = Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            int OldLandHP = BattlePreparationSequence.GetLandBonus(DefenderAbilities, TerrainType, Territory.LandLevel);
            int NewLandHP = BattlePreparationSequence.GetLandBonus(ReplacementAbilities, TerrainType, Territory.LandLevel);
            int DefenseGain = 2 * (Replacement.CurrentHP + NewLandHP - Defender.CurrentHP - OldLandHP) + Replacement.CurrentST - Defender.CurrentST;
            int LandValue = Territory.CalculateValue(Map.GetTerrainChainLevel(Territory));
            return Convert.ToDouble(DefenseGain) * LandValue / 200 - Price;
        }

        private sealed class ExchangeSacrifice : ActionPanelSpellChoice
        {
            private readonly ActionPanelCreatureExchange Exchange;
            private readonly CreatureCard Replacement;
            private readonly List<Card> ListSacrificeChoice;
            private readonly List<Card> ListSacrifice;

            public ExchangeSacrifice(ActionPanelCreatureExchange Exchange, CreatureCard Replacement, int SacrificeCount, List<Card> ListSacrificeChoice, List<Card> ListSacrifice)
                : base(Exchange.Map, Exchange.Owner, "Choose sacrifice " + (ListSacrifice.Count + 1) + " of " + SacrificeCount, ListSacrificeChoice.Count)
            {
                this.Exchange = Exchange;
                this.Replacement = Replacement;
                this.ListSacrificeChoice = ListSacrificeChoice;
                this.ListSacrifice = ListSacrifice;
            }

            protected override int GetPreferredChoiceIndex()
            {
                int BestIndex = 0;
                int BestCost = int.MaxValue;
                for (int C = 0; C < ListSacrificeChoice.Count; C++)
                {
                    int Cost = ListSacrificeChoice[C].MagicCost;
                    if (Cost < BestCost)
                    {
                        BestCost = Cost;
                        BestIndex = C;
                    }
                }
                return BestIndex;
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                Card Sacrifice = ListSacrificeChoice[ChoiceIndex];
                return Sacrifice.Name + " [" + Sacrifice.CardType + "]";
            }

            protected override void Choose(int ChoiceIndex)
            {
                ListSacrifice.Add(ListSacrificeChoice[ChoiceIndex]);
                Exchange.ChooseSacrifices(Replacement, ListSacrifice);
            }
        }
    }
}
