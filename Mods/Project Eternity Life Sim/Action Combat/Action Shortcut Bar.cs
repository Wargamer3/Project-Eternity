using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shortcuts of a character in the fight it is in: the capability of each slot, and whether it can be used now.
    public sealed class ActionShortcutBar
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;
        private readonly ShortcutChoices Choices;
        // The capability of each slot, null for an empty one.
        private readonly List<CharacterCapability> ListSlotCapability;
        private readonly List<bool> ListIsUsable;
        // The slot looked at this frame: one at a time, as the rules take a moment to say whether each can be used.
        private int CheckedSlot;

        public ActionShortcutBar(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            this.Encounter = Encounter;
            this.Character = Character;
            Choices = new ShortcutChoices(Encounter, Character);
            ListSlotCapability = new List<CharacterCapability>();
            ListIsUsable = new List<bool>();
            for (int S = 0; S < ActionShortcuts.SlotCount; S++)
            {
                ListSlotCapability.Add(null);
                ListIsUsable.Add(true);
            }

            List<CharacterCapability> ListOfferedCapability = GetOfferedCapabilities();
            if (Character.Shortcuts.IsEmpty())
            {
                Character.Shortcuts.Fill(Choices.GetDefaultOrder(ListOfferedCapability));
            }

            Refresh();
        }

        public List<CharacterCapability> GetOfferedCapabilities()
        {
            return Choices.GetOfferedCapabilities();
        }

        // Reads the slots again, as after its player changed them.
        public void Refresh()
        {
            for (int S = 0; S < ActionShortcuts.SlotCount; S++)
            {
                ListSlotCapability[S] = null;
            }

            foreach (CharacterCapability OfferedCapability in GetOfferedCapabilities())
            {
                int Slot = Character.Shortcuts.GetSlot(OfferedCapability);
                if (Slot >= 0)
                {
                    ListSlotCapability[Slot] = OfferedCapability;
                }
            }
        }

        public bool HasCapability(int Slot)
        {
            return ListSlotCapability[Slot] != null;
        }

        public CharacterCapability GetCapability(int Slot)
        {
            return ListSlotCapability[Slot];
        }

        // Without the time it still has to wait: the bar shows that apart.
        public bool IsUsable(int Slot)
        {
            return ListIsUsable[Slot];
        }

        public void Update()
        {
            CheckedSlot = (CheckedSlot + 1) % ActionShortcuts.SlotCount;
            ActionFighter Fighter = Encounter.Action.GetFighter(Character);
            CharacterCapability CheckedCapability = ListSlotCapability[CheckedSlot];
            if (CheckedCapability != null && CheckedCapability.SourceItem != null && !Character.Inventory.CarriesItem(CheckedCapability.SourceItem))
            {
                // The last one was used up.
                Refresh();
                return;
            }

            if (CheckedCapability != null && Fighter.CanPerform() && Fighter.Cooldowns.IsReady(ActionShortcuts.GetKey(CheckedCapability)))
            {
                ListIsUsable[CheckedSlot] = ActionCapabilityUse.IsUsable(Encounter, Character, CheckedCapability);
            }
        }

        // WantedFoe: the foe the character faces, null without one. AimYaw: which way its player points, for a spell that takes it somewhere.
        public void Use(int Slot, PlayerCharacter WantedFoe, float AimYaw)
        {
            CharacterCapability UsedCapability = ListSlotCapability[Slot];
            ActionFighter Fighter = Encounter.Action.GetFighter(Character);
            if (UsedCapability == null || !Fighter.CanPerform())
            {
                return;
            }

            if (!Fighter.Cooldowns.IsReady(ActionShortcuts.GetKey(UsedCapability)))
            {
                Fighter.Notify(UsedCapability.Name + " isn't ready yet.");
            }
            else if (!ActionCapabilityUse.Use(Encounter, Character, UsedCapability, WantedFoe, AimYaw))
            {
                Fighter.Notify(Encounter.Fight.LastResult);
            }
        }
    }
}
