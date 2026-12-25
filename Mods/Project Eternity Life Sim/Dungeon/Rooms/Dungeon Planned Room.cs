namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A room drawn by hand that a floor is to have, before anything is dug.
    public sealed class DungeonPlannedRoom
    {
        public readonly DungeonRoomKind Kind;
        public readonly DungeonPurpose Purpose;
        // Turned the way it goes on that floor.
        public readonly DungeonRoomDrawing Drawing;

        public DungeonPlannedRoom(DungeonRoomKind Kind, DungeonPurpose Purpose, DungeonRoomDrawing Drawing)
        {
            this.Kind = Kind;
            this.Purpose = Purpose;
            this.Drawing = Drawing;
        }
    }
}
