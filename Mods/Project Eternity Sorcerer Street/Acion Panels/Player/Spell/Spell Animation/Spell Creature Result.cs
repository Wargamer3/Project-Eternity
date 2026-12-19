namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellCreatureResult
    {
        public readonly TerrainSorcererStreet Territory;
        public readonly CreatureCard Creature;
        public readonly Player Owner;
        public readonly int PreviousHP;

        public bool ShouldDisplayHP
        {
            get
            {
                return Territory.DefendingCreature == Creature && (Creature.CurrentHP != PreviousHP || Creature.CurrentHP <= 0);
            }
        }

        public SpellCreatureResult(TerrainSorcererStreet Territory)
        {
            this.Territory = Territory;
            Creature = Territory.DefendingCreature;
            Owner = Territory.PlayerOwner;
            PreviousHP = Creature.CurrentHP;
        }
    }
}
