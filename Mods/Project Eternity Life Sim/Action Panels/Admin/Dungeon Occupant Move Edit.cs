namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps the cell of a chest or an occupant between two cells. Create the edit before moving it, then add it to the history.
    sealed class DungeonOccupantMoveEdit : WorldEdit
    {
        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        // The moved chest, or null when an occupant moved.
        readonly DungeonObject Chest;
        // The moved occupant, or null when a chest moved.
        readonly DungeonSpawn Occupant;
        int KeptX;
        int KeptY;

        public DungeonOccupantMoveEdit(DungeonRun Run, DungeonFloor Floor, DungeonObject Chest, DungeonSpawn Occupant)
            : base("move")
        {
            this.Run = Run;
            this.Floor = Floor;
            this.Chest = Chest;
            this.Occupant = Occupant;
            if (Chest != null)
            {
                KeptX = Chest.X;
                KeptY = Chest.Y;
            }
            else
            {
                KeptX = Occupant.X;
                KeptY = Occupant.Y;
            }
        }

        internal override bool Switch()
        {
            if (!Run.HoldsFloor(Floor))
            {
                return false;
            }
            int CurrentX;
            int CurrentY;
            if (Chest != null)
            {
                CurrentX = Chest.X;
                CurrentY = Chest.Y;
                Chest.X = KeptX;
                Chest.Y = KeptY;
            }
            else
            {
                CurrentX = Occupant.X;
                CurrentY = Occupant.Y;
                Occupant.X = KeptX;
                Occupant.Y = KeptY;
                DungeonFloorTools.PlaceBody(Floor, Occupant);
            }
            KeptX = CurrentX;
            KeptY = CurrentY;
            return true;
        }
    }
}
