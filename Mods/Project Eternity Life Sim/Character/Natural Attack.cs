namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack a creature's body gives it, such as a wolf's jaws: the name requirements read and the weapon its Strikes use.
    public sealed class NaturalAttack
    {
        public readonly string AttackName;
        public readonly string WeaponPath;

        public NaturalAttack(string AttackName, string WeaponPath)
        {
            this.AttackName = AttackName;
            this.WeaponPath = WeaponPath;
        }
    }
}
