using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The triangles of a SHADOW_MODEL (c04s.mds and the like), read from its glTF so they can be set where the pose puts them: the shadow
    /// volumes are built from them on the processor (the engine skins its models on the graphics card, out of reach). A part bound to a skin
    /// moves with its joints by their weights (VERTEX_ANIME), a part without one with the node that holds it.
    /// </summary>
    public class ShadowMesh
    {
        private const int JointsPerVertex = 4;

        /// <summary>
        /// How far a body's node may rest from the mesh's node of the same name and still carry it.
        /// </summary>
        private const float SameRestDistance = 0.01f;

        private readonly List<ShadowMeshPart> ListPart;
        private readonly int NodeCount;

        /// <summary>
        /// Each node's name, its parent's index (-1 for a root) and its matrix in its parent, in the file's order, a parent before its children.
        /// </summary>
        private readonly string[] ArrayNodeName;
        private readonly int[] ArrayNodeParent;
        private readonly Matrix[] ArrayNodeLocal;

        /// <summary>
        /// For each body the mesh followed, the body's node that carries each node of the mesh, or NoNode for one that hangs from its parent.
        /// </summary>
        private readonly Dictionary<CharacterModel, int[]> DicBodyNode;
        public const int NoNode = -1;

        /// <summary>
        /// A part of the mesh: its corners, its triangles (three indices each), the node it hangs from and, when skinned, four joint slots
        /// and weights per corner, with each slot's node and inverse bind matrix.
        /// </summary>
        private class ShadowMeshPart
        {
            public Vector3[] ArrayPosition;
            public int[] ArrayIndex;
            public int NodeIndex;
            public int[] ArrayJoint;
            public float[] ArrayWeight;
            public int[] ArrayJointNode;
            public Matrix[] ArrayInverseBind;
            public Vector3[] ArrayPosed;
        }

        public ShadowMesh(string ModelPath)
            : this(ModelRoot.Load(ModelPath))
        {
        }

        public ShadowMesh(ModelRoot Root)
        {
            ListPart = new List<ShadowMeshPart>();
            NodeCount = Root.LogicalNodes.Count;
            ArrayNodeName = new string[NodeCount];
            ArrayNodeParent = new int[NodeCount];
            ArrayNodeLocal = new Matrix[NodeCount];
            DicBodyNode = new Dictionary<CharacterModel, int[]>();
            for (int N = 0; N < NodeCount; ++N)
            {
                Node NamedNode = Root.LogicalNodes[N];
                ArrayNodeName[N] = NamedNode.Name;
                ArrayNodeParent[N] = NoNode;
                ArrayNodeLocal[N] = ToXna(NamedNode.LocalMatrix);
                if (NamedNode.VisualParent != null)
                {
                    ArrayNodeParent[N] = NamedNode.VisualParent.LogicalIndex;
                }
            }

            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Mesh == null)
                {
                    continue;
                }

                foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                {
                    if (ActivePrimitive.DrawPrimitiveType != PrimitiveType.TRIANGLES)
                    {
                        continue;
                    }

                    ListPart.Add(CreatePart(ActiveNode, ActivePrimitive));
                }
            }
        }

        /// <summary>
        /// How many triangles the mesh holds.
        /// </summary>
        public int TriangleCount
        {
            get
            {
                int Count = 0;
                foreach (ShadowMeshPart ActivePart in ListPart)
                {
                    Count += ActivePart.ArrayIndex.Length / 3;
                }

                return Count;
            }
        }

        private static ShadowMeshPart CreatePart(Node ActiveNode, MeshPrimitive ActivePrimitive)
        {
            ShadowMeshPart NewPart = new ShadowMeshPart();
            NewPart.NodeIndex = ActiveNode.LogicalIndex;

            IList<System.Numerics.Vector3> ListPosition = ActivePrimitive.GetVertexAccessor("POSITION").AsVector3Array();
            NewPart.ArrayPosition = new Vector3[ListPosition.Count];
            NewPart.ArrayPosed = new Vector3[ListPosition.Count];
            for (int V = 0; V < ListPosition.Count; ++V)
            {
                NewPart.ArrayPosition[V] = new Vector3(ListPosition[V].X, ListPosition[V].Y, ListPosition[V].Z);
            }

            IList<uint> ListIndex = ActivePrimitive.GetIndices();
            NewPart.ArrayIndex = new int[ListIndex.Count - ListIndex.Count % 3];
            for (int I = 0; I < NewPart.ArrayIndex.Length; ++I)
            {
                NewPart.ArrayIndex[I] = (int)ListIndex[I];
            }

            NewPart.ArrayJoint = null;
            NewPart.ArrayWeight = null;
            NewPart.ArrayJointNode = null;
            NewPart.ArrayInverseBind = null;
            Accessor JointAccessor = ActivePrimitive.GetVertexAccessor("JOINTS_0");
            Accessor WeightAccessor = ActivePrimitive.GetVertexAccessor("WEIGHTS_0");
            if (ActiveNode.Skin == null || JointAccessor == null || WeightAccessor == null)
            {
                return NewPart;
            }

            IList<System.Numerics.Vector4> ListJoint = JointAccessor.AsVector4Array();
            IList<System.Numerics.Vector4> ListWeight = WeightAccessor.AsVector4Array();
            NewPart.ArrayJoint = new int[ListPosition.Count * JointsPerVertex];
            NewPart.ArrayWeight = new float[ListPosition.Count * JointsPerVertex];
            for (int V = 0; V < ListPosition.Count; ++V)
            {
                NewPart.ArrayJoint[V * JointsPerVertex] = (int)ListJoint[V].X;
                NewPart.ArrayJoint[V * JointsPerVertex + 1] = (int)ListJoint[V].Y;
                NewPart.ArrayJoint[V * JointsPerVertex + 2] = (int)ListJoint[V].Z;
                NewPart.ArrayJoint[V * JointsPerVertex + 3] = (int)ListJoint[V].W;
                NewPart.ArrayWeight[V * JointsPerVertex] = ListWeight[V].X;
                NewPart.ArrayWeight[V * JointsPerVertex + 1] = ListWeight[V].Y;
                NewPart.ArrayWeight[V * JointsPerVertex + 2] = ListWeight[V].Z;
                NewPart.ArrayWeight[V * JointsPerVertex + 3] = ListWeight[V].W;
            }

            Skin ActiveSkin = ActiveNode.Skin;
            NewPart.ArrayJointNode = new int[ActiveSkin.JointsCount];
            NewPart.ArrayInverseBind = new Matrix[ActiveSkin.JointsCount];
            for (int J = 0; J < ActiveSkin.JointsCount; ++J)
            {
                NewPart.ArrayJointNode[J] = ActiveSkin.Joints[J].LogicalIndex;
                NewPart.ArrayInverseBind[J] = ToXna(ActiveSkin.InverseBindMatrices[J]);
            }

            return NewPart;
        }

        /// <summary>
        /// Adds the mesh's triangles, three corners each, as the posed model puts them, placed by World.
        /// </summary>
        public void AddTriangles(CharacterModel PosedModel, Matrix World, List<Vector3> ListCorner)
        {
            Matrix[] ArrayNodeWorld = new Matrix[NodeCount];
            for (int N = 0; N < NodeCount; ++N)
            {
                ArrayNodeWorld[N] = PosedModel.GetNodeMatrix(N) * World;
            }

            AddTriangles(ArrayNodeWorld, ListCorner);
        }

        /// <summary>
        /// Adds the mesh's triangles, three corners each, carried by the posed body it is the shadow of, placed by World: the motions a scene
        /// lends a character come without its shadow model, whose joints rest where the body's do. A node the body lacks, or has elsewhere,
        /// hangs from its parent as the file has it.
        /// </summary>
        public void AddTrianglesOnBody(CharacterModel PosedBody, Matrix World, List<Vector3> ListCorner)
        {
            int[] ArrayBodyNode;
            if (!DicBodyNode.TryGetValue(PosedBody, out ArrayBodyNode))
            {
                ArrayBodyNode = FindBodyNodes(PosedBody);
                DicBodyNode.Add(PosedBody, ArrayBodyNode);
            }

            Matrix[] ArrayBodyMatrix = new Matrix[NodeCount];
            for (int N = 0; N < NodeCount; ++N)
            {
                if (ArrayBodyNode[N] != NoNode)
                {
                    ArrayBodyMatrix[N] = PosedBody.GetNodeMatrix(ArrayBodyNode[N]);
                }
            }

            AddTrianglesOnBody(ArrayBodyNode, ArrayBodyMatrix, World, ListCorner);
        }

        /// <summary>
        /// The same with the nodes FindBodyNodes gave: ArrayBodyMatrix holds, for each node of the mesh a body's node carries, where that one is in the
        /// posed body's space.
        /// </summary>
        public void AddTrianglesOnBody(int[] ArrayBodyNode, Matrix[] ArrayBodyMatrix, Matrix World, List<Vector3> ListCorner)
        {
            Matrix[] ArrayNodeWorld = new Matrix[NodeCount];
            for (int N = 0; N < NodeCount; ++N)
            {
                if (ArrayBodyNode[N] != NoNode)
                {
                    ArrayNodeWorld[N] = ArrayBodyMatrix[N] * World;
                }
                else if (ArrayNodeParent[N] != NoNode)
                {
                    ArrayNodeWorld[N] = ArrayNodeLocal[N] * ArrayNodeWorld[ArrayNodeParent[N]];
                }
                else
                {
                    ArrayNodeWorld[N] = ArrayNodeLocal[N] * World;
                }
            }

            AddTriangles(ArrayNodeWorld, ListCorner);
        }

        /// <summary>
        /// For each node of the mesh, the node of a body that carries it, the body's nodes given by their names and their matrices at rest in the
        /// body's space.
        /// </summary>
        public int[] FindBodyNodes(List<string> ListBodyNodeName, List<Matrix> ListBodyRest)
        {
            int[] ArrayBodyNode = new int[NodeCount];
            Matrix[] ArrayRest = GetRestMatrices();
            for (int N = 0; N < NodeCount; ++N)
            {
                ArrayBodyNode[N] = NoNode;
                int BodyNode = NoNode;
                if (ArrayNodeName[N] != null)
                {
                    BodyNode = ListBodyNodeName.IndexOf(ArrayNodeName[N]);
                }

                if (BodyNode != NoNode && IsSameRest(ArrayRest[N], ListBodyRest[BodyNode]))
                {
                    ArrayBodyNode[N] = BodyNode;
                }
            }

            return ArrayBodyNode;
        }

        private Matrix[] GetRestMatrices()
        {
            Matrix[] ArrayRest = new Matrix[NodeCount];
            for (int N = 0; N < NodeCount; ++N)
            {
                ArrayRest[N] = ArrayNodeLocal[N];
                if (ArrayNodeParent[N] != NoNode)
                {
                    ArrayRest[N] *= ArrayRest[ArrayNodeParent[N]];
                }
            }

            return ArrayRest;
        }

        private int[] FindBodyNodes(CharacterModel Body)
        {
            int[] ArrayBodyNode = new int[NodeCount];
            Matrix[] ArrayRest = GetRestMatrices();
            for (int N = 0; N < NodeCount; ++N)
            {
                ArrayBodyNode[N] = NoNode;
                if (ArrayNodeName[N] == null)
                {
                    continue;
                }

                int BodyNode = Body.GetNodeIndex(ArrayNodeName[N]);
                if (BodyNode != NoNode && IsSameRest(ArrayRest[N], Body.GetRestNodeMatrix(BodyNode)))
                {
                    ArrayBodyNode[N] = BodyNode;
                }
            }

            return ArrayBodyNode;
        }

        private static bool IsSameRest(Matrix First, Matrix Second)
        {
            return Vector3.Distance(First.Translation, Second.Translation) < SameRestDistance && Vector3.Distance(First.Right, Second.Right) < SameRestDistance
                && Vector3.Distance(First.Up, Second.Up) < SameRestDistance && Vector3.Distance(First.Backward, Second.Backward) < SameRestDistance;
        }

        /// <summary>
        /// Adds the mesh's triangles, three corners each, with each node of its file where ArrayNodeWorld puts it.
        /// </summary>
        public void AddTriangles(Matrix[] ArrayNodeWorld, List<Vector3> ListCorner)
        {
            foreach (ShadowMeshPart ActivePart in ListPart)
            {
                PosePart(ActivePart, ArrayNodeWorld);
                for (int I = 0; I < ActivePart.ArrayIndex.Length; ++I)
                {
                    ListCorner.Add(ActivePart.ArrayPosed[ActivePart.ArrayIndex[I]]);
                }
            }
        }

        /// <summary>
        /// Each corner of a part where its joints by their weights, or its node, put it.
        /// </summary>
        private static void PosePart(ShadowMeshPart ActivePart, Matrix[] ArrayNodeWorld)
        {
            if (ActivePart.ArrayJoint == null)
            {
                Matrix NodeWorld = ArrayNodeWorld[ActivePart.NodeIndex];
                for (int V = 0; V < ActivePart.ArrayPosition.Length; ++V)
                {
                    ActivePart.ArrayPosed[V] = Vector3.Transform(ActivePart.ArrayPosition[V], NodeWorld);
                }

                return;
            }

            Matrix[] ArraySlot = new Matrix[ActivePart.ArrayJointNode.Length];
            for (int J = 0; J < ArraySlot.Length; ++J)
            {
                ArraySlot[J] = ActivePart.ArrayInverseBind[J] * ArrayNodeWorld[ActivePart.ArrayJointNode[J]];
            }

            for (int V = 0; V < ActivePart.ArrayPosition.Length; ++V)
            {
                Vector3 Posed = Vector3.Zero;
                for (int W = 0; W < JointsPerVertex; ++W)
                {
                    float Weight = ActivePart.ArrayWeight[V * JointsPerVertex + W];
                    int Slot = ActivePart.ArrayJoint[V * JointsPerVertex + W];
                    if (Weight <= 0f || Slot < 0 || Slot >= ArraySlot.Length)
                    {
                        continue;
                    }

                    Posed += Vector3.Transform(ActivePart.ArrayPosition[V], ArraySlot[Slot]) * Weight;
                }

                ActivePart.ArrayPosed[V] = Posed;
            }
        }

        public static Matrix ToXna(System.Numerics.Matrix4x4 Source)
        {
            return new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
        }
    }
}
