namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much farther a feature of a character has it reach with a base weapon it holds in that many hands.
    public sealed class WeaponReach
    {
        public readonly string BaseWeaponPath;
        public readonly int Hands;
        public readonly int Feet;

        public WeaponReach(string BaseWeaponPath, int Hands, int Feet)
        {
            this.BaseWeaponPath = BaseWeaponPath;
            this.Hands = Hands;
            this.Feet = Feet;
        }
    }
}
