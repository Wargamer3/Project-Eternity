using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// What a node of the scenery blocks rigid bodies with: its shapes, shared with every node placing the same set, named ShapeSetName, placed
    /// in the scenery by NodeToScenery, and the physical material of their contacts. A dynamic collider belongs to an object the original simulates
    /// as a rigid body.
    /// </summary>
    public sealed class SceneryCollider
    {
        public readonly string Name;
        public readonly string ShapeSetName;
        public readonly List<SceneryCollisionShape> ListShape;
        public readonly SceneryPhysicalMaterial PhysicalMaterial;
        public readonly bool IsDynamic;
        public readonly Matrix NodeToScenery;

        public SceneryCollider(string Name, string ShapeSetName, List<SceneryCollisionShape> ListShape, SceneryPhysicalMaterial PhysicalMaterial, bool IsDynamic, Matrix NodeToScenery)
        {
            this.Name = Name;
            this.ShapeSetName = ShapeSetName;
            this.ListShape = ListShape;
            this.PhysicalMaterial = PhysicalMaterial;
            this.IsDynamic = IsDynamic;
            this.NodeToScenery = NodeToScenery;
        }
    }
}
