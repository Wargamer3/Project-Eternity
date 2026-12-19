namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps an occupant's health between two states. Create the edit before changing the occupant, then add it to the history.
    sealed class DungeonOccupantValuesEdit : WorldEdit
    {
        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonSpawn Occupant;
        int KeptMaxHealth;
        int KeptHealth;

        public DungeonOccupantValuesEdit(DungeonRun Run, DungeonFloor Floor, DungeonSpawn Occupant)
            : base("occupant health")
        {
            this.Run = Run;
            this.Floor = Floor;
            this.Occupant = Occupant;
            KeptMaxHealth = Occupant.Body.MaxHP;
            KeptHealth = Occupant.Body.CurrentHP;
        }

        internal override bool Switch()
        {
            if (!Run.HoldsFloor(Floor) || !Floor.Spawns.Contains(Occupant))
            {
                return false;
            }
            int CurrentMaxHealth = Occupant.Body.MaxHP;
            int CurrentHealth = Occupant.Body.CurrentHP;
            Occupant.Body.MaxHP = KeptMaxHealth;
            Occupant.Body.CurrentHP = KeptHealth;
            Occupant.HP = KeptHealth;
            KeptMaxHealth = CurrentMaxHealth;
            KeptHealth = CurrentHealth;
            return true;
        }
    }
}
