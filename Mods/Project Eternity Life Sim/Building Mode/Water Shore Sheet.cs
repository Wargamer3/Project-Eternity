using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles of one body's sheet that follows its wet ground. Neighboring triangles share their corners, so each corner's surface,
    // flow, look and depth, which take several lookups along the bodies' courses, are found once.
    internal sealed class WaterShoreSheet
    {
        readonly IList<WaterVolume> Volumes;
        readonly WaterVolume Volume;
        readonly HeightField Ground;
        internal readonly List<WaterVertex> ListVertices;
        internal readonly List<int> ListIndices;
        readonly Dictionary<Vector2, int> DicVertexIndexByPosition;

        internal WaterShoreSheet(IList<WaterVolume> Volumes, WaterVolume Volume, HeightField Ground)
        {
            this.Volumes = Volumes;
            this.Volume = Volume;
            this.Ground = Ground;
            ListVertices = new List<WaterVertex>();
            ListIndices = new List<int>();
            DicVertexIndexByPosition = new Dictionary<Vector2, int>();
        }

        internal void AddTriangle(Vector2 A, Vector2 B, Vector2 C)
        {
            ListIndices.Add(ShareCorner(A));
            ListIndices.Add(ShareCorner(B));
            ListIndices.Add(ShareCorner(C));
        }

        // The index of the corner at the position, added the first time a triangle uses it.
        int ShareCorner(Vector2 Position)
        {
            if (!DicVertexIndexByPosition.TryGetValue(Position, out int VertexIndex))
            {
                VertexIndex = ListVertices.Count;
                ListVertices.Add(WaterMesh.CreateShoreVertex(Volumes, Volume, Ground, Position));
                DicVertexIndexByPosition.Add(Position, VertexIndex);
            }

            return VertexIndex;
        }
    }
}
