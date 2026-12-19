using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part's healing zone (PT_HEAL_ZONE x, y, z, width, depth at a tenth of world scale, SetHealZone): a box around Position in the part's cell,
    /// Width along X and Depth along Z, under Position's height. The game never turns it with the cell.
    /// </summary>
    public class DungeonHealZone
    {
        public readonly Vector3 Position;
        public readonly float Width;
        public readonly float Depth;

        public DungeonHealZone(Vector3 Position, float Width, float Depth)
        {
            this.Position = Position;
            this.Width = Width;
            this.Depth = Depth;
        }
    }
}
