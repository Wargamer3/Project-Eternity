namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An unarmed attack a lasting spell gives the creatures it affects, and the weapon they Strike with while it lasts.
    public sealed class GivenUnarmedAttack
    {
        public readonly SpellUnarmedAttack Rules;
        public readonly Weapon AttackWeapon;
        // Its creature can't use it until the start of its next turn (SpellUnarmedAttack.IsLostOnFailedTrip).
        public bool IsLost;

        public GivenUnarmedAttack(SpellUnarmedAttack Rules)
        {
            this.Rules = Rules;
            AttackWeapon = Rules.CreateWeapon();
        }
    }
}
