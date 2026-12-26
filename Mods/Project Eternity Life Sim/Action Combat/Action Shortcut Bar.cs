using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shortcuts of a character in the fight it is in: the capability of each slot, and whether it can be used now.
    public sealed class ActionShortcutBar
    {
        private const string AttackTraitName = "Attack";
        private const string MentalTraitName = "Mental";
        // The actions every creature has that make sense without a turn: those against a foe, except the ones a dodge or a blow already does.
        private static readonly HashSet<string> SetLeftOutEffectName = new HashSet<string> { "Encounter Escape", "Encounter Barrier Strike" };

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;
        // The capability of each slot, null for an empty one.
        private readonly List<CharacterCapability> ListSlotCapability;
        private readonly List<bool> ListIsUsable;
        // The slot looked at this frame: one at a time, as the rules take a moment to say whether each can be used.
        private int CheckedSlot;

        public ActionShortcutBar(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            this.Encounter = Encounter;
            this.Character = Character;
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
                Character.Shortcuts.Fill(GetDefaultOrder(ListOfferedCapability));
            }

            Refresh();
        }

        // What can be put in a slot: what is the character's own, then what it carries, as a potion, and the actions against a foe every creature has.
        public List<CharacterCapability> GetOfferedCapabilities()
        {
            List<CharacterCapability> ListOfferedCapability = new List<CharacterCapability>(Character.GetEncounterCapabilities());
            foreach (CharacterCapability KnownCapability in Encounter.GetCapabilitiesInEncounter(Character))
            {
                bool IsOffered = KnownCapability.SourceItem != null || IsSharedShortcut(KnownCapability);
                if (IsOffered && !Contains(ListOfferedCapability, KnownCapability))
                {
                    ListOfferedCapability.Add(KnownCapability);
                }
            }

            return ListOfferedCapability;
        }

        private static bool Contains(List<CharacterCapability> ListCapability, CharacterCapability KnownCapability)
        {
            foreach (CharacterCapability ListedCapability in ListCapability)
            {
                if (ActionShortcuts.GetKey(ListedCapability) == ActionShortcuts.GetKey(KnownCapability))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSharedShortcut(CharacterCapability SharedCapability)
        {
            foreach (ActionEffect SharedEffect in SharedCapability.ListActionEffect)
            {
                if (SetLeftOutEffectName.Contains(SharedEffect.EffectTypeName))
                {
                    return false;
                }
            }

            return SaveEffect.HasTraitName(SharedCapability.ListTraitsRelativePath, AttackTraitName) || SaveEffect.HasTraitName(SharedCapability.ListTraitsRelativePath, MentalTraitName);
        }

        // What hurts a foe comes first, then what helps an ally, then the rest, the spells of the highest ranks before the others.
        private List<CharacterCapability> GetDefaultOrder(List<CharacterCapability> ListOfferedCapability)
        {
            List<CharacterCapability> ListHarmful = new List<CharacterCapability>();
            List<CharacterCapability> ListHelpful = new List<CharacterCapability>();
            List<CharacterCapability> ListOther = new List<CharacterCapability>();
            foreach (CharacterCapability OfferedCapability in ListOfferedCapability)
            {
                if (IsHarmful(OfferedCapability))
                {
                    ListHarmful.Add(OfferedCapability);
                }
                else if (ActionAim.GetHelpedAlly(Encounter, Character, OfferedCapability) != null)
                {
                    ListHelpful.Add(OfferedCapability);
                }
                else
                {
                    int Place = 0;
                    while (Place < ListOther.Count && GetSpellRank(ListOther[Place]) >= GetSpellRank(OfferedCapability))
                    {
                        Place++;
                    }

                    ListOther.Insert(Place, OfferedCapability);
                }
            }

            ListHarmful.AddRange(ListHelpful);
            ListHarmful.AddRange(ListOther);
            return ListHarmful;
        }

        private int GetSpellRank(CharacterCapability OfferedCapability)
        {
            Spell OfferedSpell = ActionAim.GetSpell(Character, OfferedCapability);
            if (OfferedSpell == null)
            {
                return 0;
            }

            return OfferedSpell.Rank;
        }

        // A spell that hurts or that its target defends against, however far the foes are now, or what would hurt the nearest one.
        private bool IsHarmful(CharacterCapability OfferedCapability)
        {
            if (ActionAim.IsHarmfulSpell(Character, OfferedCapability) || ActionAim.IsDamagingSpell(Character, OfferedCapability))
            {
                return true;
            }

            PlayerCharacter NearestFoe = Encounter.Fight.NearestHostile(Character);
            return NearestFoe != null && ActionAim.GetWorth(Character, OfferedCapability, NearestFoe) > ActionAim.AimedWorth;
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
