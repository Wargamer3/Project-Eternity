namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps a chest's gold and opened state between two states. Create the edit before changing the chest, then add it to the history.
    sealed class DungeonChestValuesEdit : WorldEdit
    {
        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonObject Chest;
        int KeptGold;
        bool KeptOpened;

        public DungeonChestValuesEdit(DungeonRun Run, DungeonFloor Floor, DungeonObject Chest)
            : base("chest contents")
        {
            this.Run = Run;
            this.Floor = Floor;
            this.Chest = Chest;
            KeptGold = Chest.Gold;
            KeptOpened = Chest.Opened;
        }

        internal override bool Switch()
        {
            if (!Run.HoldsFloor(Floor) || !Floor.Objects.Contains(Chest))
            {
                return false;
            }
            int CurrentGold = Chest.Gold;
            bool CurrentOpened = Chest.Opened;
            Chest.Gold = KeptGold;
            Chest.Opened = KeptOpened;
            KeptGold = CurrentGold;
            KeptOpened = CurrentOpened;
            return true;
        }
    }
}
