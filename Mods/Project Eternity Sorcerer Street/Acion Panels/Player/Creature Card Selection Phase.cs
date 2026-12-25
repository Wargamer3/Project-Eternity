using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureCardSelectionPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "CreatureCardSelection";
        private const string EndCardText = "End turn";
        private const int HighLandLevel = 3;
        private const int SharedElementScore = 5;
        private const int TerritoryAbilitySummonScore = 20;
        private const int GlobalAbilitySummonScore = 40;
        private const int BoostSummonScore = 10;
        private const int EnchantedSummonScore = 20;
        private const int ItemLimitSummonScore = -20;
        private static readonly int[] ArrayOffElementSummonPercent = new int[] { 0, 70, 60, 50, 40, 30, 20, 10, 0 };
        private static readonly int[] ArraySummonScoreThreshold = new int[] { 0, 40, 50, 60, 70, 80, 90, 100, 110 };

        public ActionPanelCreatureCardSelectionPhase(SorcererStreetMap Map)
            : base(PanelName, Map, CreatureCard.CreatureCardType, EndCardText)
        {
            DrawDrawInfo = true;
        }

        public ActionPanelCreatureCardSelectionPhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, CreatureCard.CreatureCardType, EndCardText)
        {
            DrawDrawInfo = true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            base.DoUpdate(gameTime);
            if (ActivePlayer.IsAIControlled())
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex, false));
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public static bool AllowsSummoning(SorcererStreetMap Map, TerrainSorcererStreet Territory)
        {
            return Territory.DefendingCreature == null && TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex]);
        }

        protected override void ChooseCardForAI()
        {
            TerrainSorcererStreet Territory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            PlayerAICardToUseIndex = GetBestSummonForAI(Map, ActivePlayer, Territory, out _);
        }

        public static int GetBestSummonForAI(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, out long BestClaimValue)
        {
            int NoSummonHandIndex = Owner.ListCardInHand.Count;
            BestClaimValue = 0;
            if (Territory.PlayerOwner != null)
            {
                return NoSummonHandIndex;
            }

            PlayerCharacterAIParameters Preferences = Owner.Inventory.Character.Character.PlayerCharacterAIParameter;
            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            bool KeepsOffElementCreature = Territory.LandLevel >= HighLandLevel || RandomHelper.Next(100) < ArrayOffElementSummonPercent[GetPreferenceIndex(Preferences.SummonElement)];
            int ChosenHandIndex = NoSummonHandIndex;
            int BestScore = 0;
            bool BestMatchesElement = false;
            for (int C = 0; C < Owner.ListCardInHand.Count; C++)
            {
                CreatureCard Creature = Owner.GetCreatureInHand(C);
                if (Creature == null)
                {
                    continue;
                }

                int Score = 0;
                if (ActionPanelCreatureSummon.CanSummonCreature(Map, Owner, Creature, Territory))
                {
                    Score = GetSummonScoreAI(Map, Owner, Territory, Creature, C, TerrainType, KeepsOffElementCreature, Preferences);
                }

                bool MatchesElement = ActionPanelPayTollPhase.IsSingleElement(TerrainType) && BattleTerrainBonuses.HasMatchingElement(Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), TerrainType);
                if (Score > BestScore || BestScore < 1 || (!BestMatchesElement && MatchesElement))
                {
                    BestScore = Score;
                    BestMatchesElement = MatchesElement;
                    ChosenHandIndex = C;
                }
            }

            if (BestScore < 1 || (BestScore <= ArraySummonScoreThreshold[GetPreferenceIndex(Preferences.CreatureSummonCost)] && Territory.LandLevel <= 1))
            {
                return NoSummonHandIndex;
            }

            BestClaimValue = GetSummonValue(Map, Owner, Territory, Owner.GetCreatureInHand(ChosenHandIndex), Preferences.GetGoldReserve(), out _);
            return ChosenHandIndex;
        }

        private static int GetSummonScoreAI(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, CreatureCard Creature, int HandIndex, string TerrainType, bool KeepsOffElementCreature,
            PlayerCharacterAIParameters Preferences)
        {
            CardAbilities Abilities = Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            int Score = 2 * Creature.MaxHP + BattleTerrainBonuses.GetLandBonus(Abilities, TerrainType, Territory.LandLevel) + GetAbilityScoreAI(Map, Owner, Territory, Creature);
            for (int C = 0; C < Owner.ListCardInHand.Count; C++)
            {
                CreatureCard OtherCreature = Owner.GetCreatureInHand(C);
                if (C != HandIndex && OtherCreature != null && SharesElement(Abilities, OtherCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None)))
                {
                    Score += SharedElementScore;
                }
            }

            if (Preferences.SummonElement > 1)
            {
                Score = ApplySummonElementPreferenceAI(Score, Abilities, TerrainType, Territory.LandLevel, KeepsOffElementCreature);
            }

            int SummonCost = Owner.GetFinalCardCost(Creature, Map);
            if (Owner.Gold - SummonCost > Preferences.GetGoldReserve() && Score > 0)
            {
                return Score + (100 - SummonCost) / 10;
            }

            if (Score < 1 || Territory.LandLevel < HighLandLevel)
            {
                return 0;
            }

            return Score;
        }

        private static int GetAbilityScoreAI(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, CreatureCard Creature)
        {
            AIEffectPreview SummonPreview = new AIEffectPreview(new AIExpectedCreatureState(Territory, Owner, Creature));
            SummonPreview.PreviewCardEffects(Map.SorcererStreetParams, Creature);
            int Score = SummonPreview.ExpectedCreatureState.SummonScore;
            if (Creature.TerritoryAbility != null)
            {
                Score += TerritoryAbilitySummonScore;
            }

            if (Creature.GlobalAbilities.HasAnyAbility())
            {
                Score += GlobalAbilitySummonScore;
            }

            if (Creature.HasActivationForRequirement(ActionPanelBattleBoostPhase.RequirementName))
            {
                Score += BoostSummonScore;
            }

            if (Creature.HasActivationForRequirement(SorcererStreetMap.OnSummonedRequirementName))
            {
                Score += EnchantedSummonScore;
            }

            if (Array.IndexOf(Creature.ArrayItemLimit, ItemCard.ItemTypes.Armor) >= 0)
            {
                Score += ItemLimitSummonScore;
            }

            if (Array.IndexOf(Creature.ArrayItemLimit, ItemCard.ItemTypes.Tools) >= 0)
            {
                Score += ItemLimitSummonScore;
            }

            return Score;
        }

        private static int ApplySummonElementPreferenceAI(int Score, CardAbilities Abilities, string TerrainType, int LandLevel, bool KeepsOffElementCreature)
        {
            bool IsNeutralCreature = Abilities.ArrayElementAffinity.Length == 1 && Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Neutral;
            int MatchScore = (LandLevel + 2) * 10;
            int OffElementScore = Score;
            if (!KeepsOffElementCreature)
            {
                OffElementScore = 0;
            }

            if (ActionPanelPayTollPhase.IsSingleElement(TerrainType))
            {
                if (BattleTerrainBonuses.HasMatchingElement(Abilities, TerrainType))
                {
                    return Score + MatchScore;
                }

                return OffElementScore;
            }

            switch (TerrainType)
            {
                case TerrainSorcererStreet.NeutralElement:
                    return OffElementScore;

                case TerrainSorcererStreet.MultiElement:
                    if (IsNeutralCreature)
                    {
                        return OffElementScore;
                    }

                    return Score + MatchScore / 2;

                case TerrainSorcererStreet.MorphElement:
                    if (IsNeutralCreature)
                    {
                        return Score + MatchScore;
                    }

                    return OffElementScore;

                default:
                    return Score;
            }
        }

        private static bool SharesElement(CardAbilities Abilities, CardAbilities OtherAbilities)
        {
            foreach (CreatureCard.ElementalAffinity ActiveElement in Abilities.ArrayElementAffinity)
            {
                if (ActiveElement != CreatureCard.ElementalAffinity.Neutral && Array.IndexOf(OtherAbilities.ArrayElementAffinity, ActiveElement) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetPreferenceIndex(byte Preference)
        {
            return Math.Clamp(Convert.ToInt32(Preference), 1, 9) - 1;
        }

        public static long GetSummonValue(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, CreatureCard Creature, int GoldReserve, out int SummonPrice)
        {
            SummonPrice = 0;
            if (!ActionPanelCreatureSummon.CanSummonCreature(Map, Owner, Creature, Territory))
            {
                return 0;
            }

            SummonPrice = Owner.GetFinalCardCost(Creature, Map);
            if (Owner.Gold - SummonPrice < GoldReserve)
            {
                return 0;
            }

            AISummonPayment Payment = new AISummonPayment(Map, Owner, Creature);
            CreatureCard SummonedCreature = Payment.SummonedCreature;
            int LandValue = Territory.CalculateValue(1);
            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            CardAbilities Abilities = SummonedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            int LandHP = BattleTerrainBonuses.GetLandBonus(Abilities, TerrainType, Territory.LandLevel);
            int Defense = Math.Clamp(2 * (SummonedCreature.CurrentHP + LandHP) + SummonedCreature.CurrentST, 0, 200);
            long ClaimValue = Convert.ToInt64(LandValue) * (100 + Defense) / 300 - SummonPrice;
            foreach (Card CardToSacrifice in Payment.ListSacrifice)
            {
                ClaimValue -= CardToSacrifice.MagicCost;
            }
            return ClaimValue;
        }

        public override void OnEndCardSelected()
        {
            Map.EndPlayerPhase();
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureCardSelectionPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);

            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Creature Selection");
            MenuHelper.DrawUpArrow(g);
            MenuHelper.DrawDownArrow(g);
        }
    }
}
