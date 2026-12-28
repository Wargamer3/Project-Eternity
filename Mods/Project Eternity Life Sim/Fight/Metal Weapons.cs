namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which weapons are made of metal, or shoot projectiles with a metal head: all but an attack of the body, a club, a bomb and a sling.
    public static class MetalWeapons
    {
        public static bool IsMetal(Weapon StruckWith)
        {
            if (StruckWith == null || StruckWith.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                return false;
            }

            switch (StruckWith.WeaponGroup)
            {
                case Weapon.WeaponGroups.Brawling:
                case Weapon.WeaponGroups.Club:
                case Weapon.WeaponGroups.Bomb:
                case Weapon.WeaponGroups.Sling:
                    return false;

                default:
                    return true;
            }
        }
    }
}
