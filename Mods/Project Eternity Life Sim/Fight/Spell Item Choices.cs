using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The things a spell can act on, offered as the options of its cast under their names: the weapons on the ground, those in the hands of its user, and what it carries.
    // Two things of the same name are told apart by a number.
    public static class SpellItemChoices
    {
        // The nearest ones first.
        public static List<EncounterWeaponTarget> GetFallenWeapons(PlayerCharacter SpellUser, float RangeFeet, long MaximumBulkUnits)
        {
            List<EncounterWeaponTarget> ListWeapon = new List<EncounterWeaponTarget>();
            List<float> ListDistance = new List<float>();
            float RangeUnits = PracticeMath.ToUnits(RangeFeet);
            foreach (MapInfo DropChunk in ChunkCross.ChunksNear(CombatFrame.FrameOf(SpellUser), SpellUser.Position, RangeUnits))
            {
                foreach (DroppedWeapon Drop in DropChunk.ListDroppedWeapon)
                {
                    float Distance = Vector3.Distance(SpellUser.Position, CombatFrame.PointForCreature(SpellUser, Drop.Position, DropChunk));
                    if (Distance > RangeUnits || CharacterInventory.GetBulkUnits(Drop.Weapon.Bulk) > MaximumBulkUnits)
                    {
                        continue;
                    }

                    int NearerCount = 0;
                    while (NearerCount < ListDistance.Count && ListDistance[NearerCount] <= Distance)
                    {
                        NearerCount++;
                    }

                    ListDistance.Insert(NearerCount, Distance);
                    ListWeapon.Insert(NearerCount, new EncounterWeaponTarget(null, Drop.Weapon, Drop, DropChunk));
                }
            }

            return ListWeapon;
        }

        // The weapons in the hands of the creature that it can let go of.
        public static List<Weapon> GetHeldWeapons(PlayerCharacter Holder, long MaximumBulkUnits)
        {
            List<Weapon> ListWeapon = new List<Weapon>();
            AddHeldWeapon(Holder, Holder.Combat.Weapon, MaximumBulkUnits, ListWeapon);
            AddHeldWeapon(Holder, Holder.Combat.OtherWeapon, MaximumBulkUnits, ListWeapon);
            return ListWeapon;
        }

        private static void AddHeldWeapon(PlayerCharacter Holder, Weapon HeldWeapon, long MaximumBulkUnits, List<Weapon> ListWeapon)
        {
            if (HeldWeapon == null || HeldWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed || ListWeapon.Contains(HeldWeapon) || !WeaponGrip.CanLose(Holder, HeldWeapon))
            {
                return;
            }

            if (CharacterInventory.GetBulkUnits(HeldWeapon.Bulk) <= MaximumBulkUnits)
            {
                ListWeapon.Add(HeldWeapon);
            }
        }

        // The things it carries that it doesn't wear, as a potion.
        public static List<Item> GetCarriedItems(PlayerCharacter Holder, long MaximumBulkUnits)
        {
            List<Item> ListItem = new List<Item>();
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Holder.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                bool IsUsable = CarriedStack.OwnedItem.ArrayCapability.Length > 0 && !Holder.Inventory.IsWorn(CarriedStack.OwnedItem);
                if (IsUsable && CharacterInventory.GetBulkUnits(CarriedStack.OwnedItem.Bulk) <= MaximumBulkUnits)
                {
                    ListItem.Add(CarriedStack.OwnedItem);
                }
            }

            return ListItem;
        }

        // Adds the name to the options, with a number when another thing has the same.
        public static void AddName(List<string> ListName, string Name)
        {
            string OptionName = Name.Replace(",", string.Empty);
            int Number = 1;
            while (ListName.Contains(OptionName))
            {
                Number++;
                OptionName = Name.Replace(",", string.Empty) + " (" + Number + ")";
            }

            ListName.Add(OptionName);
        }

        // Null when no weapon on the ground has the name anymore.
        public static EncounterWeaponTarget FindFallenWeapon(PlayerCharacter SpellUser, float RangeFeet, string OptionName)
        {
            List<string> ListName = new List<string>();
            foreach (EncounterWeaponTarget FallenWeapon in GetFallenWeapons(SpellUser, RangeFeet, long.MaxValue))
            {
                AddName(ListName, FallenWeapon.Weapon.Name);
                if (ListName[ListName.Count - 1] == OptionName)
                {
                    return FallenWeapon;
                }
            }

            return null;
        }

        // Null when the creature doesn't hold a weapon of that name.
        public static Weapon FindHeldWeapon(PlayerCharacter Holder, string OptionName)
        {
            List<string> ListName = new List<string>();
            foreach (Weapon HeldWeapon in GetHeldWeapons(Holder, long.MaxValue))
            {
                AddName(ListName, HeldWeapon.Name);
                if (ListName[ListName.Count - 1] == OptionName)
                {
                    return HeldWeapon;
                }
            }

            return null;
        }

        // Null when the creature doesn't carry a thing of that name.
        public static Item FindCarriedItem(PlayerCharacter Holder, string OptionName)
        {
            foreach (Item CarriedItem in GetCarriedItems(Holder, long.MaxValue))
            {
                if (CarriedItem.Name.Replace(",", string.Empty) == OptionName)
                {
                    return CarriedItem;
                }
            }

            return null;
        }

        // Puts the weapon in the hand of the creature, or on the ground at its feet when it has no hand for it.
        public static void HandOver(Skirmish Fight, PlayerCharacter Receiver, Weapon GivenWeapon)
        {
            bool HasHand = !Receiver.Combat.IsRestrained() && WeaponGrip.CountUsableHands(Receiver) >= GivenWeapon.GetRequiredHandCount()
                && Receiver.Inventory.CanCarryAdditionalWeapon(GivenWeapon);
            if (HasHand)
            {
                Receiver.Combat.PickUpHeldWeapon(GivenWeapon);
                Receiver.Animation.PrepareWeaponClips();
                Fight.ReportOutcome(new CombatLogLine().AddAction(GivenWeapon.Name).AddText(" appears in the hand of ").AddCombatant(Receiver).AddText("."));
                return;
            }

            CombatFrame.FrameOf(Receiver).AddDroppedWeapon(GivenWeapon, Receiver.Position, Receiver);
            Fight.ReportOutcome(new CombatLogLine().AddAction(GivenWeapon.Name).AddText(" falls at the feet of ").AddCombatant(Receiver).AddText("."));
        }
    }
}
