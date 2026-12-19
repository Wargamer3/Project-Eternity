using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Triangles of one material taken from a scanned tree, in the tree's space: a bark piece, a leaf card, or the part of a
    // lower detail level that belongs to one limb.
    public sealed class TreeMeshPiece
    {
        public readonly string MaterialName;
        public readonly bool IsLeaf;
        public readonly Vector3[] ArrayPositions;
        public readonly Vector3[] ArrayNormals;
        public readonly Vector2[] ArrayTexcoords;
        public readonly int[] ArrayIndices;
        public readonly Vector3 Center;

        public TreeMeshPiece(string MaterialName, bool IsLeaf, Vector3[] ArrayPositions, Vector3[] ArrayNormals, Vector2[] ArrayTexcoords, int[] ArrayIndices)
        {
            this.MaterialName = MaterialName;
            this.IsLeaf = IsLeaf;
            this.ArrayPositions = ArrayPositions;
            this.ArrayNormals = ArrayNormals;
            this.ArrayTexcoords = ArrayTexcoords;
            this.ArrayIndices = ArrayIndices;
            Vector3 Sum = Vector3.Zero;
            foreach (Vector3 Position in ArrayPositions)
            {
                Sum += Position;
            }
            Center = Sum / ArrayPositions.Length;
        }
    }
}
