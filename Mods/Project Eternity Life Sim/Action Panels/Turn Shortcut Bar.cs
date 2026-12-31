using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shortcuts of a character in its turn. Each stands for a line of the turn menu, and keeps its slot while the menu doesn't list that line.
    public sealed class TurnShortcutBar
    {
        public const string StrikeKey = "Strike";
        public const string StrideKey = "Stride";
        public const string RaiseShieldKey = "RaiseShield";
        // Between the kind of a key and the name that tells it from the others of that kind.
        private const char NameSeparator = '|';
        private const int StrikeSlot = 0;
        private const int RaiseShieldSlot = 6;
        private const int StrideSlot = 4;

        // The slots in the order they are filled for a player who never chose: those nearest to the top first.
        private static readonly int[] ArrayFillOrder = new int[] { 1, 7, 2, 6, 3, 5 };

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;
        // The lines of the turn menu as it is now, in its order.
        private readonly List<TurnShortcut> ListMenuShortcut;

        public TurnShortcutBar(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            this.Encounter = Encounter;
            this.Character = Character;
            ListMenuShortcut = new List<TurnShortcut>();
        }

        // The basic Strike keeps its key whatever weapon makes it. The others go by their name.
        public static string GetStrikeKey(PlayerCharacter Character, EncounterStrikeVariant StrikeVariant)
        {
            StrikeChoice Choice = StrikeVariant.Choice;
            bool HasChoice = Choice.ThrowsWeapon || Choice.FiresAllBarrels || Choice.UseLethalDamage || Choice.DamageType.Length > 0;
            if (StrikeVariant.Source == EncounterStrikeVariant.StrikeSources.Basic && !HasChoice)
            {
                return StrikeKey;
            }

            return StrikeKey + NameSeparator + StrikeVariant.GetName(Character);
        }

        public void ClearMenu()
        {
            ListMenuShortcut.Clear();
        }

        // Only the first line of a key counts: a capability can have a line for each of its effects.
        public void AddMenuLine(string Key, ActionPanel MenuLine, EncounterChoiceCard Card)
        {
            if (GetShortcut(ListMenuShortcut, Key) == null)
            {
                ListMenuShortcut.Add(new TurnShortcut(Key, MenuLine.ToString(), Card, MenuLine));
            }
        }

        private static TurnShortcut GetShortcut(List<TurnShortcut> ListShortcut, string Key)
        {
            foreach (TurnShortcut ListedShortcut in ListShortcut)
            {
                if (string.Equals(ListedShortcut.Key, Key, StringComparison.OrdinalIgnoreCase))
                {
                    return ListedShortcut;
                }
            }

            return null;
        }

        // What can be put in a slot: the lines of the turn menu, then what the character knows and can't use now.
        public List<TurnShortcut> GetOfferedShortcuts()
        {
            List<TurnShortcut> ListOffered = new List<TurnShortcut>(ListMenuShortcut);
            AddBasicAction(ListOffered, StrikeKey, "Strike");
            AddBasicAction(ListOffered, StrideKey, "Stride");
            if (Character.Combat.HasShield)
            {
                AddBasicAction(ListOffered, RaiseShieldKey, "Raise Shield");
            }

            foreach (CharacterCapability OwnCapability in Character.GetEncounterCapabilities())
            {
                AddUnusableCapability(ListOffered, OwnCapability);
            }

            foreach (CharacterCapability SharedCapability in Encounter.GetCapabilitiesInEncounter(Character))
            {
                AddUnusableCapability(ListOffered, SharedCapability);
            }

            return ListOffered;
        }

        private string GetUnusableReason(int ActionCost)
        {
            if (ActionCost > Character.Combat.ActionsLeft)
            {
                return "You don't have enough actions left. ";
            }

            return "You can't use it now. ";
        }

        private void AddBasicAction(List<TurnShortcut> ListOffered, string Key, string Name)
        {
            if (GetShortcut(ListOffered, Key) == null)
            {
                EncounterChoiceCard BasicCard = EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, GetUnusableReason(1));
                ListOffered.Add(new TurnShortcut(Key, Name, BasicCard, null));
            }
        }

        private void AddUnusableCapability(List<TurnShortcut> ListOffered, CharacterCapability KnownCapability)
        {
            if (KnownCapability == null)
            {
                return;
            }

            string Key = ActionShortcuts.GetKey(KnownCapability);
            if (GetShortcut(ListOffered, Key) != null)
            {
                return;
            }

            int ActionCost = Character.Combat.GetDiscountedActionCost(KnownCapability);
            EncounterChoiceCard.Costs Cost = EncounterChoiceCard.Costs.Actions;
            if (Character.Combat.CostsReaction(KnownCapability))
            {
                Cost = EncounterChoiceCard.Costs.Reaction;
            }
            else if (ActionCost == 0)
            {
                Cost = EncounterChoiceCard.Costs.Free;
            }

            EncounterChoiceCard CapabilityCard = new EncounterChoiceCard(Cost, ActionCost, string.Empty, string.Empty, EncounterChoiceCard.JoinTraits(KnownCapability.ListTraits),
                GetUnusableReason(ActionCost) + KnownCapability.Description);
            ListOffered.Add(new TurnShortcut(Key, KnownCapability.Name, CapabilityCard, null));
        }

        // What each slot holds, null for an empty one.
        public List<TurnShortcut> GetSlots()
        {
            if (Character.TurnShortcuts.IsEmpty())
            {
                FillSlots();
            }

            List<TurnShortcut> ListOffered = GetOfferedShortcuts();
            List<TurnShortcut> ListSlot = new List<TurnShortcut>();
            for (int S = 0; S < ActionShortcuts.SlotCount; S++)
            {
                string Key = Character.TurnShortcuts.GetKeyAt(S);
                TurnShortcut SlotShortcut = GetShortcut(ListOffered, Key);
                if (SlotShortcut == null && Key.Length > 0)
                {
                    SlotShortcut = CreateMissingShortcut(Key);
                }

                ListSlot.Add(SlotShortcut);
            }

            return ListSlot;
        }

        // Something the character doesn't have anymore, as a scroll it used: its key still says how it was called.
        private static TurnShortcut CreateMissingShortcut(string Key)
        {
            string Name = Key.Substring(Key.LastIndexOfAny(new char[] { NameSeparator, '/', '\\' }) + 1);
            return new TurnShortcut(Key, Name, EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.None, 0, "You don't have it now."), null);
        }

        // Strike at the top, Stride at the bottom, the shield on the left, and the rest around them.
        private void FillSlots()
        {
            ActionShortcuts Slots = Character.TurnShortcuts;
            Slots.Put(StrikeSlot, StrikeKey);
            Slots.Put(StrideSlot, StrideKey);
            if (Character.Combat.HasShield)
            {
                Slots.Put(RaiseShieldSlot, RaiseShieldKey);
            }

            ShortcutChoices Choices = new ShortcutChoices(Encounter, Character);
            List<CharacterCapability> ListCapability = Choices.GetDefaultOrder(Choices.GetOfferedCapabilities());
            int NextCapability = 0;
            foreach (int FreeSlot in ArrayFillOrder)
            {
                if (Slots.GetKeyAt(FreeSlot).Length == 0 && NextCapability < ListCapability.Count)
                {
                    Slots.Put(FreeSlot, ActionShortcuts.GetKey(ListCapability[NextCapability]));
                    NextCapability++;
                }
            }
        }
    }
}
