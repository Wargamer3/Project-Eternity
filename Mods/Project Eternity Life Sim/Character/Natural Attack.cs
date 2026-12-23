namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack a creature's body gives it, such as a wolf's jaws: the name requirements read and the weapon its Strikes use.
    public sealed class NaturalAttack
    {
        public readonly string AttackName;
        public readonly string WeaponPath;
        private Weapon AttackWeapon;

        public NaturalAttack(string AttackName, string WeaponPath)
        {
            this.AttackName = AttackName;
            this.WeaponPath = WeaponPath;
        }

        // The weapon stays the same, so what counts its Strikes knows it.
        public Weapon GetWeapon()
        {
            if (AttackWeapon == null)
            {
                AttackWeapon = new Weapon(WeaponPath, null);
            }

            return AttackWeapon;
        }
    }
}
