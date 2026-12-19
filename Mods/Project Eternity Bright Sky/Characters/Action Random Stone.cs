using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the floor's twelve random stones (CAutoMapGen::random_stone, the map part obj01): where it stands, the turn it was set down
    /// with, and the collision triangles of its rnd_obj01-a piece while they block (they go once the stone is lifted or kicked). A broken
    /// stone is moved 1000 under the floor, as CPot does, and no longer drawn.
    /// </summary>
    public class ActionRandomStone
    {
        public Vector3 Position;
        public float Facing;
        public bool IsBroken;
        public List<CollisionTriangle> ListCollisionTriangle;

        public ActionRandomStone()
        {
            Position = Vector3.Zero;
            Facing = 0f;
            IsBroken = false;
            ListCollisionTriangle = null;
        }
    }
}
