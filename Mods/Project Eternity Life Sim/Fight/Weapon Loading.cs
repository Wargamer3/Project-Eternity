namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the hands of a character allow it to load.
    public static class WeaponLoading
    {
        // Loading takes a free hand, unless both already hold the weapon. The printed strikes of a creature leave its hands to it.
        public static bool HasHandToReload(Skirmish Fight, PlayerCharacter Holder, Weapon HeldWeapon)
        {
            return HeldWeapon.HasPrintedAttackBonus || Holder.Combat.CountHandsOn(HeldWeapon) == 2 || AthleticsManeuverRules.HasFreeHand(Fight, Holder);
        }

        // The weapon is ready to fire, or its holder can still make it ready in this fight.
        public static bool CanFireAgain(Skirmish Fight, PlayerCharacter Holder, Weapon HeldWeapon)
        {
            WeaponLoad Load = HeldWeapon.Load;
            return Load.IsReady() || Load.CanTurnBarrel() || (Load.CanReload() && HasHandToReload(Fight, Holder, HeldWeapon));
        }

        // The character goes into a fight with every weapon it carries loaded.
        public static void Refill(PlayerCharacter Holder)
        {
            foreach (Weapon CarriedWeapon in FightRoll.WeaponsOf(Holder))
            {
                CarriedWeapon.RefillShots();
            }
        }
    }
}
