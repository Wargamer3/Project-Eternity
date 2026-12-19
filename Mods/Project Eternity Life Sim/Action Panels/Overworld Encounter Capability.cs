using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the encounter menu for a capability whose effect acts or opens its own panels when activated.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterCapability : OverworldEncounterPanel
    {
        private readonly ActionPanelOverworldEncounter EncounterMenu;
        private readonly CharacterCapability Capability;
        private readonly ActionEffect MenuEffect;

        public ActionPanelOverworldEncounterCapability(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActionPanelOverworldEncounter EncounterMenu, CharacterCapability Capability, ActionEffect MenuEffect)
            : base("OverworldEncounterCapability", Owner, MapManager, Panels, Encounter, Character)
        {
            this.EncounterMenu = EncounterMenu;
            this.Capability = Capability;
            this.MenuEffect = MenuEffect;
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
            return new ActionPanelOverworldEncounterCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterMenu, Capability, MenuEffect);
        }

        // The capability's cost after discounts, its traits and its description, for the bottom of the turn menu.
        public EncounterChoiceCard CreateCard()
        {
            int ActionCost = Character.Combat.GetDiscountedActionCost(Capability);
            EncounterChoiceCard.Costs Cost = EncounterChoiceCard.Costs.Actions;
            if (ActionCost == 0)
            {
                Cost = EncounterChoiceCard.Costs.Free;
            }

            return new EncounterChoiceCard(Cost, ActionCost, string.Empty, string.Empty, EncounterChoiceCard.JoinTraits(Capability.ListTraits), Capability.Description);
        }

        public override string ToString()
        {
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
