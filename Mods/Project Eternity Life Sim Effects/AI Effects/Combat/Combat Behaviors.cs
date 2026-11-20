namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CombatStrikeBehavior : OverworldCombatBehavior
    {
        public CombatStrikeBehavior()
            : base("Combat Strike", OverworldCombatAction.Strike)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStrikeBehavior Clone = new CombatStrikeBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public sealed class CombatSpellBehavior : OverworldCombatBehavior
    {
        public CombatSpellBehavior()
            : base("Cast Combat Spell", OverworldCombatAction.CastSpell)
        {
        }

        public override AIBehavior Copy()
        {
            CombatSpellBehavior Clone = new CombatSpellBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }

    public sealed class CombatStrideBehavior : OverworldCombatBehavior
    {
        public CombatStrideBehavior()
            : base("Combat Stride", OverworldCombatAction.Stride)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStrideBehavior Clone = new CombatStrideBehavior();
            CopyTo(Clone);
            return Clone;
        }
    }
}
