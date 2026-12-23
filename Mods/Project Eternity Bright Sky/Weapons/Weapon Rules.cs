namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rules the game's menus keep for one weapon. The Serpent Sword wants to fight on, and can't be upgraded nor thrown away until the story
    /// sets its flag (GetMenuHebikiriFlag). The Snail is the one gun of its kind that fires without an element (EnableWeaponElemNone).
    /// </summary>
    public static class WeaponRules
    {
        public const int SerpentSwordFlag = 0x30;
        private const string SerpentSwordPath = "Toan/Serpent Sword";
        private const string SnailPath = "Osmond/Snail";

        public static bool IsHeldBack(Weapon CheckedWeapon, bool IsSerpentSwordFree)
        {
            return !IsSerpentSwordFree && CheckedWeapon.RelativePath == SerpentSwordPath;
        }

        public static bool CanStrikeWithoutElement(Weapon CheckedWeapon)
        {
            return CheckedWeapon.RelativePath == SnailPath;
        }
    }
}
