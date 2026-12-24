using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The triangles of a town part's shadow or shade model (CMapObject's shadow_frame and shade_frame), read once for each file: a piece for
    /// each node with a mesh, with the names of the node and of those above it, by which the part's objects are switched off.
    /// </summary>
    public class ScenePartMesh
    {
        private static readonly Dictionary<string, ScenePartMesh> DicMeshByPath = new Dictionary<string, ScenePartMesh>();

        /// <summary>
        /// The corners of each piece, three a triangle, in the part's space.
        /// </summary>
        public readonly List<Vector3[]> ListPieceCorner;

        /// <summary>
        /// The names each piece goes by, its node's and those above it, before "__".
        /// </summary>
        public readonly List<List<string>> ListPieceName;

        private ScenePartMesh(ModelRoot Root)
        {
            ListPieceCorner = new List<Vector3[]>();
            ListPieceName = new List<List<string>>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh != null)
                {
                    AddPiece(ActiveNode);
                }
            }
        }

        /// <summary>
        /// The mesh of the model at ModelPath, null when the file is not there.
        /// </summary>
        public static ScenePartMesh Get(string ModelPath)
        {
            ScenePartMesh Mesh;
            if (DicMeshByPath.TryGetValue(ModelPath, out Mesh))
            {
                return Mesh;
            }

            if (!File.Exists(ModelPath))
            {
                return null;
            }

            Mesh = new ScenePartMesh(ModelRoot.Load(ModelPath));
            DicMeshByPath.Add(ModelPath, Mesh);
            return Mesh;
        }

        private void AddPiece(Node MeshNode)
        {
            Matrix NodeWorld = ShadowMesh.ToXna(MeshNode.WorldMatrix);
            List<Vector3> ListCorner = new List<Vector3>();
            foreach (MeshPrimitive ActivePrimitive in MeshNode.Mesh.Primitives)
            {
                if (ActivePrimitive.DrawPrimitiveType != PrimitiveType.TRIANGLES)
                {
                    continue;
                }

                IList<System.Numerics.Vector3> ListPosition = ActivePrimitive.GetVertexAccessor("POSITION").AsVector3Array();
                IList<uint> ListIndex = ActivePrimitive.GetIndices();
                for (int I = 0; I < ListIndex.Count - ListIndex.Count % 3; ++I)
                {
                    System.Numerics.Vector3 Position = ListPosition[(int)ListIndex[I]];
                    ListCorner.Add(Vector3.Transform(new Vector3(Position.X, Position.Y, Position.Z), NodeWorld));
                }
            }

            List<string> ListName = new List<string>();
            for (Node NamedNode = MeshNode; NamedNode != null; NamedNode = NamedNode.VisualParent)
            {
                ListName.Add(DungeonCollisionMesh.GetBaseName(NamedNode.Name));
            }

            ListPieceCorner.Add(ListCorner.ToArray());
            ListPieceName.Add(ListName);
        }
    }
}
