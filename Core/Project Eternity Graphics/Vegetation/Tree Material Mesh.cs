using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Every triangle of one material at one detail level of a kitbashed tree.
    public sealed class TreeMaterialMesh
    {
        public readonly string MaterialName;
        public readonly List<Vector3> ListPositions;
        public readonly List<Vector3> ListNormals;
        public readonly List<Vector2> ListTexcoords;
        // Each vertex's TreeWind values.
        public readonly List<Vector4> ListWind;
        public readonly List<int> ListIndices;

        public TreeMaterialMesh(string MaterialName)
        {
            this.MaterialName = MaterialName;
            ListPositions = new List<Vector3>();
            ListNormals = new List<Vector3>();
            ListTexcoords = new List<Vector2>();
            ListWind = new List<Vector4>();
            ListIndices = new List<int>();
        }
    }
}
