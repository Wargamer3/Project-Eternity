using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What one MoveCheck found (the game's MoveCheckInfo, with the position it gives back): where the character ends, whether its ray met a
    /// surface, the ground the foot probe found under it and whether it stands on it, and what that ground is made of. One instance is filled
    /// again by every call.
    /// </summary>
    public class DungeonMoveInfo
    {
        /// <summary>
        /// Where the move ends (out_pos).
        /// </summary>
        public Vector3 Position;

        /// <summary>
        /// The move's ray met a polygon, wall or ground (MoveCheck's return value).
        /// </summary>
        public bool IsSurfaceHit;

        /// <summary>
        /// The foot probe met a polygon under the move (ground_found); GroundPoint is where.
        /// </summary>
        public bool IsGroundFound;

        /// <summary>
        /// The character stands on the ground it found (landed): the move ends on GroundPoint.
        /// </summary>
        public bool IsLanded;

        public Vector3 GroundPoint;

        /// <summary>
        /// How far up the normal of that ground points, 1 on a flat one (ground_poly's normal).
        /// </summary>
        public float GroundLevel;

        /// <summary>
        /// The first step sounds and ground kind other than 0 among the polygons the foot probe went through, nearest first (GetFootPoly).
        /// </summary>
        public int FootSound;

        public int GroundKind;

        public DungeonMoveInfo()
        {
            Position = Vector3.Zero;
            GroundPoint = Vector3.Zero;
            GroundLevel = 1f;
        }
    }
}
