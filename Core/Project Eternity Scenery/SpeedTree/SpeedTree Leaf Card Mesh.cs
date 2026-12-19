using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The leaf mesh a card draws (SpeedTreeRT's 0x20-byte SMesh, 82883708): the mesh's positions grown by the larger side of its leaf texture,
    /// its texture coordinates, moved into the card's texture region when the composite map gives one (82881508), its normals, binormals and tangents,
    /// and the mesh's own indices.
    /// </summary>
    public sealed class SpeedTreeLeafCardMesh
    {
        public readonly List<Vector3> ListPosition;
        public readonly List<Vector2> ListTexcoord;
        public readonly List<Vector3> ListNormal;
        public readonly List<Vector3> ListBinormal;
        public readonly List<Vector3> ListTangent;
        public readonly List<int> ListIndex;

        public SpeedTreeLeafCardMesh(SpeedTreeLeafMesh SourceMesh, float Scale)
        {
            ListPosition = new List<Vector3>();
            ListTexcoord = new List<Vector2>();
            ListNormal = new List<Vector3>();
            ListBinormal = new List<Vector3>();
            ListTangent = new List<Vector3>();
            ListIndex = SourceMesh.ListIndex;
            foreach (SpeedTreeLeafMeshVertex SourceVertex in SourceMesh.ListVertex)
            {
                ListPosition.Add(new Vector3(SourceVertex.Position.X * Scale, SourceVertex.Position.Y * Scale, SourceVertex.Position.Z * Scale));
                ListTexcoord.Add(SourceVertex.Texcoord);
                ListNormal.Add(SourceVertex.Normal);
                ListBinormal.Add(SourceVertex.Binormal);
                ListTangent.Add(SourceVertex.Tangent);
            }
        }

        /// <summary>
        /// A card's own copy of its choice's mesh, as each card of a level gets one (82883708); the indices stay shared.
        /// </summary>
        public SpeedTreeLeafCardMesh(SpeedTreeLeafCardMesh SourceMesh)
        {
            ListPosition = new List<Vector3>(SourceMesh.ListPosition);
            ListTexcoord = new List<Vector2>(SourceMesh.ListTexcoord);
            ListNormal = new List<Vector3>(SourceMesh.ListNormal);
            ListBinormal = new List<Vector3>(SourceMesh.ListBinormal);
            ListTangent = new List<Vector3>(SourceMesh.ListTangent);
            ListIndex = SourceMesh.ListIndex;
        }

        /// <summary>
        /// Tilts the mesh as the game fetches the leaves (82881868): each vertex of the SPT mesh grown by Scale, the larger side of the card,
        /// then turned by Rotation with its normal, binormal and tangent. The texture coordinates and indices stay.
        /// </summary>
        public void Pose(SpeedTreeLeafMesh SourceMesh, float Scale, SpeedTreeMatrix3 Rotation)
        {
            for (int V = 0; V < ListPosition.Count; ++V)
            {
                SpeedTreeLeafMeshVertex SourceVertex = SourceMesh.ListVertex[V];
                Vector3 GrownPosition = new Vector3(SourceVertex.Position.X * Scale, SourceVertex.Position.Y * Scale, SourceVertex.Position.Z * Scale);
                ListPosition[V] = Rotation.TransformRow(GrownPosition);
                ListNormal[V] = Rotation.TransformRow(SourceVertex.Normal);
                ListBinormal[V] = Rotation.TransformRow(SourceVertex.Binormal);
                ListTangent[V] = Rotation.TransformRow(SourceVertex.Tangent);
            }
        }

        /// <summary>
        /// Moves the texture coordinates into the card's corners (82881508): U from the third corner to the first, the other way round for a texture's second choice,
        /// and V between the first and third corner.
        /// </summary>
        public void MapTexcoordsToCard(Vector2[] ArrayCardTexcoord, bool IsSecondChoice)
        {
            Vector2 FirstCorner = ArrayCardTexcoord[0];
            Vector2 ThirdCorner = ArrayCardTexcoord[2];
            float StartU = ThirdCorner.X;
            float EndU = FirstCorner.X;
            if (IsSecondChoice)
            {
                StartU = FirstCorner.X;
                EndU = ThirdCorner.X;
            }

            for (int V = 0; V < ListTexcoord.Count; ++V)
            {
                Vector2 MeshTexcoord = ListTexcoord[V];
                float MappedU = (EndU - StartU) * MeshTexcoord.X + StartU;
                float MappedV = (FirstCorner.Y - ThirdCorner.Y) * MeshTexcoord.Y + ThirdCorner.Y;
                ListTexcoord[V] = new Vector2(MappedU, MappedV);
            }
        }
    }
}
