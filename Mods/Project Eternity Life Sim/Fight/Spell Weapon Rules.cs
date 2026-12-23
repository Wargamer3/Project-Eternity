using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which weapon a spell can be cast on, gathered from the effects of its Spell Cast moment, such as a metal weapon of a willing creature. The spell user chooses it
    // before the target of the spell.
    public sealed class SpellWeaponRules
    {
        // Whose weapon it is: that of the creature the spell targets, the spell user's own, or one of the spell user or of a creature that isn't its enemy
        // for a spell cast at someone else, as one that makes an enemy fear the weapon of an ally.
        public enum Holders { None, SpellTarget, SpellUser, SpellUserOrAlly }

        public Holders Holder;
        public bool AllowsHeldWeapon;
        public bool AllowsUnarmedAttacks;
        // The unarmed attacks can be chosen only with a hand free, as one held aloft to call the lightning.
        public bool UnarmedNeedsFreeHand;
        // The materials the weapon can be made of, such as Steel, and the groups it can belong to, such as Club, separated by |. Empty for any.
        public string Materials;
        public string WeaponGroups;

        public SpellWeaponRules()
        {
            Materials = string.Empty;
            WeaponGroups = string.Empty;
        }

        public bool IsRequested()
        {
            return Holder != Holders.None;
        }

        public void Clear()
        {
            Holder = Holders.None;
            AllowsHeldWeapon = false;
            AllowsUnarmedAttacks = false;
            UnarmedNeedsFreeHand = false;
            Materials = string.Empty;
            WeaponGroups = string.Empty;
        }

        // The weapons of the creature the spell can be cast on, its unarmed attacks last.
        public List<EnchantedWeapon> GetWeapons(PlayerCharacter WeaponHolder)
        {
            List<EnchantedWeapon> ListWeapon = new List<EnchantedWeapon>();
            CharacterCombat HolderCombat = WeaponHolder.Combat;
            if (AllowsHeldWeapon)
            {
                AddHeldWeapon(ListWeapon, WeaponHolder, HolderCombat.Weapon);
                if (HolderCombat.OtherWeapon != HolderCombat.Weapon)
                {
                    AddHeldWeapon(ListWeapon, WeaponHolder, HolderCombat.OtherWeapon);
                }
            }

            if (AllowsUnarmedAttacks && (!UnarmedNeedsFreeHand || HolderCombat.GetFreeHandCount() > 0))
            {
                ListWeapon.Add(new EnchantedWeapon(WeaponHolder, null));
            }

            return ListWeapon;
        }

        private void AddHeldWeapon(List<EnchantedWeapon> ListWeapon, PlayerCharacter WeaponHolder, Weapon HeldWeapon)
        {
            if (WeaponHolder.Combat.IsHoldingWeapon(HeldWeapon) && Lists(Materials, HeldWeapon.Material) && Lists(WeaponGroups, HeldWeapon.WeaponGroup.ToString()))
            {
                ListWeapon.Add(new EnchantedWeapon(WeaponHolder, HeldWeapon));
            }
        }

        private static bool Lists(string AllowedNames, string Name)
        {
            return AllowedNames.Length == 0 || Array.IndexOf(AllowedNames.Split('|', StringSplitOptions.TrimEntries), Name) >= 0;
        }
    }
}
