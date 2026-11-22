using System;

namespace ProjectEternity.Core.Graphics
{
    internal readonly struct ModelTriangle : IEquatable<ModelTriangle>
    {
        public readonly int VertexIndexA;
        public readonly int VertexIndexB;
        public readonly int VertexIndexC;

        public ModelTriangle(int VertexIndexA, int VertexIndexB, int VertexIndexC)
        {
            this.VertexIndexA = VertexIndexA;
            this.VertexIndexB = VertexIndexB;
            this.VertexIndexC = VertexIndexC;
        }

        public bool Equals(ModelTriangle OtherTriangle)
        {
            return VertexIndexA == OtherTriangle.VertexIndexA && VertexIndexB == OtherTriangle.VertexIndexB && VertexIndexC == OtherTriangle.VertexIndexC;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((VertexIndexA * 397) ^ VertexIndexB) * 397 ^ VertexIndexC;
            }
        }
    }
}
