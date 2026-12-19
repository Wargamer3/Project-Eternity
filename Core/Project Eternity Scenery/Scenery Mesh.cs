using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A mesh of the scenery, which every instance placing it shares: its name in the file, empty when it has none, its primitives, the sphere
    /// bounding them in the mesh's own space, and the center of the box bounding them, which places the mesh among the blended primitives to sort.
    /// </summary>
    public sealed class SceneryMesh
    {
        public readonly string Name;
        public readonly List<SceneryPrimitive> ListPrimitive;
        public readonly BoundingSphere Bounds;
        public readonly Vector3 BoxCenter;

        public SceneryMesh(string Name, List<SceneryPrimitive> ListPrimitive, BoundingSphere Bounds, Vector3 BoxCenter)
        {
            this.Name = Name;
            this.ListPrimitive = ListPrimitive;
            this.Bounds = Bounds;
            this.BoxCenter = BoxCenter;
        }
    }
}
