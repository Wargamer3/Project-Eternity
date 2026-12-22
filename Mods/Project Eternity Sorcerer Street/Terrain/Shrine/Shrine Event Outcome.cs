using System.Collections.Generic;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Keeps the state of the board from before a shrine event and describes what the event changed.
    /// </summary>
    public sealed class ShrineEventOutcome
    {
        private sealed class PlayerState
        {
            public readonly Player Owner;
            public readonly int Gold;
            public readonly Enchant ActiveEnchant;
            public readonly int PassedCheckpointCount;
            public readonly List<Card> ListCardInHand;
            public readonly List<int> ListSymbolCount;

            public PlayerState(Player Owner, List<Area> ListArea)
            {
                this.Owner = Owner;
                Gold = Owner.Gold;
                ActiveEnchant = Owner.Enchant;
                PassedCheckpointCount = Owner.ListPassedCheckpoint.Count;
                ListCardInHand = new List<Card>(Owner.ListCardInHand);
                ListSymbolCount = new List<int>();
                foreach (Area SymbolArea in ListArea)
                {
                    foreach (ElementalAffinity Element in SymbolMarket.Elements)
                    {
                        ListSymbolCount.Add(Owner.GetOwnedSymbols(SymbolArea, Element));
                    }
                }
            }
        }

        private sealed class CreatureState
        {
            public readonly TerrainSorcererStreet Territory;
            public readonly Player Owner;
            public readonly CreatureCard Creature;
            public readonly int HP;
            public readonly int ST;
            public readonly Enchant ActiveEnchant;

            public CreatureState(TerrainSorcererStreet Territory)
            {
                this.Territory = Territory;
                Owner = Territory.PlayerOwner;
                Creature = Territory.DefendingCreature;
                HP = Creature.CurrentHP;
                ST = Creature.CurrentST;
                ActiveEnchant = Creature.Enchant;
            }
        }

        private const string DestroyCardsEffectName = "Sorcerer Street Destroy Cards";
        private const string ChangeSymbolsEffectName = "Sorcerer Street Change Symbols";

        private readonly SorcererStreetMap Map;
        private readonly List<PlayerState> ListPlayerState;
        private readonly List<CreatureState> ListCreatureState;
        private readonly List<ShrineResult> ListResult;

        public ShrineEventOutcome(SorcererStreetMap Map)
        {
            this.Map = Map;
            ListResult = new List<ShrineResult>();
            ListPlayerState = new List<PlayerState>(Map.ListPlayer.Count);
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                ListPlayerState.Add(new PlayerState(BoardPlayer, Map.ListArea));
            }

            ListCreatureState = new List<CreatureState>(Map.ListSummonedCreature.Count);
            foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
            {
                ListCreatureState.Add(new CreatureState(OccupiedTerritory));
            }
        }

        public List<ShrineResult> GetListResult(ShrineEvent AppliedEvent, List<SorcererStreetEffect> ListActivatedEffect, Player Visitor)
        {
            ListResult.Clear();
            AddGoldResults(Visitor);
            foreach (PlayerState PreviousState in ListPlayerState)
            {
                AddEnchantResult(PreviousState, AppliedEvent);
                AddCheckpointResult(PreviousState);
                AddCardResults(PreviousState, ListActivatedEffect);
                AddSymbolResults(PreviousState, ListActivatedEffect);
            }

            foreach (CreatureState PreviousState in ListCreatureState)
            {
                AddCreatureResults(PreviousState, AppliedEvent);
            }

            return ListResult;
        }

        private void AddResult(Player Recipient, string Text)
        {
            ListResult.Add(new ShrineResult(Recipient, new SystemMessage(Text, Map.Symbols)));
        }

        private void AddGoldResults(Player Visitor)
        {
            int VisitorGoldChange = 0;
            int OtherPlayersGoldChange = 0;
            foreach (PlayerState PreviousState in ListPlayerState)
            {
                int GoldChange = PreviousState.Owner.Gold - PreviousState.Gold;
                if (PreviousState.Owner == Visitor)
                {
                    VisitorGoldChange = GoldChange;
                }
                else
                {
                    OtherPlayersGoldChange += GoldChange;
                }
            }

            bool IsTakenByVisitor = VisitorGoldChange > 0 && VisitorGoldChange == -OtherPlayersGoldChange;
            foreach (PlayerState PreviousState in ListPlayerState)
            {
                int GoldChange = PreviousState.Owner.Gold - PreviousState.Gold;
                if (IsTakenByVisitor)
                {
                    if (GoldChange < 0)
                    {
                        AddResult(PreviousState.Owner, Visitor.Name + "\ntook " + -GoldChange + "G\nfrom " + PreviousState.Owner.Name + ".");
                    }
                }
                else if (GoldChange > 0)
                {
                    AddResult(PreviousState.Owner, PreviousState.Owner.Name + "\nobtained " + GoldChange + "G");
                }
                else if (GoldChange < 0)
                {
                    AddResult(PreviousState.Owner, PreviousState.Owner.Name + "\nlost " + -GoldChange + "G");
                }
            }
        }

        private static string GetEnchantDescription(ShrineEvent AppliedEvent)
        {
            foreach (BaseAutomaticSkill ActiveSkill in AppliedEvent.ListActiveSkill)
            {
                if (ActiveSkill.Description.Length > 0)
                {
                    return ActiveSkill.Description;
                }
            }

            return "is\nenchanted with " + AppliedEvent.Name + ".";
        }

        private void AddEnchantResult(PlayerState PreviousState, ShrineEvent AppliedEvent)
        {
            Player EnchantedPlayer = PreviousState.Owner;
            if (EnchantedPlayer.Enchant == PreviousState.ActiveEnchant)
            {
                return;
            }

            if (EnchantedPlayer.Enchant == null)
            {
                AddResult(EnchantedPlayer, EnchantedPlayer.Name + "'s\nenchantment ended.");
            }
            else
            {
                AddResult(EnchantedPlayer, EnchantedPlayer.Name + " " + GetEnchantDescription(AppliedEvent));
            }
        }

        private void AddCheckpointResult(PlayerState PreviousState)
        {
            if (PreviousState.Owner.ListPassedCheckpoint.Count > PreviousState.PassedCheckpointCount)
            {
                AddResult(PreviousState.Owner, PreviousState.Owner.Name + "\npassed all forts");
            }
        }

        private static bool HasActivatedEffect(List<SorcererStreetEffect> ListActivatedEffect, string EffectName, Player TargetPlayer)
        {
            foreach (SorcererStreetEffect ActivatedEffect in ListActivatedEffect)
            {
                if (ActivatedEffect.EffectTypeName == EffectName && ActivatedEffect.GetSelfPlayer() == TargetPlayer)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddCardResults(PlayerState PreviousState, List<SorcererStreetEffect> ListActivatedEffect)
        {
            Player CardOwner = PreviousState.Owner;
            int LostCardCount = 0;
            foreach (Card PreviousCard in PreviousState.ListCardInHand)
            {
                if (!CardOwner.ListCardInHand.Contains(PreviousCard))
                {
                    LostCardCount++;
                    AddResult(CardOwner, CardOwner.Name + "\nlost " + PreviousCard.Name);
                }
            }

            int DrawnCardCount = CardOwner.ListCardInHand.Count - PreviousState.ListCardInHand.Count + LostCardCount;
            if (DrawnCardCount > 0)
            {
                AddResult(CardOwner, "Drawing " + DrawnCardCount + " cards");
            }
            else if (LostCardCount == 0 && HasActivatedEffect(ListActivatedEffect, DestroyCardsEffectName, CardOwner))
            {
                AddResult(CardOwner, CardOwner.Name + "\ndid not have a\ncorresponding card.");
            }
        }

        private void AddSymbolResults(PlayerState PreviousState, List<SorcererStreetEffect> ListActivatedEffect)
        {
            Player SymbolOwner = PreviousState.Owner;
            bool HoldingChanged = false;
            for (int A = 0; A < Map.ListArea.Count; A++)
            {
                Area SymbolArea = Map.ListArea[A];
                List<int> ListCountChange = new List<int>(SymbolMarket.Elements.Count);
                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    int PreviousCount = PreviousState.ListSymbolCount[A * SymbolMarket.Elements.Count + E];
                    ListCountChange.Add(SymbolOwner.GetOwnedSymbols(SymbolArea, SymbolMarket.Elements[E]) - PreviousCount);
                }

                if (IsSameGainForEachElement(ListCountChange))
                {
                    HoldingChanged = true;
                    AddResult(SymbolOwner, SymbolOwner.Name + "\nobtained " + ListCountChange[0] + " of each\n" + SymbolArea.Name + " symbol.");
                    continue;
                }

                for (int E = 0; E < SymbolMarket.Elements.Count; E++)
                {
                    string SymbolName = SymbolArea.Name + " {{Icon:" + SymbolMarket.Elements[E].ToString().ToLowerInvariant() + "}} symbols";
                    if (ListCountChange[E] > 0)
                    {
                        HoldingChanged = true;
                        AddResult(SymbolOwner, SymbolOwner.Name + " obtained\n" + ListCountChange[E] + " " + SymbolName);
                    }
                    else if (ListCountChange[E] < 0)
                    {
                        HoldingChanged = true;
                        AddResult(SymbolOwner, SymbolOwner.Name + " lost\n" + -ListCountChange[E] + " " + SymbolName);
                    }
                }
            }

            if (!HoldingChanged && HasActivatedEffect(ListActivatedEffect, ChangeSymbolsEffectName, SymbolOwner))
            {
                AddResult(SymbolOwner, SymbolOwner.Name + "\ndid not have a\ncorresponding symbol.");
            }
        }

        private static bool IsSameGainForEachElement(List<int> ListCountChange)
        {
            foreach (int CountChange in ListCountChange)
            {
                if (CountChange <= 0 || CountChange != ListCountChange[0])
                {
                    return false;
                }
            }

            return true;
        }

        private void AddCreatureResults(CreatureState PreviousState, ShrineEvent AppliedEvent)
        {
            CreatureCard Creature = PreviousState.Creature;
            string CreatureName = PreviousState.Owner.Name + "'s\n" + Creature.Name;
            if (PreviousState.Territory.DefendingCreature != Creature)
            {
                AddResult(PreviousState.Owner, CreatureName + "\nwas destroyed.");
                return;
            }

            string StatChange = string.Empty;
            if (Creature.CurrentST != PreviousState.ST)
            {
                StatChange += "\nST " + PreviousState.ST + " -> " + Creature.CurrentST;
            }

            if (Creature.CurrentHP != PreviousState.HP)
            {
                StatChange += "\nHP " + PreviousState.HP + " -> " + Creature.CurrentHP;
            }

            if (Creature.Enchant != PreviousState.ActiveEnchant)
            {
                if (Creature.Enchant == null)
                {
                    AddResult(PreviousState.Owner, "The enchantment on\n" + CreatureName + "\nended.");
                }
                else
                {
                    AddResult(PreviousState.Owner, CreatureName + " " + GetEnchantDescription(AppliedEvent));
                }
            }
            else if (StatChange.Length > 0)
            {
                AddResult(PreviousState.Owner, CreatureName + StatChange);
            }
        }
    }
}
