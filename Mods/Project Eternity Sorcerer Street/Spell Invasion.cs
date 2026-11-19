using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell that sends a creature from one land to invade another, and whether that ends the player's phase.</summary>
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
            BattleForecast Trial = new BattleForecast(Map, Territory, Map.ListPlayer.IndexOf(InvadingPlayer), Invader, SpellContext, SpellCost);
            List<Card> ListInvaderItem = Trial.GetItemChoices(InvadingPlayer, Invader);
            List<Card> ListDefenderItem = Trial.GetItemChoices(Defender, Territory.DefendingCreature);
            BattleForecast.ItemForecast Equipment = Trial.ChooseItem(ListInvaderItem, ListDefenderItem, true);
            if (Equipment.Captures * 100 < BattleForecast.ItemSampleCount * ActionPanelPayTollPhase.GetMinimumCapturePercent(InvadingPlayer))
            {
                return 0;
            }

            long EnemyLandValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            long CaptureValue = Territory.CalculateValue(1);
            long CreatureCost = SpellBoardValue.GetCardValueForAI(Invader);
            return (Equipment.Captures * CaptureValue + Equipment.DefenderLosesLand * EnemyLandValue - Equipment.InvaderLeavesBoard * CreatureCost) / BattleForecast.ItemSampleCount - Equipment.Cost;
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
                    ActionPanelBattleDefenderDefeatedPhase.KillCreature(Map, Destination);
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
                    ActionPanelBattleDefenderDefeatedPhase.KillCreature(Map, Source);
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
                }
                else
                {
                    Map.RemoveSummonedCreature(Source);
                    if (SurvivingInvader != Invader)
                    {
                        SurvivingInvader.ClearEnchant();
                    }
                    Map.PlaceSpellCreature(Destination, Owner, SurvivingInvader);
                    EnchantHelper.OnCreatureMoved(Map, Source, Destination);
                }
            }
            Map.ResolveBattleDisplacements();
            Map.UpdateTotalMagic();
        }
    }


    /// <summary>The panel that starts that invasion and hands off to the battle.</summary>
    public sealed class ActionPanelSpellInvasion : ActionPanelSorcererStreet
    {
        private readonly SpellInvasion Invasion;

        public ActionPanelSpellInvasion(SorcererStreetMap Map, SpellInvasion Invasion)
            : base("Spell Invasion", Map, false)
        {
            this.Invasion = Invasion;
        }
        public override void OnSelect()
        {
        }
        public override void DoUpdate(GameTime gameTime)
        {
            Map.BeginSpellInvasion(Invasion);
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleStartPhase(Map, Map.ListPlayer.IndexOf(Invasion.Owner), Invasion.Invader));
        }
        public override void Draw(CustomSpriteBatch g)
        {
        }
        public override void DoRead(ByteReader BR)
        {
            throw new NotSupportedException("Spell invasions are local-only.");
        }
        public override void DoWrite(ByteWriter BW)
        {
            throw new NotSupportedException("Spell invasions are local-only.");
        }
        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellInvasion(Map, Invasion);
        }
    }
}
