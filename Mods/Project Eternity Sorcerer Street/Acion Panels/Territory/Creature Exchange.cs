using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureExchange : ActionPanelSpellChoice
    {
        private const int NoElementSkipPercent = 70;
        private const int ExchangeHPMargin = 20;
        private const int ReplacementHPMargin = 30;
        private const int MinimumOnElementReplacementHP = 21;
        private const int LandCreatureOffElementScore = 10;
        private const int ReplacementOnElementScore = 10;
        private const int VulnerableLandCreatureScore = 20;
        private const int TerritoryAbilityExchangeScore = 20;
        private const int GlobalAbilityExchangeScore = 10;
        private const int BoostExchangeScore = 10;
        private const int EnchantedExchangeScore = 20;
        private const int ArmorExchangeScore = 20;
        private const int CostScoreDivisor = 4;

        private readonly int OwnerIndex;
        private readonly Player Owner;
        private readonly TerrainSorcererStreet Territory;
        private readonly CreatureCard OutgoingCreature;
        private readonly List<CreatureCard> ListReplacement;
        private readonly CreatureCard AIReplacement;

        public ActionPanelCreatureExchange(SorcererStreetMap Map, int OwnerIndex, TerrainSorcererStreet Territory, List<CreatureCard> ListReplacement, CreatureCard AIReplacement = null)
            : base(Map, Map.ListPlayer[OwnerIndex], "Exchange " + Territory.DefendingCreature.Name + " for which creature?", ListReplacement.Count)
        {
            this.OwnerIndex = OwnerIndex;
            Owner = Map.ListPlayer[OwnerIndex];
            this.Territory = Territory;
            OutgoingCreature = Territory.DefendingCreature;
            this.ListReplacement = ListReplacement;
            this.AIReplacement = AIReplacement;
        }

        public static List<CreatureCard> GetReplacements(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            List<CreatureCard> ListReplacement = new List<CreatureCard>();
            if (!CanExchange(Map, Owner, Territory))
            {
                return ListReplacement;
            }

            for (int C = 0; C < Owner.ListCardInHand.Count; C++)
            {
                CreatureCard Replacement = Owner.GetCreatureInHand(C);
                if (Replacement != null && ActionPanelCreatureSummon.CanSummonCreature(Map, Owner, Replacement, Territory))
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
            return Territory.DefendingCreature == OutgoingCreature && CanExchange(Map, Owner, Territory) && ActionPanelCreatureSummon.CanSummonCreature(Map, Owner, Replacement, Territory);
        }

        public void ChooseSacrifices(CreatureCard Replacement, List<Card> ListSacrifice)
        {
            if (!CanReplace(Replacement))
            {
                return;
            }

            int SacrificeCount = ActionPanelCreatureSummon.GetSummonDiscardCount(Map, Replacement);
            if (ListSacrifice.Count > SacrificeCount)
            {
                return;
            }

            foreach (Card CardToSacrifice in ListSacrifice)
            {
                if (!Owner.ListCardInHand.Contains(CardToSacrifice))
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

                AddToPanelListAndSelect(new ActionPanelCreatureExchangeSacrifice(Map, Owner, this, Replacement, SacrificeCount, ListSacrificeChoice, ListSacrifice));
                return;
            }

            CreatureCard ReturnedCreature = OutgoingCreature.CopyForHand(Map.SorcererStreetParams);
            ActionPanelCreatureSummon.PayCreatureSummon(Map, Owner, Replacement, Territory, ListSacrifice);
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

        public static bool CanExchangeCreatureForAI(AITerritoryCommands Decision)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (!IsLandExchangedForAI(Decision, OwnedTerritory))
                {
                    continue;
                }

                string TerrainType = Decision.GetTerrainType(OwnedTerritory);
                foreach (CreatureCard Replacement in GetReplacements(Decision.Map, Decision.ActivePlayer, OwnedTerritory))
                {
                    CardAbilities ReplacementAbilities = Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
                    if (!IsReplacementElementKeptAI(ReplacementAbilities) || Decision.ActivePlayer.GetFinalCardCost(Replacement, Decision.Map) > Decision.SpendableGold)
                    {
                        continue;
                    }

                    if (OwnedTerritory.DefendingCreature.CurrentHP + ExchangeHPMargin < Replacement.CurrentHP || AITerritoryCommands.HasLandElementAI(ReplacementAbilities, TerrainType))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static TerrainSorcererStreet GetExchangeForAI(AITerritoryCommands Decision, out CreatureCard BestReplacement)
        {
            BestReplacement = null;
            TerrainSorcererStreet ExchangeTerritory = null;
            long BestExchangeScore = 0;
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (!IsLandExchangedForAI(Decision, OwnedTerritory))
                {
                    continue;
                }

                foreach (CreatureCard Replacement in GetReplacements(Decision.Map, Decision.ActivePlayer, OwnedTerritory))
                {
                    if (!IsReplacementElementKeptAI(Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None)))
                    {
                        continue;
                    }

                    AIEffectPreview ReplacementPreview = new AIEffectPreview(new AIExpectedCreatureState(OwnedTerritory, Decision.ActivePlayer, Replacement));
                    ReplacementPreview.PreviewCardEffects(Decision.Map.SorcererStreetParams, Replacement);
                    AIExpectedCreatureState ExpectedReplacement = ReplacementPreview.ExpectedCreatureState;
                    if (!IsReplacementKeptAI(Decision, OwnedTerritory, Replacement, ExpectedReplacement.TargetProtection))
                    {
                        continue;
                    }

                    long ExchangeScore = GetExchangeScoreAI(Decision, OwnedTerritory, Replacement, ExpectedReplacement.ExchangeScore);
                    if (ExchangeScore > BestExchangeScore)
                    {
                        ExchangeTerritory = OwnedTerritory;
                        BestReplacement = Replacement;
                        BestExchangeScore = ExchangeScore;
                    }
                }
            }

            return ExchangeTerritory;
        }

        private static bool IsLandExchangedForAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            if (!AITerritoryCommands.IsSingleElementLand(TerrainType))
            {
                return false;
            }

            CreatureCard LandCreature = Territory.DefendingCreature;
            return !AITerritoryCommands.HasLandElementAI(LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant), TerrainType) || AITerritoryCommands.IsVulnerableAI(LandCreature);
        }

        private static bool IsReplacementElementKeptAI(CardAbilities ReplacementAbilities)
        {
            return AITerritoryCommands.HasElementAI(ReplacementAbilities) || RandomHelper.Next(100) >= NoElementSkipPercent;
        }

        private static bool IsReplacementKeptAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory, CreatureCard Replacement, bool HasTargetProtection)
        {
            CardAbilities ReplacementAbilities = Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            if (AITerritoryCommands.HasLandElementAI(ReplacementAbilities, Decision.GetTerrainType(Territory)) && (Replacement.CurrentHP >= MinimumOnElementReplacementHP || HasTargetProtection))
            {
                return true;
            }

            return Replacement.CurrentHP > Territory.DefendingCreature.CurrentHP + ReplacementHPMargin;
        }

        private static long GetExchangeScoreAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory, CreatureCard Replacement, int EffectExchangeScore)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            CreatureCard LandCreature = Territory.DefendingCreature;
            long ExchangeScore = 2L * Replacement.CurrentHP + EffectExchangeScore;
            if (!AITerritoryCommands.HasLandElementAI(LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant), TerrainType))
            {
                ExchangeScore += LandCreatureOffElementScore * Territory.LandLevel;
            }

            if (AITerritoryCommands.HasLandElementAI(Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), TerrainType))
            {
                ExchangeScore += ReplacementOnElementScore * Territory.LandLevel;
            }

            if (AITerritoryCommands.IsVulnerableAI(LandCreature))
            {
                ExchangeScore += VulnerableLandCreatureScore * Territory.LandLevel;
            }

            if (Replacement.TerritoryAbility != null)
            {
                ExchangeScore += TerritoryAbilityExchangeScore;
            }

            if (Replacement.GlobalAbilities.HasAnyAbility())
            {
                ExchangeScore += GlobalAbilityExchangeScore;
            }

            if (Replacement.HasActivationForRequirement(ActionPanelBattleBoostPhase.RequirementName))
            {
                ExchangeScore += BoostExchangeScore;
            }

            if (Replacement.HasActivationForRequirement(SorcererStreetMap.OnSummonedRequirementName))
            {
                ExchangeScore += EnchantedExchangeScore;
            }

            if (Array.IndexOf(Replacement.ArrayItemLimit, ItemCard.ItemTypes.Armor) < 0)
            {
                ExchangeScore += ArmorExchangeScore;
            }

            return ExchangeScore - Replacement.MagicCost / CostScoreDivisor;
        }
    }
}
