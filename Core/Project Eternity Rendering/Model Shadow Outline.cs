using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// Which triangles of a mesh touch each other. The sides of a shadow only stand where a triangle that casts it touches one that doesn't.
    /// </summary>
    internal sealed class ModelShadowOutline
    {
        // The mesh's vertices the outline uses. Those at the same place moved by the same bones count as one.
        public readonly int[] ArraySourceVertex;
        // Three corners per triangle, as places in ArraySourceVertex.
        public readonly int[] ArrayCorner;
        // For the edge starting at each corner, the triangle on its other side; -1 for a border.
        public readonly int[] ArrayNeighbour;

        public ModelShadowOutline(int[] ArrayIndex, int[] ArrayMergedVertex)
        {
            ArrayCorner = new int[ArrayIndex.Length];
            ArrayNeighbour = new int[ArrayIndex.Length];
            List<int> ListSourceVertex = new List<int>();
            Dictionary<int, int> DicOutlineVertexBySource = new Dictionary<int, int>();
            for (int C = 0; C < ArrayIndex.Length; C++)
            {
                int SourceVertex = ArrayMergedVertex[ArrayIndex[C]];
                int OutlineVertex;
                if (!DicOutlineVertexBySource.TryGetValue(SourceVertex, out OutlineVertex))
                {
                    OutlineVertex = ListSourceVertex.Count;
                    ListSourceVertex.Add(SourceVertex);
                    DicOutlineVertexBySource.Add(SourceVertex, OutlineVertex);
                }

                ArrayCorner[C] = OutlineVertex;
                ArrayNeighbour[C] = -1;
            }

            ArraySourceVertex = ListSourceVertex.ToArray();

            // Each edge is paired once with an edge going the other way, so their two sides would have cancelled out.
            Dictionary<long, int> DicLoneCornerByEdge = new Dictionary<long, int>();
            for (int C = 0; C < ArrayCorner.Length; C++)
            {
                int NextCorner = GetNextCorner(C);
                long Edge = GetEdge(ArrayCorner[C], ArrayCorner[NextCorner]);
                long OppositeEdge = GetEdge(ArrayCorner[NextCorner], ArrayCorner[C]);
                int OppositeCorner;
                if (DicLoneCornerByEdge.TryGetValue(OppositeEdge, out OppositeCorner))
                {
                    ArrayNeighbour[C] = OppositeCorner / 3;
                    ArrayNeighbour[OppositeCorner] = C / 3;
                    DicLoneCornerByEdge.Remove(OppositeEdge);
                }
                else
                {
                    DicLoneCornerByEdge[Edge] = C;
                }
            }
        }

        public static int GetNextCorner(int Corner)
        {
            if (Corner % 3 == 2)
            {
                return Corner - 2;
            }

            return Corner + 1;
        }

        private static long GetEdge(int StartVertex, int EndVertex)
        {
            return ((long)StartVertex << 32) | (long)EndVertex;
        }
    }
}
