namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the effects of a Dark Cloud 2 weapon work on: who uses the weapon, the hit and the monster it lands on, and the numbers of the moment, which an
    /// effect reads and changes.
    /// </summary>
    public class WeaponEffectContext
    {
        public ActionMonsters Monsters;
        public ActionCharacter User;
        public ActionMonster Target;
        public ActionCollisionPrimitive Hit;

        /// <summary>
        /// The damage of the hit before the monster's guard.
        /// </summary>
        public float Damage;

        /// <summary>
        /// The WHP the weapon is about to lose.
        /// </summary>
        public float Wear;

        /// <summary>
        /// The effect being described: its icon in the menu and the effect it cancels out.
        /// </summary>
        public WeaponEffect DescribedEffect;

        public WeaponEffectContext()
        {
            Monsters = null;
            User = null;
            Target = null;
            Hit = null;
            Damage = 0f;
            Wear = 0f;
            DescribedEffect = null;
        }
    }
}
