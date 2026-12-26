namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Goes after the hostile with the fewest Hit Points left for its size, as a pack that hunts.
    /// </summary>
    public sealed class CombatPickWeakestBehavior : CombatPickTargetBehavior
    {
        private const float WoundedWorth = 60f;

        public CombatPickWeakestBehavior()
            : base("Combat Pick Weakest")
        {
        }

        public override AIBehavior Copy()
        {
            CombatPickWeakestBehavior Clone = new CombatPickWeakestBehavior();
            CopyTo(Clone);
            return Clone;
        }

        protected override float GetAIWorth(PlayerCharacter Hostile)
        {
            return WoundedWorth * (Hostile.MaxHP - Hostile.CurrentHP) / Hostile.MaxHP;
        }
    }
}
