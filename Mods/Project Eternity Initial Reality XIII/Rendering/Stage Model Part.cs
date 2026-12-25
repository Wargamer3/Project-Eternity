using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Schema2;
using PrimitiveType = Microsoft.Xna.Framework.Graphics.PrimitiveType;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The triangles of a model that share a material.
    /// </summary>
    public sealed class StageModelPart
    {
        private readonly GraphicsDevice Device;
        private readonly VertexBuffer PartVertexBuffer;
        private readonly IndexBuffer PartIndexBuffer;
        private readonly int TriangleCount;

        public readonly StageMaterial DrawMaterial;
        // The place in the bones of the model of the one a part without a skin follows.
        public readonly int BoneIndex;
        public readonly string Name;
        // Its own look is never seen: only an effect that names it draws it.
        public readonly bool IsOnlyInEffects;
        // Where the part stands around its bone.
        public readonly BoundingSphere Bounds;

        /// <summary>
        /// FirstBone is the place of the part's own bones in the bones of the model; a part without a skin follows that one alone.
        /// </summary>
        public StageModelPart(GraphicsDevice Device, Node MeshNode, MeshPrimitive Triangles, StageMaterial DrawMaterial, int FirstBone)
        {
            this.Device = Device;
            Name = MeshNode.Name;
            IsOnlyInEffects = MeshNode.Extras != null && MeshNode.Extras["OnlyInEffects"] != null;
            this.DrawMaterial = DrawMaterial;
            BoneIndex = FirstBone;
            StageModelVertex[] ArrayVertex = ReadVertices(Triangles, FirstBone);
            uint[] ArrayIndex = new List<uint>(Triangles.GetIndices()).ToArray();
            TriangleCount = ArrayIndex.Length / 3;
            PartVertexBuffer = new VertexBuffer(Device, StageModelVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
            PartVertexBuffer.SetData(ArrayVertex);
            PartIndexBuffer = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
            PartIndexBuffer.SetData(ArrayIndex);

            List<Vector3> ListPosition = new List<Vector3>();
            foreach (StageModelVertex PartVertex in ArrayVertex)
            {
                ListPosition.Add(PartVertex.Position);
            }

            Bounds = BoundingSphere.CreateFromPoints(ListPosition);
        }

        private static StageModelVertex[] ReadVertices(MeshPrimitive Triangles, int FirstBone)
        {
            IList<System.Numerics.Vector3> ListPosition = Triangles.GetVertexAccessor("POSITION").AsVector3Array();
            IList<System.Numerics.Vector3> ListNormal = Triangles.GetVertexAccessor("NORMAL").AsVector3Array();
            IList<System.Numerics.Vector4> ListTangent = ReadVectors(Triangles, "TANGENT", new System.Numerics.Vector4(1, 0, 0, 1));
            IList<System.Numerics.Vector4> ListLight = ReadVectors(Triangles, "_LIGHT", System.Numerics.Vector4.One);
            IList<System.Numerics.Vector4> ListJoint = ReadVectors(Triangles, "JOINTS_0", System.Numerics.Vector4.Zero);
            IList<System.Numerics.Vector4> ListWeight = ReadVectors(Triangles, "WEIGHTS_0", new System.Numerics.Vector4(1, 0, 0, 0));
            IList<System.Numerics.Vector2> ListFirstUv = ReadUvs(Triangles, "TEXCOORD_0");
            IList<System.Numerics.Vector2> ListSecondUv = ReadUvs(Triangles, "TEXCOORD_1");
            IList<System.Numerics.Vector2> ListThirdUv = ReadUvs(Triangles, "TEXCOORD_2");
            IList<System.Numerics.Vector2> ListPuddleUv = ReadUvs(Triangles, "TEXCOORD_3");
            IList<float> ListRain = ReadNumbers(Triangles, "_RAIN", 1);
            IList<float> ListDirt = ReadNumbers(Triangles, "_DIRT", 0);

            StageModelVertex[] ArrayVertex = new StageModelVertex[ListPosition.Count];
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V].Position = new Vector3(ListPosition[V].X, ListPosition[V].Y, ListPosition[V].Z);
                ArrayVertex[V].Normal = new Vector3(ListNormal[V].X, ListNormal[V].Y, ListNormal[V].Z);
                ArrayVertex[V].Tangent = new Vector4(ListTangent[V].X, ListTangent[V].Y, ListTangent[V].Z, ListTangent[V].W);
                ArrayVertex[V].Light = new Vector4(ListLight[V].X, ListLight[V].Y, ListLight[V].Z, ListLight[V].W);
                ArrayVertex[V].FirstUv = new Vector4(ListFirstUv[V].X, ListFirstUv[V].Y, ListSecondUv[V].X, ListSecondUv[V].Y);
                ArrayVertex[V].LastUv = new Vector3(ListThirdUv[V].X, ListThirdUv[V].Y, ListDirt[V]);
                ArrayVertex[V].RainUv = new Vector3(ListPuddleUv[V].X, ListPuddleUv[V].Y, ListRain[V]);
                ArrayVertex[V].Joints = new Byte4(ListJoint[V].X + FirstBone, ListJoint[V].Y + FirstBone, ListJoint[V].Z + FirstBone, ListJoint[V].W + FirstBone);
                ArrayVertex[V].Weights = new Vector4(ListWeight[V].X, ListWeight[V].Y, ListWeight[V].Z, ListWeight[V].W);
            }

            return ArrayVertex;
        }

        private static IList<System.Numerics.Vector4> ReadVectors(MeshPrimitive Triangles, string Name, System.Numerics.Vector4 MissingValue)
        {
            Accessor VertexValues = Triangles.GetVertexAccessor(Name);
            if (VertexValues != null)
            {
                return VertexValues.AsVector4Array();
            }

            System.Numerics.Vector4[] ArrayValue = new System.Numerics.Vector4[Triangles.GetVertexAccessor("POSITION").Count];
            System.Array.Fill(ArrayValue, MissingValue);
            return ArrayValue;
        }

        private static IList<float> ReadNumbers(MeshPrimitive Triangles, string Name, float MissingValue)
        {
            Accessor VertexValues = Triangles.GetVertexAccessor(Name);
            if (VertexValues != null)
            {
                return VertexValues.AsScalarArray();
            }

            float[] ArrayValue = new float[Triangles.GetVertexAccessor("POSITION").Count];
            System.Array.Fill(ArrayValue, MissingValue);
            return ArrayValue;
        }

        private static IList<System.Numerics.Vector2> ReadUvs(MeshPrimitive Triangles, string Name)
        {
            Accessor VertexValues = Triangles.GetVertexAccessor(Name);
            if (VertexValues != null)
            {
                return VertexValues.AsVector2Array();
            }

            return new System.Numerics.Vector2[Triangles.GetVertexAccessor("POSITION").Count];
        }

        public void Draw()
        {
            Device.SetVertexBuffer(PartVertexBuffer);
            Device.Indices = PartIndexBuffer;
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, TriangleCount);
        }

        public void Dispose()
        {
            PartVertexBuffer.Dispose();
            PartIndexBuffer.Dispose();
        }
    }
}
