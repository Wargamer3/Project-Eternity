using System.Collections.Generic;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A piece of Dran's floor while it stands: its fall breaks it into frames of two materials each, forty draws for a piece that does not
    /// move, so its meshes are joined where the fall starts from.
    /// </summary>
    public static class StandingPieceMesh
    {
        private const string PositionName = "POSITION";
        private const string NormalName = "NORMAL";
        private const string ColorName = "COLOR_0";
        private const string TextureName = "TEXCOORD_0";
        private const string BaseColorName = "BaseColor";

        /// <summary>
        /// Joins the meshes of each picture, posed at the start of the motion. The export blends the materials for the fade that ends the fall;
        /// the pieces' picture has no transparent texel, so the joined ones are opaque.
        /// </summary>
        public static void Join(ModelRoot Root, int Motion)
        {
            Animation FallMotion = Root.LogicalAnimations[Motion];
            List<Node> ListMeshNode = new List<Node>();
            List<Texture> ListTexture = new List<Texture>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh == null)
                {
                    continue;
                }

                ListMeshNode.Add(ActiveNode);
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    Texture ActiveTexture = GetTexture(ActivePrimitive);
                    if (!ListTexture.Contains(ActiveTexture))
                    {
                        ListTexture.Add(ActiveTexture);
                    }
                }
            }

            Mesh JoinedMesh = Root.CreateMesh();
            foreach (Texture ActiveTexture in ListTexture)
            {
                AddPrimitive(Root, JoinedMesh, ListMeshNode, ActiveTexture, FallMotion);
            }

            foreach (Node ActiveNode in ListMeshNode)
            {
                ActiveNode.Mesh = null;
            }

            Root.DefaultScene.CreateNode().Mesh = JoinedMesh;
        }

        private static Texture GetTexture(MeshPrimitive ActivePrimitive)
        {
            return ActivePrimitive.Material.FindChannel(BaseColorName).Value.Texture;
        }

        private static void AddPrimitive(ModelRoot Root, Mesh JoinedMesh, List<Node> ListMeshNode, Texture JoinedTexture, Animation FallMotion)
        {
            List<System.Numerics.Vector3> ListPosition = new List<System.Numerics.Vector3>();
            List<System.Numerics.Vector3> ListNormal = new List<System.Numerics.Vector3>();
            List<System.Numerics.Vector4> ListColor = new List<System.Numerics.Vector4>();
            List<System.Numerics.Vector2> ListTextureCoordinate = new List<System.Numerics.Vector2>();
            List<int> ListIndex = new List<int>();
            Material FirstMaterial = null;
            foreach (Node ActiveNode in ListMeshNode)
            {
                System.Numerics.Matrix4x4 NodeWorld = ActiveNode.GetWorldMatrix(FallMotion, 0f);
                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    if (GetTexture(ActivePrimitive) != JoinedTexture)
                    {
                        continue;
                    }

                    if (FirstMaterial == null)
                    {
                        FirstMaterial = ActivePrimitive.Material;
                    }

                    int FirstVertex = ListPosition.Count;
                    foreach (System.Numerics.Vector3 ActivePosition in ActivePrimitive.GetVertexAccessor(PositionName).AsVector3Array())
                    {
                        ListPosition.Add(System.Numerics.Vector3.Transform(ActivePosition, NodeWorld));
                    }

                    foreach (System.Numerics.Vector3 ActiveNormal in ActivePrimitive.GetVertexAccessor(NormalName).AsVector3Array())
                    {
                        ListNormal.Add(System.Numerics.Vector3.Normalize(System.Numerics.Vector3.TransformNormal(ActiveNormal, NodeWorld)));
                    }

                    ListColor.AddRange(ActivePrimitive.GetVertexAccessor(ColorName).AsColorArray());
                    ListTextureCoordinate.AddRange(ActivePrimitive.GetVertexAccessor(TextureName).AsVector2Array());
                    foreach (uint ActiveIndex in ActivePrimitive.GetIndices())
                    {
                        ListIndex.Add(FirstVertex + (int)ActiveIndex);
                    }
                }
            }

            // The fall's motions fade the frames' own materials.
            Material JoinedMaterial = Root.CreateMaterial(FirstMaterial.Name);
            JoinedMaterial.InitializePBRMetallicRoughness();
            JoinedMaterial.FindChannel(BaseColorName).Value.SetTexture(0, JoinedTexture);
            JoinedMaterial.DoubleSided = FirstMaterial.DoubleSided;

            MeshPrimitive JoinedPrimitive = JoinedMesh.CreatePrimitive();
            JoinedPrimitive.Material = JoinedMaterial;
            JoinedPrimitive.WithVertexAccessor(PositionName, ListPosition);
            JoinedPrimitive.WithVertexAccessor(NormalName, ListNormal);
            JoinedPrimitive.WithVertexAccessor(ColorName, ListColor);
            JoinedPrimitive.WithVertexAccessor(TextureName, ListTextureCoordinate);
            JoinedPrimitive.WithIndicesAccessor(PrimitiveType.TRIANGLES, ListIndex);
        }
    }
}
