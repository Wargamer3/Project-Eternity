using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons a character carries without holding them, and how one of them comes to its hands. What it puts away to free them stays among the carried ones.
    public static class CarriedWeapons
    {
        public static List<Weapon> GetPutAwayWeapons(PlayerCharacter Carrier)
        {
            List<Weapon> ListPutAwayWeapon = new List<Weapon>();
            if (Carrier.Combat.ListWeapon == null)
            {
                return ListPutAwayWeapon;
            }

            foreach (Weapon CarriedWeapon in Carrier.Combat.ListWeapon)
            {
                if (!CarriedWeapon.HasPrintedAttackBonus && CarriedWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && !Carrier.Combat.IsHoldingWeapon(CarriedWeapon))
                {
                    ListPutAwayWeapon.Add(CarriedWeapon);
                }
            }

            return ListPutAwayWeapon;
        }

        // FreeHands: the hands the carrier can use at once. The hands its weapons take count too, since it can put them away. One worn on the hand needs no drawing.
        public static bool CanDraw(PlayerCharacter Carrier, Weapon CarriedWeapon, int FreeHands)
        {
            int AvailableHands = FreeHands;
            foreach (Weapon HeldWeapon in Carrier.Combat.GetHeldWeapons())
            {
                AvailableHands += HeldWeapon.GetRequiredHandCount();
            }

            return !WeaponGrip.IsWorn(CarriedWeapon) && AvailableHands >= CarriedWeapon.GetRequiredHandCount();
        }

        // Returns the weapons put away for it, the one in the main hand first.
        public static List<Weapon> Draw(PlayerCharacter Carrier, Weapon CarriedWeapon, int FreeHands)
        {
            List<Weapon> ListPutAwayWeapon = new List<Weapon>();
            int AvailableHands = FreeHands;
            foreach (Weapon HeldWeapon in Carrier.Combat.GetHeldWeapons())
            {
                if (AvailableHands < CarriedWeapon.GetRequiredHandCount() && !WeaponGrip.IsWorn(HeldWeapon))
                {
                    AvailableHands += HeldWeapon.GetRequiredHandCount();
                    Carrier.Combat.ReleaseWeapon(HeldWeapon);
                    ListPutAwayWeapon.Add(HeldWeapon);
                }
            }

            Carrier.Combat.TakeInHand(CarriedWeapon);
            Carrier.Combat.GetActiveStance();
            Carrier.Animation.PrepareWeaponClips();
            return ListPutAwayWeapon;
        }

        // The next copy of the weapon that just left the hand comes to it at once, as the next shuriken, when the weapon is one drawn with its Strike.
        public static void DrawNextCopy(PlayerCharacter Carrier, Weapon LeavingWeapon)
        {
            if (!LeavingWeapon.IsDrawnWithStrike)
            {
                return;
            }

            foreach (Weapon CarriedWeapon in GetPutAwayWeapons(Carrier))
            {
                if (CarriedWeapon != LeavingWeapon && CarriedWeapon.IsSameTypeAs(LeavingWeapon))
                {
                    Draw(Carrier, CarriedWeapon, WeaponGrip.CountUsableHands(Carrier));
                    return;
                }
            }
        }
    }
}
