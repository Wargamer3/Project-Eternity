using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How the save file writes each part of the game it keeps (CSaveData's dng_status, stock_item, georama, elem_data, game flags): items
    /// and attachments by their path, a SynthSphere with its values, weapons with their growth and attachments, the pack, the weapon stocks, the storage, each dungeon's
    /// record and drawn limited zones, and each town's georama. Readers fill the game's own objects in place.
    /// </summary>
    public static class BrightSkySaveData
    {
        private const int NoLayout = -1;

        public static void WriteItem(BinaryWriter BW, OwnedItem Copy)
        {
            BW.Write(Copy != null);
            if (Copy != null)
            {
                BW.Write(Copy.Definition.RelativePath);
                BW.Write(Copy.Volume);
            }
        }

        /// <summary>
        /// The copy of the item the path names, the game's own definition when it has one; null for an empty cell.
        /// </summary>
        public static OwnedItem ReadItem(BinaryReader BR, Dictionary<string, Item> DicItemByPath)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            Item Definition = GetItem(BR.ReadString(), DicItemByPath);
            return new OwnedItem(Definition, BR.ReadInt32());
        }

        public static void WriteAttachment(BinaryWriter BW, Attachment SavedAttachment)
        {
            BW.Write(SavedAttachment != null);
            if (SavedAttachment != null)
            {
                BW.Write(SavedAttachment.RelativePath);
                SynthesisSphere SavedSphere = SavedAttachment as SynthesisSphere;
                BW.Write(SavedSphere != null);
                if (SavedSphere != null)
                {
                    SavedSphere.SaveSphere(BW);
                }
            }
        }

        public static Attachment ReadAttachment(BinaryReader BR)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            Attachment Definition = new Attachment(BR.ReadString());
            if (BR.ReadBoolean())
            {
                return new SynthesisSphere(Definition, BR);
            }

            return Definition;
        }

        /// <summary>
        /// WEAPON_HAVE: the weapon's file, whether it is the broken one, its level, ABS, WHP, grown stats, abilities, chosen element, attributes and attachments.
        /// </summary>
        public static void WriteWeapon(BinaryWriter BW, OwnedWeapon SavedWeapon)
        {
            BW.Write(SavedWeapon != null);
            if (SavedWeapon == null)
            {
                return;
            }

            BW.Write(SavedWeapon.Definition.RelativePath);
            BW.Write(SavedWeapon.IsBroken);
            BW.Write(SavedWeapon.Level);
            BW.Write(SavedWeapon.Abs);
            BW.Write(SavedWeapon.WHP);
            BW.Write(SavedWeapon.MaximumWHP);
            BW.Write(SavedWeapon.Attack);
            BW.Write(SavedWeapon.Endurance);
            BW.Write(SavedWeapon.Speed);
            BW.Write(SavedWeapon.Magic);
            BW.Write(SavedWeapon.SynthPoints);
            BW.Write((int)SavedWeapon.Abilities);
            BW.Write(SavedWeapon.Element);
            SavedWeapon.Attributes.Save(BW);
            BW.Write(SavedWeapon.ListAttachment.Count);
            foreach (Attachment ActiveAttachment in SavedWeapon.ListAttachment)
            {
                WriteAttachment(BW, ActiveAttachment);
            }
        }

        /// <summary>
        /// The weapon as it was kept. A path naming one of the member's two own weapons reuses that definition.
        /// </summary>
        public static OwnedWeapon ReadWeapon(BinaryReader BR, List<Weapon> ListKnownWeapon)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            string WeaponPath = BR.ReadString();
            Weapon Definition = null;
            foreach (Weapon KnownWeapon in ListKnownWeapon)
            {
                if (KnownWeapon.RelativePath == WeaponPath)
                {
                    Definition = KnownWeapon;
                }
            }

            if (Definition == null)
            {
                Definition = new Weapon(WeaponPath);
            }

            OwnedWeapon LoadedWeapon = new OwnedWeapon(Definition, BR.ReadBoolean());
            LoadedWeapon.Level = BR.ReadInt32();
            LoadedWeapon.Abs = BR.ReadSingle();
            LoadedWeapon.WHP = BR.ReadSingle();
            LoadedWeapon.MaximumWHP = BR.ReadInt32();
            LoadedWeapon.Attack = BR.ReadInt32();
            LoadedWeapon.Endurance = BR.ReadInt32();
            LoadedWeapon.Speed = BR.ReadInt32();
            LoadedWeapon.Magic = BR.ReadInt32();
            LoadedWeapon.SynthPoints = BR.ReadInt32();
            LoadedWeapon.Abilities = (Weapon.WeaponAbilities)BR.ReadInt32();
            LoadedWeapon.Element = BR.ReadInt32();
            LoadedWeapon.Attributes.CopyFrom(new WeaponAttributes(BR));
            int AttachmentCount = BR.ReadInt32();
            for (int A = 0; A < AttachmentCount; ++A)
            {
                LoadedWeapon.ListAttachment.Add(ReadAttachment(BR));
            }

            return LoadedWeapon;
        }

        public static void WritePack(BinaryWriter BW, ItemPack Pack)
        {
            BW.Write(Pack.Size);
            foreach (OwnedItem Copy in Pack.ArrayItem)
            {
                WriteItem(BW, Copy);
            }

            foreach (QuickSlot ActiveSlot in Pack.ArrayQuickSlot)
            {
                BW.Write(!ActiveSlot.IsEmpty);
                if (!ActiveSlot.IsEmpty)
                {
                    BW.Write(ActiveSlot.Definition.RelativePath);
                    BW.Write(ActiveSlot.Count);
                    BW.Write(ActiveSlot.Volume);
                }
            }

            foreach (Attachment ActiveAttachment in Pack.ArrayAttachment)
            {
                WriteAttachment(BW, ActiveAttachment);
            }
        }

        public static void ReadPack(BinaryReader BR, ItemPack Pack, Dictionary<string, Item> DicItemByPath)
        {
            Pack.Size = BR.ReadInt32();
            for (int C = 0; C < Pack.ArrayItem.Length; ++C)
            {
                Pack.ArrayItem[C] = ReadItem(BR, DicItemByPath);
            }

            foreach (QuickSlot ActiveSlot in Pack.ArrayQuickSlot)
            {
                ActiveSlot.Clear();
                if (BR.ReadBoolean())
                {
                    ActiveSlot.Definition = GetItem(BR.ReadString(), DicItemByPath);
                    ActiveSlot.Count = BR.ReadInt32();
                    ActiveSlot.Volume = BR.ReadInt32();
                }
            }

            for (int A = 0; A < Pack.ArrayAttachment.Length; ++A)
            {
                Pack.ArrayAttachment[A] = ReadAttachment(BR);
            }
        }

        public static void WriteStock(BinaryWriter BW, WeaponStock Stock)
        {
            foreach (OwnedWeapon ActiveWeapon in Stock.ArrayWeapon)
            {
                WriteWeapon(BW, ActiveWeapon);
            }
        }

        public static void ReadStock(BinaryReader BR, WeaponStock Stock, List<Weapon> ListKnownWeapon)
        {
            for (int W = 0; W < Stock.ArrayWeapon.Length; ++W)
            {
                Stock.ArrayWeapon[W] = ReadWeapon(BR, ListKnownWeapon);
            }
        }

        /// <summary>
        /// stock_item: the town's storage of items, weapons and attachments.
        /// </summary>
        public static void WriteStorage(BinaryWriter BW, ItemStorage Storage)
        {
            foreach (OwnedItem Copy in Storage.ArrayItem)
            {
                WriteItem(BW, Copy);
            }

            foreach (OwnedWeapon ActiveWeapon in Storage.ArrayWeapon)
            {
                WriteWeapon(BW, ActiveWeapon);
            }

            foreach (Attachment ActiveAttachment in Storage.ArrayAttachment)
            {
                WriteAttachment(BW, ActiveAttachment);
            }
        }

        public static void ReadStorage(BinaryReader BR, ItemStorage Storage, Dictionary<string, Item> DicItemByPath)
        {
            for (int C = 0; C < Storage.ArrayItem.Length; ++C)
            {
                Storage.ArrayItem[C] = ReadItem(BR, DicItemByPath);
            }

            for (int W = 0; W < Storage.ArrayWeapon.Length; ++W)
            {
                Storage.ArrayWeapon[W] = ReadWeapon(BR, new List<Weapon>());
            }

            for (int A = 0; A < Storage.ArrayAttachment.Length; ++A)
            {
                Storage.ArrayAttachment[A] = ReadAttachment(BR);
            }
        }

        /// <summary>
        /// CDngStatusData of one dungeon: the deepest floor, the kills, the Atla slots and table, the Atla taken; then its drawn limited zones.
        /// </summary>
        public static void WriteDungeon(BinaryWriter BW, DungeonRecord Record, DungeonFloorSetup Setup)
        {
            BW.Write(Record.FloorReached);
            BW.Write(Record.ArrayKills.Length);
            for (int F = 0; F < Record.ArrayKills.Length; ++F)
            {
                BW.Write(Record.ArrayKills[F]);
                for (int S = 0; S < DungeonRecord.AtlaSlotCount; ++S)
                {
                    BW.Write(Record.ArrayAtlaSlot[F][S]);
                }
            }

            for (int R = 0; R < DungeonRecord.RegistryCount; ++R)
            {
                BW.Write(Record.ArrayRegistryId[R]);
                BW.Write(Record.ArrayRegistryFloor[R]);
                BW.Write(Record.ArrayRegistryCount[R]);
            }

            BW.Write(Record.SetCollectedAtlaId.Count);
            foreach (int AtlaId in Record.SetCollectedAtlaId)
            {
                BW.Write(AtlaId);
            }

            BW.Write(Setup.DicRandomZoneByFloor.Count);
            foreach (KeyValuePair<int, DungeonLimitZone.LimitZones> ActiveZone in Setup.DicRandomZoneByFloor)
            {
                BW.Write(ActiveZone.Key);
                BW.Write((int)ActiveZone.Value);
            }
        }

        public static void ReadDungeon(BinaryReader BR, DungeonRecord Record, DungeonFloorSetup Setup)
        {
            Record.FloorReached = BR.ReadInt32();
            int FloorCount = BR.ReadInt32();
            for (int F = 0; F < FloorCount; ++F)
            {
                int Kills = BR.ReadInt32();
                int[] ArraySlot = new int[DungeonRecord.AtlaSlotCount];
                for (int S = 0; S < DungeonRecord.AtlaSlotCount; ++S)
                {
                    ArraySlot[S] = BR.ReadInt32();
                }

                if (F < Record.ArrayKills.Length)
                {
                    Record.ArrayKills[F] = Kills;
                    ArraySlot.CopyTo(Record.ArrayAtlaSlot[F], 0);
                }
            }

            for (int R = 0; R < DungeonRecord.RegistryCount; ++R)
            {
                Record.ArrayRegistryId[R] = BR.ReadInt32();
                Record.ArrayRegistryFloor[R] = BR.ReadInt32();
                Record.ArrayRegistryCount[R] = BR.ReadInt32();
            }

            Record.SetCollectedAtlaId.Clear();
            int CollectedCount = BR.ReadInt32();
            for (int A = 0; A < CollectedCount; ++A)
            {
                Record.SetCollectedAtlaId.Add(BR.ReadInt32());
            }

            Setup.DicRandomZoneByFloor.Clear();
            int ZoneCount = BR.ReadInt32();
            for (int Z = 0; Z < ZoneCount; ++Z)
            {
                int Floor = BR.ReadInt32();
                Setup.DicRandomZoneByFloor[Floor] = (DungeonLimitZone.LimitZones)BR.ReadInt32();
            }
        }

        /// <summary>
        /// SV_GEORAMA_DATA and elem_data of one town: its parts' states, chips, villagers, wishes met, wish reward and standing parts.
        /// </summary>
        public static void WriteTown(BinaryWriter BW, GeoramaTownSave TownSave)
        {
            BW.Write(TownSave.TownNumber);
            foreach (GeoramaPartState ActiveState in TownSave.ArrayPartState)
            {
                BW.Write(ActiveState.IsObtained);
                BW.Write(ActiveState.Placed);
                BW.Write(ActiveState.Stock);
                BW.Write(ActiveState.IsCompletionEventSeen);
                foreach (bool IsEnabled in ActiveState.ArrayElementEnabled)
                {
                    BW.Write(IsEnabled);
                }
            }

            WriteIntegers(BW, TownSave.ArrayChip);
            WriteIntegers(BW, TownSave.ArrayVillagerTalk);
            WriteIntegers(BW, TownSave.ArrayVillagerFlags);
            foreach (bool IsComplete in TownSave.ArrayRequestComplete)
            {
                BW.Write(IsComplete);
            }

            BW.Write(TownSave.IsRequestEventSeen);
            if (TownSave.ArrayLayout == null)
            {
                BW.Write(NoLayout);
            }
            else
            {
                BW.Write(TownSave.ArrayLayout.Length);
                BW.Write(TownSave.ArrayLayout);
            }
        }

        /// <summary>
        /// Reads a town written by WriteTown into a save made for that town; the caller reads the town's number WriteTown put first.
        /// </summary>
        public static void ReadTown(BinaryReader BR, GeoramaTownSave TownSave)
        {
            foreach (GeoramaPartState ActiveState in TownSave.ArrayPartState)
            {
                ActiveState.IsObtained = BR.ReadBoolean();
                ActiveState.Placed = BR.ReadInt32();
                ActiveState.Stock = BR.ReadInt32();
                ActiveState.IsCompletionEventSeen = BR.ReadBoolean();
                for (int E = 0; E < ActiveState.ArrayElementEnabled.Length; ++E)
                {
                    ActiveState.ArrayElementEnabled[E] = BR.ReadBoolean();
                }
            }

            ReadIntegers(BR, TownSave.ArrayChip);
            ReadIntegers(BR, TownSave.ArrayVillagerTalk);
            ReadIntegers(BR, TownSave.ArrayVillagerFlags);
            for (int P = 0; P < TownSave.ArrayRequestComplete.Length; ++P)
            {
                TownSave.ArrayRequestComplete[P] = BR.ReadBoolean();
            }

            TownSave.IsRequestEventSeen = BR.ReadBoolean();
            int LayoutLength = BR.ReadInt32();
            TownSave.ArrayLayout = null;
            if (LayoutLength != NoLayout)
            {
                TownSave.ArrayLayout = BR.ReadBytes(LayoutLength);
            }
        }

        public static void WriteIntegers(BinaryWriter BW, int[] ArrayValue)
        {
            BW.Write(ArrayValue.Length);
            foreach (int Value in ArrayValue)
            {
                BW.Write(Value);
            }
        }

        /// <summary>
        /// Fills the array from the values written by WriteIntegers; values past its end are skipped.
        /// </summary>
        public static void ReadIntegers(BinaryReader BR, int[] ArrayValue)
        {
            int Count = BR.ReadInt32();
            for (int V = 0; V < Count; ++V)
            {
                int Value = BR.ReadInt32();
                if (V < ArrayValue.Length)
                {
                    ArrayValue[V] = Value;
                }
            }
        }

        private static Item GetItem(string ItemPath, Dictionary<string, Item> DicItemByPath)
        {
            Item Definition;
            if (DicItemByPath.TryGetValue(ItemPath, out Definition))
            {
                return Definition;
            }

            return new Item(ItemPath);
        }
    }
}
