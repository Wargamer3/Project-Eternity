using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureExchange : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "CreatureExchange";
        private const string EndCardText = "Return";
        private const double CameraPanSeconds = 20d / 60;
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

        private readonly TerrainSorcererStreet Territory;
        private readonly CreatureCard OutgoingCreature;
        private readonly CreatureCard AIReplacement;
        private SpellCamera ExchangeCamera;
        private Camera3D PreviousCamera;
        private double PanSeconds;
        private CreatureCard PlacedReplacement;

        public ActionPanelCreatureExchange(SorcererStreetMap Map)
            : base(PanelName, Map, CreatureCard.CreatureCardType, EndCardText)
        {
        }

        public ActionPanelCreatureExchange(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet Territory, CreatureCard AIReplacement)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, CreatureCard.CreatureCardType, EndCardText)
        {
            this.Territory = Territory;
            OutgoingCreature = Territory.DefendingCreature;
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
                && Map.ListSummonedCreature.Contains(Territory) && !Map.GetGlobalCreatureAbilities().DisableMoveAndExchange
                && !Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ExchangeLimit;
        }

        public override void OnSelect()
        {
            base.OnSelect();
            if (ExchangeCamera == null && Map.Camera3D != null)
            {
                PreviousCamera = Map.Camera3DOverride;
                Vector3 TerritoryCenter = Map.GetTerritoryCenter(Territory);
                ExchangeCamera = new SpellCamera(Map, new Vector3(TerritoryCenter.X, TerritoryCenter.Z, TerritoryCenter.Y), 0);
                PanSeconds = 0;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (PlacedReplacement != null)
            {
                if (!CreaturePlacementAnimation.IsPlaying(Map, Territory))
                {
                    FinishExchange();
                }

                return;
            }

            if (ExchangeCamera != null && PanSeconds < CameraPanSeconds)
            {
                PanSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                float PanProgress = MathHelper.Clamp((float)(PanSeconds / CameraPanSeconds), 0, 1);
                ExchangeCamera.LookAt(Vector3.Lerp(ExchangeCamera.StartTarget, ExchangeCamera.SpellTarget, PanProgress), 0);
            }

            base.DoUpdate(gameTime);
            if (!ActivePlayer.IsAIControlled() && AnimationPhase == AnimationPhases.CardSelection && InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                ReturnToTerritoryActions();
            }
        }

        protected override void ChooseCardForAI()
        {
            PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.IndexOf(AIReplacement);
            if (PlayerAICardToUseIndex < 0)
            {
                PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.Count;
            }
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            InsufficientGold = false;
            CreatureCard Replacement = ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(HandCard));
            if (Territory.DefendingCreature != OutgoingCreature || !CanExchange(Map, ActivePlayer, Territory))
            {
                return false;
            }

            return ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, Replacement, Territory, out InsufficientGold);
        }

        public override void OnCardSelected(Card CardSelected)
        {
            ChooseSacrifices(ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(CardSelected)), new List<Card>());
        }

        public override void OnEndCardSelected()
        {
            ReturnToTerritoryActions();
        }

        private void ReturnToTerritoryActions()
        {
            Map.Camera3DOverride = PreviousCamera;
            RemoveFromPanelList(this);
        }

        private bool CanReplace(CreatureCard Replacement)
        {
            return Territory.DefendingCreature == OutgoingCreature && CanExchange(Map, ActivePlayer, Territory) && ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, Replacement, Territory);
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
                if (!ActivePlayer.ListCardInHand.Contains(CardToSacrifice))
                {
                    return;
                }
            }

            if (ListSacrifice.Count < SacrificeCount)
            {
                List<Card> ListSacrificeChoice = new List<Card>();
                foreach (Card HandCard in ActivePlayer.ListCardInHand)
                {
                    if (HandCard != Replacement && !ListSacrifice.Contains(HandCard))
                    {
                        ListSacrificeChoice.Add(HandCard);
                    }
                }

                AddToPanelListAndSelect(new ActionPanelCreatureExchangeSacrifice(Map, ActivePlayer, this, Replacement, SacrificeCount, ListSacrificeChoice, ListSacrifice));
                return;
            }

            CreatureCard ReturnedCreature = OutgoingCreature.CopyForHand(Map.SorcererStreetParams);
            ActionPanelCreatureSummon.PayCreatureSummon(Map, ActivePlayer, Replacement, ListSacrifice, out CreatureCard SummonedCreature);
            Map.RemoveSummonedCreature(Territory);
            ActivePlayer.ListCardInHand.Add(ReturnedCreature);
            SummonedCreature.ClearEnchant();
            Map.PlaceSpellCreature(Territory, ActivePlayer, SummonedCreature, true);
            PlacedReplacement = SummonedCreature;
            CreaturePlacementAnimation.Start(Map, Territory, SummonedCreature);
        }

        private void FinishExchange()
        {
            Map.Camera3DOverride = PreviousCamera;
            if (Territory.DefendingCreature == PlacedReplacement && Territory.PlayerOwner == ActivePlayer && PlacedReplacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Immediate)
            {
                Map.Camera3DOverride = null;
                Map.ListActionMenuChoice.RemoveAllActionPanels();
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false, Territory));
            }
            else
            {
                RemoveFromPanelList(this);
                Map.PayTollAndEndPlayerPhase();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Creature Selection");
            if (PlacedReplacement == null && AnimationPhase == AnimationPhases.CardSelection && ActionMenuCursor < ActivePlayer.ListCardInHand.Count)
            {
                HandCardDisplay.DrawInfo(g, Map, ActivePlayer.ListCardInHand[ActionMenuCursor], ActivePlayer, ActivePlayer);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureExchange(Map);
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
            bool HasLandElement = AITerritoryCommands.HasLandElementAI(LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant), TerrainType);
            return !HasLandElement || Decision.IsVulnerableAI(Territory);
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

            if (Decision.IsVulnerableAI(Territory))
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
