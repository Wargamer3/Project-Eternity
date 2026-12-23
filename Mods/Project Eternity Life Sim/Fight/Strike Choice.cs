namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What an attacker decides for one Strike besides its attack and its target: to kill with an attack that usually knocks out, the type of the damage of a versatile
    // weapon, empty for its usual one, to throw a melee weapon that can be thrown, and to fire every barrel of a weapon at once.
    public sealed class StrikeChoice
    {
        public readonly bool UseLethalDamage;
        public readonly string DamageType;
        public readonly bool ThrowsWeapon;
        public readonly bool FiresAllBarrels;

        public StrikeChoice()
            : this(false, string.Empty)
        {
        }

        public StrikeChoice(bool UseLethalDamage, string DamageType)
            : this(UseLethalDamage, DamageType, false, false)
        {
        }

        public StrikeChoice(bool UseLethalDamage, string DamageType, bool ThrowsWeapon, bool FiresAllBarrels)
        {
            this.UseLethalDamage = UseLethalDamage;
            this.DamageType = DamageType;
            this.ThrowsWeapon = ThrowsWeapon;
            this.FiresAllBarrels = FiresAllBarrels;
        }
    }
}
