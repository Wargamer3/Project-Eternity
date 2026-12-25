using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellInvasion
    {
        public Player Owner { get; }
        public CreatureCard Invader { get; }
        public TerrainSorcererStreet Source { get; }
        public TerrainSorcererStreet Destination { get; }
        public bool EndsPlayerPhase { get; }

        public SpellInvasion(Player Owner, CreatureCard Invader, TerrainSorcererStreet Source, TerrainSorcererStreet Destination, bool EndsPlayerPhase = false)
        {
            this.Owner = Owner;
            this.Invader = Invader;
            this.Source = Source;
            this.Destination = Destination;
            this.EndsPlayerPhase = EndsPlayerPhase;
        }

        public static long GetInvasionFromHandValue(SorcererStreetMap Map, SpellActivationContext SpellContext, int SpellCost)
        {
            Player InvadingPlayer = SpellContext.SpellUser;
            TerrainSorcererStreet Territory = SpellContext.Terrain;
            CreatureCard Invader = InvadingPlayer.GetCreatureInHand(InvadingPlayer.ListCardInHand.IndexOf(SpellContext.SelectedCard));
            Player Defender = Territory.PlayerOwner;
            AIBattleForecast Trial = new AIBattleForecast(Map, Territory, Map.ListPlayer.IndexOf(InvadingPlayer), Invader, SpellContext, SpellCost);
            List<Card> ListInvaderItem = Trial.GetItemChoices(InvadingPlayer, Invader);
            List<Card> ListDefenderItem = Trial.GetItemChoices(Defender, Territory.DefendingCreature);
            AIBattleForecast.ItemForecast Equipment = Trial.ChooseItem(ListInvaderItem, ListDefenderItem, true);
            if (Equipment.Captures * 100 < AIBattleForecast.ItemSampleCount * ActionPanelPayTollPhase.GetMinimumCapturePercent(InvadingPlayer))
            {
                return 0;
            }

            long EnemyLandValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            long CaptureValue = Territory.CalculateValue(1);
            long CreatureCost = SpellBoardValue.GetCardValueForAI(Invader);
            return (Equipment.Captures * CaptureValue + Equipment.DefenderLosesLand * EnemyLandValue - Equipment.InvaderLeavesBoard * CreatureCost) / AIBattleForecast.ItemSampleCount - Equipment.Cost;
        }

        public void ApplyOutcome(SorcererStreetMap Map)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            BattleCreatureInfo BattleInvader = Context.InvaderCreature;
            BattleCreatureInfo BattleDefender = Context.DefenderCreature;
            bool DefenderDisplaced = BattleDefender.DisplacedFromBattle;
            bool DefenderDefeated = BattleDefender.Creature.CurrentHP <= 0;
            if (Destination.DefendingCreature != null)
            {
                if (DefenderDisplaced)
                {
                    Map.RemoveSummonedCreature(Destination);
                }
                else if (DefenderDefeated)
                {
                    Map.KillCreature(Destination);
                }
            }

            CreatureCard SurvivingInvader = BattleInvader.Creature;
            bool InvaderStillAtSource = Source != null && Source.DefendingCreature == Invader;
            if (BattleInvader.DisplacedFromBattle)
            {
                if (InvaderStillAtSource)
                {
                    Map.RemoveSummonedCreature(Source);
                }
            }
            else if (SurvivingInvader.CurrentHP <= 0)
            {
                if (InvaderStillAtSource)
                {
                    Map.KillCreature(Source);
                }
                else if (Source == null)
                {
                    Map.RecordCreatureDeath(SurvivingInvader);
                }
            }
            else if (DefenderDefeated || DefenderDisplaced)
            {
                if (Source == null)
                {
                    Map.PlaceSpellCreature(Destination, Owner, SurvivingInvader, true);
                    CreaturePlacementAnimation.Start(Map, Destination, SurvivingInvader);
                    ActionPanelTerrainChange.ChangeMorphLandElement(Map, Destination, SurvivingInvader);
                }
                else
                {
                    Map.RemoveSummonedCreature(Source);
                    if (SurvivingInvader != Invader)
                    {
                        SurvivingInvader.ClearEnchant();
                        SurvivingInvader.IsFatigued = Invader.IsFatigued;
                    }
                    Map.PlaceSpellCreature(Destination, Owner, SurvivingInvader);
                    Map.ActivateCreatureMoved(Source, Destination);
                    CreaturePlacementAnimation.Start(Map, Destination, SurvivingInvader);
                    ActionPanelTerrainChange.ChangeMorphLandElement(Map, Destination, SurvivingInvader);
                }
            }
            else if (Source == null)
            {
                BattleCreatureRelocation.SendSurvivingInvaderToHand(BattleInvader);
            }

            BattleCreatureRelocation.RelocateDisplacedCreatures(Map);
            Map.UpdateTotalMagic();
        }
    }
}
