using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A part a SpeedTree placement draws, its branches, fronds, leaf cards, leaf meshes or billboards: its material, the vertices its shape is drawn
    /// from, which the billboards leave to the drawer as they are written again for each camera, its vertex light map or null, and the range of the tree's
    /// index list each level of detail draws. The branches and fronds share their vertices and their light map.
    /// </summary>
    public sealed class ScenerySpeedTreePart
    {
        public enum Shapes { Branch, LeafCard, LeafMesh, Billboard }

        public readonly Shapes Shape;
        public readonly SceneryMaterial Material;
        public readonly VertexBuffer Vertices;
        public readonly SceneryLightMap LightMap;
        public readonly List<SpeedTreeDrawRange> ListRange;

        public ScenerySpeedTreePart(Shapes Shape, SceneryMaterial Material, VertexBuffer Vertices, SceneryLightMap LightMap, List<SpeedTreeDrawRange> ListRange)
        {
            this.Shape = Shape;
            this.Material = Material;
            this.Vertices = Vertices;
            this.LightMap = LightMap;
            this.ListRange = ListRange;
        }
    }
}
