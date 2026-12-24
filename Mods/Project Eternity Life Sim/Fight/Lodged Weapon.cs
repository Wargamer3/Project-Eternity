namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon left in the body of a creature, which shows the others where it is for as long as its condition lasts.
    public sealed class LodgedWeapon
    {
        public readonly Weapon Weapon;
        // The attacker that let go of it.
        public readonly PlayerCharacter LastHolder;
        public readonly PlayerCharacter Bearer;
        // Interact actions end it, as one pulls the weapon out.
        public readonly ActiveCondition Condition;

        public LodgedWeapon(Weapon Weapon, PlayerCharacter LastHolder, PlayerCharacter Bearer, ActiveCondition Condition)
        {
            this.Weapon = Weapon;
            this.LastHolder = LastHolder;
            this.Bearer = Bearer;
            this.Condition = Condition;
        }

        public bool IsLodged()
        {
            return Bearer.CurrentHP > 0 && Bearer.Combat.Conditions.Contains(Condition);
        }
    }
}
