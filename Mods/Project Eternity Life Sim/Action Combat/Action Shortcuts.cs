using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character has under its number keys in an action fight, by the key of each capability. Saved with the character.
    public sealed class ActionShortcuts
    {
        public const int SlotCount = 8;

        // Always as many as the slots, empty for an empty one.
        private readonly List<string> ListCapabilityKey;

        public ActionShortcuts()
        {
            ListCapabilityKey = new List<string>();
            for (int S = 0; S < SlotCount; S++)
            {
                ListCapabilityKey.Add(string.Empty);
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
            foreach (string CapabilityKey in ListCapabilityKey)
            {
                if (CapabilityKey.Length > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // The slot of the capability, or -1.
        public int GetSlot(CharacterCapability ShownCapability)
        {
            for (int S = 0; S < SlotCount; S++)
            {
                if (string.Equals(ListCapabilityKey[S], GetKey(ShownCapability), StringComparison.OrdinalIgnoreCase))
                {
                    return S;
                }
            }

            return -1;
        }

        // A capability has one slot: it leaves the one it had.
        public void Put(int Slot, CharacterCapability ShownCapability)
        {
            int PreviousSlot = GetSlot(ShownCapability);
            if (PreviousSlot >= 0)
            {
                ListCapabilityKey[PreviousSlot] = string.Empty;
            }

            ListCapabilityKey[Slot] = GetKey(ShownCapability);
        }

        public void Clear(int Slot)
        {
            ListCapabilityKey[Slot] = string.Empty;
        }

        // Fills the slots in the order given, for a character whose player never chose.
        public void Fill(List<CharacterCapability> ListCapability)
        {
            for (int C = 0; C < ListCapability.Count && C < SlotCount; C++)
            {
                ListCapabilityKey[C] = GetKey(ListCapability[C]);
            }
        }

        public void Write(BinaryWriter BW)
        {
            foreach (string CapabilityKey in ListCapabilityKey)
            {
                BW.Write(CapabilityKey);
            }
        }

        public void Read(BinaryReader BR)
        {
            for (int S = 0; S < SlotCount; S++)
            {
                ListCapabilityKey[S] = BR.ReadString();
            }
        }
    }
}
