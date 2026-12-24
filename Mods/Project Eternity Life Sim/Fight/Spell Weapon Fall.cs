namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell does, on a degree of its save, to the weapon the creature was about to take in hand: it falls to the ground in the space of the creature, then moves.
    public sealed class SpellWeaponFall
    {
        public readonly string When;
        public readonly EncounterWeaponTarget WeaponTarget;
        // How far it moves in a random direction once it fell.
        public readonly float MoveFeet;

        public SpellWeaponFall(string When, EncounterWeaponTarget WeaponTarget, float MoveFeet)
        {
            this.When = When;
            this.WeaponTarget = WeaponTarget;
            this.MoveFeet = MoveFeet;
        }
    }
}
