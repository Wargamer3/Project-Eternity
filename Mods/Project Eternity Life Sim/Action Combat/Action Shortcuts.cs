using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character has under its number keys in an action fight, or on the wheel of its turn, by the key of each choice. Saved with the character.
    public sealed class ActionShortcuts
    {
        public const int SlotCount = 8;

        // Always as many as the slots, empty for an empty one.
        private readonly List<string> ListSlotKey;

        public ActionShortcuts()
        {
            ListSlotKey = new List<string>();
            for (int S = 0; S < SlotCount; S++)
            {
                ListSlotKey.Add(string.Empty);
            }
        }

        // What tells a capability from the others of its user. Many items share one, as the scrolls do: each then goes by its own name too.
        public static string GetKey(CharacterCapability KnownCapability)
        {
            if (KnownCapability.SourceItem == null)
            {
                return KnownCapability.RelativePath;
            }

            return KnownCapability.RelativePath + "|" + KnownCapability.Name;
        }

        // True until something is put in a slot.
        public bool IsEmpty()
        {
            foreach (string SlotKey in ListSlotKey)
            {
                if (SlotKey.Length > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Empty for an empty slot.
        public string GetKeyAt(int Slot)
        {
            return ListSlotKey[Slot];
        }

        // The slot of the capability, or -1.
        public int GetSlot(CharacterCapability ShownCapability)
        {
            return GetSlot(GetKey(ShownCapability));
        }

        public int GetSlot(string Key)
        {
            for (int S = 0; S < SlotCount; S++)
            {
                if (string.Equals(ListSlotKey[S], Key, StringComparison.OrdinalIgnoreCase))
                {
                    return S;
                }
            }

            return -1;
        }

        public void Put(int Slot, CharacterCapability ShownCapability)
        {
            Put(Slot, GetKey(ShownCapability));
        }

        // Each choice has one slot: it leaves the one it had.
        public void Put(int Slot, string Key)
        {
            int PreviousSlot = GetSlot(Key);
            if (PreviousSlot >= 0)
            {
                ListSlotKey[PreviousSlot] = string.Empty;
            }

            ListSlotKey[Slot] = Key;
        }

        public void Clear(int Slot)
        {
            ListSlotKey[Slot] = string.Empty;
        }

        // Fills the slots in the order given, for a character whose player never chose.
        public void Fill(List<CharacterCapability> ListCapability)
        {
            for (int C = 0; C < ListCapability.Count && C < SlotCount; C++)
            {
                ListSlotKey[C] = GetKey(ListCapability[C]);
            }
        }

        public void Write(BinaryWriter BW)
        {
            foreach (string SlotKey in ListSlotKey)
            {
                BW.Write(SlotKey);
            }
        }

        public void Read(BinaryReader BR)
        {
            for (int S = 0; S < SlotCount; S++)
            {
                ListSlotKey[S] = BR.ReadString();
            }
        }
    }
}
