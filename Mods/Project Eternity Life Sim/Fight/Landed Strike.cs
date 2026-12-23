namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The melee Strike a character hit with in its last action, for what follows it at once, as a shot from the barrel of the same weapon.
    public sealed class LandedStrike
    {
        public readonly Weapon StrikeWeapon;
        public readonly PlayerCharacter StruckCreature;

        public LandedStrike(Weapon StrikeWeapon, PlayerCharacter StruckCreature)
        {
            this.StrikeWeapon = StrikeWeapon;
            this.StruckCreature = StruckCreature;
        }
    }
}
