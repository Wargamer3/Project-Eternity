using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One way to cast a spell that can be cast several ways: an option it offers, such as a damage type, or a number of actions for a spell cast from an item.
    /// Selecting the line casts the spell that way.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellCastChoice : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell ChosenSpell;
        // The actions the spell is cast with, and the actions its user pays, fewer for a cast made quicker.
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        // Tells an innate cast from the same spell cast another way. Empty when there is only one way.
        private readonly string WayText;

        public ActionPanelOverworldEncounterSpellCastChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell ChosenSpell, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellCastChoice", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ChosenSpell = ChosenSpell;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            WayText = string.Empty;
            if (ChosenSpell.GetCastKind() == CastKinds.Innate && ChosenSpell.CreateForEachWay().Count > 1)
            {
                WayText = "innate, rank " + ChosenSpell.GetCastRank() + ", ";
            }
        }

        // The chosen cast goes on to its target, or to the place of its barrier.
        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (ChosenSpell.NeedsPlacement())
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellBarrier(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ChosenSpell, ActionCost));
                return;
            }

            AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ChosenSpell,
                ActionsSpent, ActionCost));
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
            return new ActionPanelOverworldEncounterSpellCastChoice(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ChosenSpell, ActionsSpent, ActionCost);
        }

        public override string ToString()
        {
            string Way = WayText;
            if (ChosenSpell.SpendsSpellSlotWithItem)
            {
                Way = "1 charge and a spell slot, ";
            }

            if (ChosenSpell.Amped)
            {
                Way = "amped, 1 Focus Point, " + Way;
            }

            // A duplicate shows its own name.
            string ShownName = Capability.Name;
            if (ChosenSpell.Part != null)
            {
                ShownName = ChosenSpell.CastSpell.Name;
            }

            if (ChosenSpell.Choice.Length == 0)
            {
                return ShownName + " (" + Way + ActionCost + ")";
            }

            return ShownName + " (" + CastChoiceText.GetShownOption(ChosenSpell.Choice) + ", " + Way + ActionCost + ")";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
