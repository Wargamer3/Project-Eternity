using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // A branch that grows from the trunk of a scanned tree, with every piece and leaf card hanging from it, at each detail level.
    public sealed class TreeLimb
    {
        // Where the branch meets the trunk, in its tree's space.
        public readonly Vector3 Attach;
        // How far the bark of the branch's first piece sits from that piece's axis, as a median.
        public readonly float Radius;
        public readonly List<TreeMeshPiece>[] ArrayLevelPieces;

        public TreeLimb(Vector3 Attach, float Radius, int LevelCount)
        {
            this.Attach = Attach;
            this.Radius = Radius;
            ArrayLevelPieces = new List<TreeMeshPiece>[LevelCount];
            for (int L = 0; L < LevelCount; L++)
            {
                ArrayLevelPieces[L] = new List<TreeMeshPiece>();
            }
        }
    }
}
