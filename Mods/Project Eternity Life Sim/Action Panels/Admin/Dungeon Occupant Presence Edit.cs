namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds or removes a monster, captive or explorer. Change the floor first, then add the edit. The dungeon drops the mind of a removed
    // monster and gives one back when it returns.
    sealed class DungeonOccupantPresenceEdit : WorldEdit
    {
        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonSpawn Occupant;

        public DungeonOccupantPresenceEdit(DungeonRun Run, DungeonFloor Floor, DungeonSpawn Occupant, string Label)
            : base(Label)
        {
            this.Run = Run;
            this.Floor = Floor;
            this.Occupant = Occupant;
        }

        internal override bool Switch()
        {
            if (!Run.HoldsFloor(Floor))
            {
                return false;
            }
            if (!Floor.Spawns.Remove(Occupant))
            {
                Floor.Spawns.Add(Occupant);
            }
            return true;
        }
    }
}
