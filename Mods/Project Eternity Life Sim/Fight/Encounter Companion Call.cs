namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A call whose cost is paid: the companion appears beside its master and can act at once, or goes away when it was there.
    public sealed class EncounterCompanionCall : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly CharacterCompanion Companion;
        private readonly int ArrivalActions;
        private readonly string ArrivalActionPath;

        public EncounterCompanionCall(OverworldEncounter Encounter, CharacterCompanion Companion, int ArrivalActions, string ArrivalActionPath)
        {
            this.Encounter = Encounter;
            this.Companion = Companion;
            this.ArrivalActions = ArrivalActions;
            this.ArrivalActionPath = ArrivalActionPath;
        }

        public override void PlayStages()
        {
            if (Companion.Creature.Combat.CombatEncounter == null)
            {
                Encounter.BringCompanion(Companion, ArrivalActions, ArrivalActionPath);
            }
            else
            {
                Encounter.Banish(Companion.Creature);
            }

            IsComplete = true;
        }
    }
}
