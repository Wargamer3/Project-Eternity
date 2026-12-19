using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One Atla ball of a floor (CDungeonMap's atra): where it lies, its bob, the line of the dungeon's Atla table it holds (atra_no), and
    /// whether it is still there (used).
    /// </summary>
    public class DungeonAtlaBall
    {
        public readonly Vector3 Position;
        public readonly int AtlaNumber;
        public readonly List<CollisionTriangle> ListCollisionTriangle;
        public float Phase;
        public bool IsUsed;

        public DungeonAtlaBall(Vector3 Position, int AtlaNumber)
        {
            this.Position = Position;
            this.AtlaNumber = AtlaNumber;
            ListCollisionTriangle = new List<CollisionTriangle>();
            Phase = 0f;
            IsUsed = true;
        }
    }
}
