using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the hands of a character hold its weapons. One made for either grip is taken in both hands when nothing else needs them, and one worn on the hand, as a gauntlet,
    // is ready as long as a hand holds nothing.
    public static class WeaponGrip
    {
        public static bool IsWorn(Weapon HeldWeapon)
        {
            return HeldWeapon != null && HeldWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && HeldWeapon.GetRequiredHandCount() == 0;
        }

        public static bool CanLose(PlayerCharacter Holder, Weapon HeldWeapon)
        {
            return !IsWorn(HeldWeapon) && !Holder.ActiveSpells.KeepsWeaponInHand(HeldWeapon);
        }

        // More than its two hands when what it holds has just changed and a weapon is still held in both.
        public static int CountBusyHands(PlayerCharacter Holder)
        {
            int BusyHands = 0;
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                BusyHands += Holder.Combat.CountHandsOn(HeldWeapon);
            }

            if (Holder.Combat.HeldShield != null)
            {
                BusyHands++;
            }

            return BusyHands;
        }

        // The hands that hold nothing, and the second hand on a weapon that can be held in one: letting go with it is free.
        public static int CountUsableHands(PlayerCharacter Holder)
        {
            int UsableHands = Holder.Combat.GetFreeHandCount();
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                UsableHands += Holder.Combat.CountHandsOn(HeldWeapon) - HeldWeapon.GetRequiredHandCount();
            }

            return UsableHands;
        }

        // The character needs a hand for something else, as to Grapple: it lets go of a weapon held in both when that one can be held in one.
        public static void FreeHand(PlayerCharacter Holder)
        {
            if (Holder.Combat.GetFreeHandCount() > 0)
            {
                return;
            }

            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.CanChangeGrip() && HeldWeapon.HandType == Weapon.HandTypes.TwoHands)
                {
                    ChangeGrip(Holder, HeldWeapon, Weapon.HandTypes.OneHand);
                    return;
                }
            }
        }

        // True when the character wields two melee weapons, one in each hand.
        public static bool HoldsMeleePair(PlayerCharacter Holder)
        {
            return GetMeleePair(Holder).Count == 2;
        }

        // The two melee weapons the character wields, one in each hand: the one it strikes with first, then the other, which is the agile one of the two. In a stance that
        // strikes with both ends of a long weapon, its haft is the other one. Empty for a character without two.
        public static List<Weapon> GetMeleePair(PlayerCharacter Holder)
        {
            List<Weapon> ListPairedWeapon = new List<Weapon>();
            Weapon StanceWeapon = GetSecondWeaponFromStance(Holder);
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && (StanceWeapon != null || HeldWeapon.HandType == Weapon.HandTypes.OneHand))
                {
                    ListPairedWeapon.Add(HeldWeapon);
                }
            }

            if (StanceWeapon != null)
            {
                ListPairedWeapon.Add(StanceWeapon);
            }

            if (ListPairedWeapon.Count != 2)
            {
                ListPairedWeapon.Clear();
                return ListPairedWeapon;
            }

            if (IsAgile(ListPairedWeapon[0]) && !IsAgile(ListPairedWeapon[1]))
            {
                ListPairedWeapon.Reverse();
            }

            return ListPairedWeapon;
        }

        // The part of the weapon it holds that the stance of the character makes a second weapon: the first no longer counts as held in both hands. Null without one.
        public static Weapon GetSecondWeaponFromStance(PlayerCharacter Holder)
        {
            CombatStance Stance = Holder.Combat.GetActiveStance();
            if (Stance == null)
            {
                return null;
            }

            return Stance.GetSecondWeapon(Holder);
        }

        private static bool IsAgile(Weapon HeldWeapon)
        {
            HeldWeapon.EnsureTraits();
            return HeldWeapon.HasTraitNamed("Agile");
        }

        public static void ChangeGrip(PlayerCharacter Holder, Weapon HeldWeapon, Weapon.HandTypes Grip)
        {
            SetGrip(Holder, HeldWeapon, Grip);
            SettleWornWeapons(Holder);
            Holder.ActiveSpells.EndSpellsWithoutMeleePair();
        }

        // The hands of the character as it goes into a fight or enters the world.
        public static void TakeStartingGrip(PlayerCharacter Holder)
        {
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                Settle(Holder, HeldWeapon);
            }
        }

        // A weapon that takes a hand comes to the character: one worn on that hand leaves it its place.
        public static void MakeRoom(PlayerCharacter Holder, Weapon ArrivingWeapon)
        {
            CharacterCombat Combat = Holder.Combat;
            if (IsWorn(ArrivingWeapon))
            {
                return;
            }

            if (IsWorn(Combat.Weapon))
            {
                if (Combat.OtherWeapon == null)
                {
                    Combat.OtherWeapon = Combat.Weapon;
                }

                Combat.Weapon = null;
            }
            else if (IsWorn(Combat.OtherWeapon))
            {
                Combat.OtherWeapon = null;
            }
        }

        // What the character holds changed. ArrivingWeapon: the one that just came to its hands, null when something only left them or it took a shield.
        public static void Settle(PlayerCharacter Holder, Weapon ArrivingWeapon)
        {
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.CanChangeGrip() && (HeldWeapon == ArrivingWeapon || CountBusyHands(Holder) > 2))
                {
                    SetGrip(Holder, HeldWeapon, Weapon.HandTypes.OneHand);
                }
            }

            bool TakesBothHands = Holder.Combat.IsHoldingWeapon(ArrivingWeapon) && ArrivingWeapon.CanChangeGrip() && Holder.Combat.GetFreeHandCount() > 0;
            if (TakesBothHands)
            {
                SetGrip(Holder, ArrivingWeapon, Weapon.HandTypes.TwoHands);
            }

            SettleWornWeapons(Holder);
            Holder.ActiveSpells.EndSpellsWithoutMeleePair();
        }

        private static void SetGrip(PlayerCharacter Holder, Weapon HeldWeapon, Weapon.HandTypes Grip)
        {
            if (HeldWeapon.HandType == Grip)
            {
                return;
            }

            HeldWeapon.HandType = Grip;
            Holder.Animation.PrepareWeaponClips();
        }

        // Each weapon worn on a hand needs that hand empty to attack. It stays among the carried weapons while something is held over it.
        private static void SettleWornWeapons(PlayerCharacter Holder)
        {
            CharacterCombat Combat = Holder.Combat;
            int EmptyHands = Combat.GetFreeHandCount();
            foreach (Weapon HeldWeapon in Combat.GetHeldWeapons())
            {
                if (!IsWorn(HeldWeapon))
                {
                    continue;
                }

                if (EmptyHands > 0)
                {
                    EmptyHands--;
                }
                else if (HeldWeapon == Combat.OtherWeapon)
                {
                    Combat.OtherWeapon = null;
                }
                else
                {
                    Combat.Weapon = Combat.OtherWeapon;
                    Combat.OtherWeapon = null;
                }
            }

            if (Combat.ListWeapon == null)
            {
                return;
            }

            foreach (Weapon CarriedWeapon in Combat.ListWeapon)
            {
                if (EmptyHands <= 0 || !IsWorn(CarriedWeapon) || Combat.IsHoldingWeapon(CarriedWeapon))
                {
                    continue;
                }

                if (Combat.Weapon == null)
                {
                    Combat.Weapon = CarriedWeapon;
                    EmptyHands--;
                }
                else if (Combat.OtherWeapon == null)
                {
                    Combat.OtherWeapon = CarriedWeapon;
                    EmptyHands--;
                }
            }
        }
    }
}
