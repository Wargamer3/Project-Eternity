using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // A bark piece or a leaf card of a kitbashed tree's first level, in the tree's final space, kept whole so the card level can bake
    // it into a branch's cards or keep it as it is.
    public sealed class TreeBakePiece
    {
        public readonly string MaterialName;
        public readonly bool IsLeaf;
        public readonly Vector3[] ArrayPositions;
        public readonly Vector3[] ArrayNormals;
        public readonly Vector2[] ArrayTexcoords;
        public readonly Vector4[] ArrayWind;
        public readonly int[] ArrayIndices;
        // The limb it hangs from, numbered in the order the limbs were placed, or -1 for the trunk and its roots.
        public readonly int Limb;
        public Vector3 LimbAttach;
        public readonly float LimbPhase;
        public Vector3 Center;
        public Vector3 Lowest;
        public Vector3 Highest;

        public TreeBakePiece(string MaterialName, bool IsLeaf, Vector3[] ArrayPositions, Vector3[] ArrayNormals, Vector2[] ArrayTexcoords, Vector4[] ArrayWind, int[] ArrayIndices,
            int Limb, Vector3 LimbAttach, float LimbPhase)
        {
            this.MaterialName = MaterialName;
            this.IsLeaf = IsLeaf;
            this.ArrayPositions = ArrayPositions;
            this.ArrayNormals = ArrayNormals;
            this.ArrayTexcoords = ArrayTexcoords;
            this.ArrayWind = ArrayWind;
            this.ArrayIndices = ArrayIndices;
            this.Limb = Limb;
            this.LimbAttach = LimbAttach;
            this.LimbPhase = LimbPhase;
            Measure();
        }

        // Moves and scales the piece with the rest of the tree, its wind's distances too.
        public void Normalize(Vector3 Shift, float Scale)
        {
            for (int P = 0; P < ArrayPositions.Length; P++)
            {
                ArrayPositions[P] = (ArrayPositions[P] + Shift) * Scale;
                Vector4 Wind = ArrayWind[P];
                ArrayWind[P] = new Vector4(Wind.X * Scale, Wind.Y, Wind.Z * Scale, Wind.W);
            }
            LimbAttach = (LimbAttach + Shift) * Scale;
            Measure();
        }

        // The length of the box around the piece's diagonal.
        public float GetSize()
        {
            return Vector3.Distance(Lowest, Highest);
        }

        void Measure()
        {
            Vector3 Sum = Vector3.Zero;
            Lowest = new Vector3(float.MaxValue);
            Highest = new Vector3(float.MinValue);
            foreach (Vector3 Position in ArrayPositions)
            {
                Sum += Position;
                Lowest = Vector3.Min(Lowest, Position);
                Highest = Vector3.Max(Highest, Position);
            }
            Center = Sum / Math.Max(1, ArrayPositions.Length);
        }
    }
}
