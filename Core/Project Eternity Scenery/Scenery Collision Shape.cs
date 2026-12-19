using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One shape of a collider, placed in its node's space by ShapeToNode. A box has its full Size along its axes, a sphere its Radius, a capsule
    /// its Radius and the Length between the centres of its half spheres along its Y axis, a convex shape the hull of its points, and triangles
    /// their corners, three indices in ArrayIndex each, solid on the side glTF draws as their front. What a shape leaves out is zero or null.
    /// </summary>
    public sealed class SceneryCollisionShape
    {
        public enum Shapes { Box, Sphere, Capsule, Convex, Triangles }

        public readonly Shapes Shape;
        public readonly Matrix ShapeToNode;
        public readonly Vector3 Size;
        public readonly float Radius;
        public readonly float Length;
        public readonly Vector3[] ArrayPoint;
        public readonly uint[] ArrayIndex;

        public SceneryCollisionShape(Shapes Shape, Matrix ShapeToNode, Vector3 Size, float Radius, float Length, Vector3[] ArrayPoint, uint[] ArrayIndex)
        {
            this.Shape = Shape;
            this.ShapeToNode = ShapeToNode;
            this.Size = Size;
            this.Radius = Radius;
            this.Length = Length;
            this.ArrayPoint = ArrayPoint;
            this.ArrayIndex = ArrayIndex;
        }
    }
}
