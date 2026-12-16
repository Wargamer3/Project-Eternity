using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureCardSelectionPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "CreatureCardSelection";
        private const string EndCardText = "End turn";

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
            if (!ActivePlayer.IsPlayerControlled)
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex));
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AllowTerrainCommands));
            }
        }

        protected override void ChooseCardForAI()
        {
            TerrainSorcererStreet Territory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            PlayerAICardToUseIndex = GetBestSummonForAI(Map, ActivePlayer, Territory, out _);
        }

        public static int GetBestSummonForAI(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, out long BestClaimValue)
        {
            int BestHandIndex = Owner.ListCardInHand.Count;
            BestClaimValue = 0;
            if (Territory.PlayerOwner != null)
            {
                return BestHandIndex;
            }

            int GoldReserve = Owner.Inventory.Character.Character.PlayerCharacterAIParameter.GetGoldReserve();
            int BestSummonPrice = 0;
            for (int C = 0; C < Owner.ListCardInHand.Count; C++)
            {
                CreatureCard Creature = Owner.GetCreatureInHand(C);
                if (Creature == null)
                {
                    continue;
                }

                long ClaimValue = GetSummonValue(Map, Owner, Territory, Creature, GoldReserve, out int SummonPrice);
                if (ClaimValue > BestClaimValue || (ClaimValue > 0 && ClaimValue == BestClaimValue && SummonPrice < BestSummonPrice))
                {
                    BestClaimValue = ClaimValue;
                    BestSummonPrice = SummonPrice;
                    BestHandIndex = C;
                }
            }
            return BestHandIndex;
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

            int LandValue = Territory.CalculateValue(1);
            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            CardAbilities Abilities = Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            int LandHP = BattleTerrainBonuses.GetLandBonus(Abilities, TerrainType, Territory.LandLevel);
            int Defense = Math.Clamp(2 * (Creature.CurrentHP + LandHP) + Creature.CurrentST, 0, 200);
            // A stronger defender keeps more of the land's value.
            long ClaimValue = Convert.ToInt64(LandValue) * (100 + Defense) / 300 - SummonPrice;
            int SacrificeCount = ActionPanelCreatureSummon.GetSummonDiscardCount(Map, Creature);

            foreach (Card CardToSacrifice in ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(Owner, Creature, SacrificeCount))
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
