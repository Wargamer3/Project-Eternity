using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a creature still has to walk, and how fast. It can change under its feet at any time.
    /// </summary>
    public sealed class WalkedWay
    {
        // In the world. Empty while it stays where it is.
        public readonly List<Vector3> ListPoint;
        // In units per second.
        public float Speed;

        public WalkedWay()
        {
            ListPoint = new List<Vector3>();
        }
    }
}
