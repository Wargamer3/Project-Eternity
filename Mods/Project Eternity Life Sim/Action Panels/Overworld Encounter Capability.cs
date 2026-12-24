using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the encounter menu for a capability whose effect acts or opens its own panels when activated. One that can't be used now is grayed out, and its card
    /// starts with why.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterCapability : OverworldEncounterPanel
    {
        private readonly ActionPanelOverworldEncounter EncounterMenu;
        private readonly CharacterCapability Capability;
        private readonly ActionEffect MenuEffect;
        // Empty for a capability that can be used.
        private readonly string UnavailableReason;

        public ActionPanelOverworldEncounterCapability(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActionPanelOverworldEncounter EncounterMenu, CharacterCapability Capability, ActionEffect MenuEffect, string UnavailableReason)
            : base("OverworldEncounterCapability", Owner, MapManager, Panels, Encounter, Character)
        {
            this.EncounterMenu = EncounterMenu;
            this.Capability = Capability;
            this.MenuEffect = MenuEffect;
            this.UnavailableReason = UnavailableReason;
            IsEnabled = UnavailableReason.Length == 0;
        }

        /// <summary>
        /// The line leaves the panel list before its effect activates: a panel the effect opens may act at once and refresh the last panel of the list.
        /// </summary>
        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            MenuEffect.ActivateFromMenu(Capability);
            if (ListActionMenuChoice.HasMainPanel && ListActionMenuChoice.Last() == EncounterMenu)
            {
                EncounterMenu.OnSelect();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterMenu, Capability, MenuEffect,
                UnavailableReason);
        }

        // The capability's cost after discounts, its traits and its description, for the bottom of the turn menu.
        public EncounterChoiceCard CreateCard()
        {
            int ActionCost = Character.Combat.GetDiscountedActionCost(Capability);
            EncounterChoiceCard.Costs Cost = EncounterChoiceCard.Costs.Actions;
            if (Character.Combat.CostsReaction(Capability))
            {
                Cost = EncounterChoiceCard.Costs.Reaction;
            }
            else if (ActionCost == 0)
            {
                Cost = EncounterChoiceCard.Costs.Free;
            }

            CreatureAction.Kinds ActionKind = Character.Combat.GetActionKind(Capability);
            CreatureAction CardAction = new CreatureAction(Encounter.Fight, Character, ActionKind, CreatureAction.Scopes.Whole, Capability, null);
            string Description = ConditionRules.GetFlatCheckWarning(CardAction) + KnownSpellTriggers.GetWarning(Encounter.Fight, CardAction) + Capability.Description;
            if (UnavailableReason.Length > 0)
            {
                Description = UnavailableReason + " " + Description;
            }

            return new EncounterChoiceCard(Cost, ActionCost, string.Empty, string.Empty, EncounterChoiceCard.JoinTraits(Capability.ListTraits), Description);
        }

        public override string ToString()
        {
            if (Character.Combat.IsOfferedForFree(Capability))
            {
                return Capability.Name + " (free on one creature)";
            }

            int ActionCost = Character.Combat.GetDiscountedActionCost(Capability);
            if (ActionCost < Capability.ActionCost)
            {
                return Capability.Name + " (" + ActionCost + ")";
            }

            return Capability.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
