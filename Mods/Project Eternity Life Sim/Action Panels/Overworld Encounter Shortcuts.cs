using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses what the character has under its number keys in an action fight, which waits meanwhile: the key of a slot puts the highlighted line there.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterShortcuts : OverworldEncounterMenu
    {
        // The card stands above the slots.
        private const int CardLift = 40;

        private readonly ActionShortcutBar Shortcuts;

        public ActionPanelOverworldEncounterShortcuts(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, ActionShortcutBar Shortcuts)
            : base("OverworldEncounterShortcuts", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Shortcuts = Shortcuts;
        }

        public override void OnSelect()
        {
            ClearChoices();
            foreach (CharacterCapability OfferedCapability in Shortcuts.GetOfferedCapabilities())
            {
                ActionPanelOverworldEncounterShortcut Choice = new ActionPanelOverworldEncounterShortcut(Owner, MapManager, ListActionMenuChoice, Encounter, Character, OfferedCapability);
                AddDescribedChoice(Choice, Choice.CreateCard());
            }

            if (ActionMenuCursor >= ListNextChoice.Count)
            {
                ActionMenuCursor = 0;
            }

            KeepCursorReadable();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ActionInput Input = Owner.ReadActionInput(Keyboard.GetState());
            if (!Encounter.IsPausedForOrders())
            {
                RemoveFromPanelList(this);
            }
            else if (Input.OpensShortcuts || Owner.CancelPressed())
            {
                Encounter.ResumeFromOrders();
                RemoveFromPanelList(this);
            }
            else if (Input.UsesShortcut() && HasChoices())
            {
                PutHighlightedCapability(Input.Shortcut);
            }
            else
            {
                NavigateThroughShownChoices();
            }

            Owner.EndKeys();
        }

        // The key of the slot the line already has empties it.
        private void PutHighlightedCapability(int Slot)
        {
            CharacterCapability HighlightedCapability = Shortcuts.GetOfferedCapabilities()[ActionMenuCursor];
            if (Character.Shortcuts.GetSlot(HighlightedCapability) == Slot)
            {
                Character.Shortcuts.Clear(Slot);
            }
            else
            {
                Character.Shortcuts.Put(Slot, HighlightedCapability);
            }

            Shortcuts.Refresh();
            MapManager.sndConfirm.Play();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Shortcuts of " + Character.Name + "    Press 1 to 8 to put the highlighted line there, and again to take it off", new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "K or Escape goes on with the fight", new Vector2(40, 76), Color.LightGray);
            DrawShownChoices(g);
            ActionShortcutHud.Draw(g, Encounter, Character, Shortcuts);
            if (HasHighlightedCard())
            {
                Viewport Pane = g.GraphicsDevice.Viewport;
                Rectangle CardBounds = GetHighlightedCard().GetBounds(GetHighlightedName(), GetMenuRight(), Pane.Width, Pane.Height - CardLift);
                GetHighlightedCard().Draw(g, GetHighlightedName(), CardBounds);
            }
        }

        public override string ToString()
        {
            return "Shortcuts";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterShortcuts(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Shortcuts);
        }
    }

    // A line of the choice of shortcuts: the capability, and the key it already has.
    public sealed class ActionPanelOverworldEncounterShortcut : OverworldEncounterPanel
    {
        private readonly CharacterCapability OfferedCapability;

        public ActionPanelOverworldEncounterShortcut(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability OfferedCapability)
            : base("OverworldEncounterShortcut", Owner, MapManager, Panels, Encounter, Character)
        {
            this.OfferedCapability = OfferedCapability;
        }

        // How long it takes to be ready again, its traits and what it does.
        public EncounterChoiceCard CreateCard()
        {
            string Wait = "Ready again after " + ActionCapabilityUse.GetCooldownSeconds(OfferedCapability).ToString("0.#") + " s. ";
            string Traits = EncounterChoiceCard.JoinTraits(OfferedCapability.ListTraits);
            return new EncounterChoiceCard(EncounterChoiceCard.Costs.None, 0, string.Empty, string.Empty, Traits, Wait + OfferedCapability.Description);
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            int Slot = Character.Shortcuts.GetSlot(OfferedCapability);
            if (Slot < 0)
            {
                return OfferedCapability.Name;
            }

            return "[" + (Slot + 1) + "] " + OfferedCapability.Name;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterShortcut(Owner, MapManager, ListActionMenuChoice, Encounter, Character, OfferedCapability);
        }
    }
}
