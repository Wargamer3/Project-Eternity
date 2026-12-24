using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A point where the line of the walls turns, or where one room, hall or theme ends and the next begins, in the floor's units.
    public sealed class DungeonWallCorner
    {
        public Vector2 Position;
        // The room the wall closes from here to the next corner, or -1 for a hall.
        public readonly int RoomId;
        // Whether two rooms, a room and a hall, or two themes meet there. The corner then stays on the line between them.
        public readonly bool IsJoint;
        // The corner of the cells it comes from, in cells.
        public readonly Point CellCorner;
        // That of the wall from here to the next corner.
        public readonly DungeonWallShape Shape;

        public DungeonWallCorner(Vector2 Position, int RoomId, bool IsJoint, Point CellCorner, DungeonWallShape Shape)
        {
            this.Position = Position;
            this.RoomId = RoomId;
            this.IsJoint = IsJoint;
            this.CellCorner = CellCorner;
            this.Shape = Shape;
        }
    }
}
