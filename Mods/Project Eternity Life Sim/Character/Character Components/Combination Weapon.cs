namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon with two uses, as an axe that is also a musket, or with several shapes. Each of them is a weapon of its own, and its holder has one of them in hand.
    public static class CombinationWeapon
    {
        // FreeHands: the hands the holder can use at once.
        public static bool CanSwitch(PlayerCharacter Holder, Weapon CurrentUse, Weapon OtherUse, int FreeHands)
        {
            return FreeHands + Holder.Combat.CountHandsOn(CurrentUse) >= OtherUse.GetRequiredHandCount();
        }

        // The other use takes the place of the current one, in the same hand and among the carried weapons.
        public static void Switch(PlayerCharacter Holder, Weapon CurrentUse, Weapon OtherUse)
        {
            CharacterCombat Combat = Holder.Combat;
            int GripPenalty = Combat.GetWeaponGripPenalty(CurrentUse);
            Combat.ClearWeaponGripPenalty(CurrentUse);
            Combat.ListWeapon[Combat.ListWeapon.IndexOf(CurrentUse)] = OtherUse;
            if (Combat.Weapon == CurrentUse)
            {
                Combat.Weapon = OtherUse;
            }
            else
            {
                Combat.OtherWeapon = OtherUse;
            }

            Combat.RaiseWeaponGripPenalty(OtherUse, GripPenalty);
            WeaponGrip.Settle(Holder, OtherUse);
            Combat.GetActiveStance();
            Holder.Animation.PrepareWeaponClips();
        }
    }
}
