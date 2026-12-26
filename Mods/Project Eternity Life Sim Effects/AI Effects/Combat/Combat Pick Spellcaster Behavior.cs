namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Goes after those who cast spells or shoot from behind the others, and among them the least protected.
    /// </summary>
    public sealed class CombatPickSpellcasterBehavior : CombatPickTargetBehavior
    {
        private const float SpellcasterWorth = 40f;
        private const float ShooterWorth = 25f;

        public CombatPickSpellcasterBehavior()
            : base("Combat Pick Spellcaster")
        {
        }

        public override AIBehavior Copy()
        {
            CombatPickSpellcasterBehavior Clone = new CombatPickSpellcasterBehavior();
            CopyTo(Clone);
            return Clone;
        }

        protected override float GetAIWorth(PlayerCharacter Hostile)
        {
            float Worth = -Hostile.Combat.AC;
            if (Hostile.Combat.HasSlotSpellcastingSource())
            {
                Worth += SpellcasterWorth;
            }
            else if (ActionShot.GetWeapon(Hostile) != null)
            {
                Worth += ShooterWorth;
            }

            return Worth;
        }
    }
}
