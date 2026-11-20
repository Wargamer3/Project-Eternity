using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    internal sealed class EffectPrimitiveDecoder : IMeshPrimitiveDecoder
    {
        private readonly EffectPrimitive Primitive;
        private readonly EffectAttribute Position;
        private readonly EffectAttribute Normal;
        private readonly EffectAttribute Tangent;
        private readonly EffectAttribute Uv;
        private readonly EffectAttribute Color;
        private readonly SparseWeight8[] ArraySkinWeight;
        private readonly Vector3[][] ArrayPositionDelta;
        private readonly Vector3[][] ArrayNormalDelta;

        public EffectPrimitiveDecoder(EffectPrimitive Primitive)
        {
            this.Primitive = Primitive;
            Position = Primitive.Attributes["POSITION"];
            Primitive.Attributes.TryGetValue("NORMAL", out Normal);
            Primitive.Attributes.TryGetValue("TANGENT", out Tangent);
            Primitive.Attributes.TryGetValue("TEXCOORD_0", out Uv);
            Primitive.Attributes.TryGetValue("COLOR_0", out Color);
            if (Primitive.Attributes.TryGetValue("JOINTS_0", out EffectAttribute Joints) && Primitive.Attributes.TryGetValue("WEIGHTS_0", out EffectAttribute Weights))
            {
                Primitive.Attributes.TryGetValue("JOINTS_1", out EffectAttribute ExtraJoints);
                Primitive.Attributes.TryGetValue("WEIGHTS_1", out EffectAttribute ExtraWeights);
                ArraySkinWeight = new SparseWeight8[VertexCount];
                for (int S = 0; S < VertexCount; S++)
                {
                    ArraySkinWeight[S] = SparseWeight8.Create(ReadVector(Joints, S), ReadVector(ExtraJoints, S), ReadVector(Weights, S), ReadVector(ExtraWeights, S));
                }
            }
            ArrayPositionDelta = ReadDeltas("POSITION");
            ArrayNormalDelta = ReadDeltas("NORMAL");
        }

        public int VertexCount => Position.Values.Length / 3;
        public int MorphTargetsCount => Primitive.Morphs.Count;
        public bool HasNormals => Normal != null;
        public int ColorsCount
        {
            get
            {
                if (Color != null)
                {
                    return 1;
                }
                return 0;
            }
        }

        public int TexCoordsCount
        {
            get
            {
                if (Uv != null)
                {
                    return 1;
                }
                return 0;
            }
        }

        public int JointsWeightsCount
        {
            get
            {
                if (ArraySkinWeight != null)
                {
                    return 1;
                }
                return 0;
            }
        }

        public IEnumerable<(int, int)> LineIndices => Array.Empty<(int, int)>();
        public IEnumerable<(int, int, int)> TriangleIndices
        {
            get
            {
                for (int I = 0; I < Primitive.Indices.Length; I += 3)
                {
                    yield return (Primitive.Indices[I], Primitive.Indices[I + 1], Primitive.Indices[I + 2]);
                }
            }
        }

        public Vector3 GetPosition(int Vertex)
        {
            return ReadVector3(Position, Vertex);
        }
        public Vector3 GetNormal(int Vertex)
        {
            return ReadVector3(Normal, Vertex);
        }
        public Vector4 GetTangent(int Vertex)
        {
            return ReadVector(Tangent, Vertex, 1);
        }
        public Vector2 GetTextureCoord(int Set, int Vertex)
        {
            Vector4 Value = ReadVector(Uv, Vertex);
            return new Vector2(Value.X, Value.Y);
        }

        public Vector4 GetColor(int Set, int Vertex)
        {
            if (Color == null)
            {
                return Vector4.One;
            }
            return ReadVector(Color, Vertex, 1);
        }

        public SparseWeight8 GetSkinWeights(int Vertex)
        {
            if (ArraySkinWeight == null)
            {
                return default;
            }
            return ArraySkinWeight[Vertex];
        }

        public IReadOnlyList<Vector3> GetPositionDeltas(int Vertex)
        {
            return GetDeltas(ArrayPositionDelta, Vertex);
        }
        public IReadOnlyList<Vector3> GetNormalDeltas(int Vertex)
        {
            return GetDeltas(ArrayNormalDelta, Vertex);
        }

        public IReadOnlyList<Vector3> GetTangentDeltas(int Vertex)
        {
            Vector3[] ArrayDelta = new Vector3[MorphTargetsCount];
            for (int D = 0; D < ArrayDelta.Length; D++)
            {
                Primitive.Morphs[D].TryGetValue("TANGENT", out EffectAttribute Attribute);
                ArrayDelta[D] = ReadVector3(Attribute, Vertex);
            }
            return ArrayDelta;
        }

        public IReadOnlyList<Vector2> GetTextureCoordDeltas(int Set, int Vertex)
        {
            Vector2[] ArrayDelta = new Vector2[MorphTargetsCount];
            for (int D = 0; D < ArrayDelta.Length; D++)
            {
                Primitive.Morphs[D].TryGetValue("TEXCOORD_" + Set, out EffectAttribute Attribute);
                Vector4 Value = ReadVector(Attribute, Vertex);
                ArrayDelta[D] = new Vector2(Value.X, Value.Y);
            }
            return ArrayDelta;
        }

        public IReadOnlyList<Vector4> GetColorDeltas(int Set, int Vertex)
        {
            Vector4[] ArrayDelta = new Vector4[MorphTargetsCount];
            for (int D = 0; D < ArrayDelta.Length; D++)
            {
                Primitive.Morphs[D].TryGetValue("COLOR_" + Set, out EffectAttribute Attribute);
                ArrayDelta[D] = ReadVector(Attribute, Vertex);
            }
            return ArrayDelta;
        }

        private Vector3[][] ReadDeltas(string Semantic)
        {
            if (MorphTargetsCount == 0)
            {
                return null;
            }
            Vector3[][] ArrayDelta = new Vector3[VertexCount][];
            for (int D = 0; D < ArrayDelta.Length; D++)
            {
                ArrayDelta[D] = new Vector3[MorphTargetsCount];
            }
            for (int M = 0; M < MorphTargetsCount; M++)
            {
                if (Primitive.Morphs[M].TryGetValue(Semantic, out EffectAttribute Attribute))
                {
                    for (int D = 0; D < ArrayDelta.Length; D++)
                    {
                        ArrayDelta[D][M] = ReadVector3(Attribute, D);
                    }
                }
            }
            return ArrayDelta;
        }

        private static IReadOnlyList<Vector3> GetDeltas(Vector3[][] ArrayDelta, int Vertex)
        {
            if (ArrayDelta == null)
            {
                return Array.Empty<Vector3>();
            }
            return ArrayDelta[Vertex];
        }

        private static Vector3 ReadVector3(EffectAttribute Attribute, int Vertex)
        {
            if (Attribute == null)
            {
                return Vector3.Zero;
            }
            int Offset = Vertex * Attribute.Components;
            return new Vector3(Attribute.Values[Offset], Attribute.Values[Offset + 1], Attribute.Values[Offset + 2]);
        }

        private static Vector4 ReadVector(EffectAttribute Attribute, int Vertex, float W = 0)
        {
            if (Attribute == null)
            {
                return Vector4.Zero;
            }
            Vector4 Value = new Vector4(0, 0, 0, W);
            int Offset = Vertex * Attribute.Components;
            Value.X = Attribute.Values[Offset];
            if (Attribute.Components > 1)
            {
                Value.Y = Attribute.Values[Offset + 1];
            }
            if (Attribute.Components > 2)
            {
                Value.Z = Attribute.Values[Offset + 2];
            }
            if (Attribute.Components > 3)
            {
                Value.W = Attribute.Values[Offset + 3];
            }
            return Value;
        }
    }
}