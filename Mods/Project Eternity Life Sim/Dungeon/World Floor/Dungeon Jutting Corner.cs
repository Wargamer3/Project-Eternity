using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where two walls meet around a corner of rock, seen from the open, in the floor's units.
    public sealed class DungeonJuttingCorner
    {
        public readonly Vector2 Position;
        // Away from the rock, half way between the fronts of the two walls.
        public readonly Vector2 Facing;
        // The top of the higher wall.
        public readonly float Top;
        // Whether a room and a hall, or two rooms, meet there.
        public readonly bool IsMouth;
        public readonly int GroupIndex;

        public DungeonJuttingCorner(Vector2 Position, Vector2 Facing, float Top, bool IsMouth, int GroupIndex)
        {
            this.Position = Position;
            this.Facing = Facing;
            this.Top = Top;
            this.IsMouth = IsMouth;
            this.GroupIndex = GroupIndex;
        }
    }
}
