namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds or removes a chest. Change the floor first, then add the edit: switching puts the chest back or takes it away again.
    sealed class DungeonChestPresenceEdit : WorldEdit
    {
        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonObject Chest;

        public DungeonChestPresenceEdit(DungeonRun Run, DungeonFloor Floor, DungeonObject Chest, string Label)
            : base(Label)
        {
            this.Run = Run;
            this.Floor = Floor;
            this.Chest = Chest;
        }

        internal override bool Switch()
        {
            if (!Run.HoldsFloor(Floor))
            {
                return false;
            }
            if (!Floor.Objects.Remove(Chest))
            {
                Floor.Objects.Add(Chest);
            }
            return true;
        }
    }
}
