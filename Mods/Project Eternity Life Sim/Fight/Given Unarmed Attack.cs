namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An unarmed attack a lasting spell gives the creatures it affects, and the weapon they Strike with while it lasts.
    public sealed class GivenUnarmedAttack
    {
        public readonly SpellUnarmedAttack Rules;
        public readonly Weapon AttackWeapon;

        public GivenUnarmedAttack(SpellUnarmedAttack Rules)
        {
            this.Rules = Rules;
            AttackWeapon = Rules.CreateWeapon();
        }
    }
}
