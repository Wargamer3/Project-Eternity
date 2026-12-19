using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    // The rigid triangles of a model for a lightmap bake, in the model's frame: each node's transform and the Z reflection are applied,
    // the instance's world matrix is not. Triangles keep the drawing order of their parts, so a part's triangle number plus its start
    // is the triangle's number here.
    public class LightmapMesh
    {
        public readonly List<Vector3> ListPosition;
        public readonly List<Vector3> ListNormal;
        public readonly List<Vector2> ListTextureUv;
        // The vertex color times the material's base color, as the model shader multiplies its texture by.
        public readonly List<Color> ListColor;
        public readonly List<int> ListIndex;
        // Which part each triangle comes from, as an index into ListPartMap and ListPartOpaque.
        public readonly List<int> ListTrianglePart;
        // A part's color map, or null for a part drawn with its vertex color alone.
        public readonly List<Texture2D> ListPartMap;
        // False for a blended part such as glass, which lets light through.
        public readonly List<bool> ListPartOpaque;

        public LightmapMesh()
        {
            ListPosition = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListTextureUv = new List<Vector2>();
            ListColor = new List<Color>();
            ListIndex = new List<int>();
            ListTrianglePart = new List<int>();
            ListPartMap = new List<Texture2D>();
            ListPartOpaque = new List<bool>();
        }
    }
}
