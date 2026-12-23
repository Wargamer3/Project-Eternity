using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.Core.Rendering
{
    public sealed class SceneryPart
    {
        public IDrawableTemplate Drawable;
        public GltfPrimitiveGeometry Geometry;
        // The index in the geometry of each drawn vertex.
        public int[] ArraySourceIndex;
        public System.Numerics.Vector4[] ArraySourceColor;
        public Vector2[] ArraySourceUV;
        public VertexPositionColorTexture[] ArrayVertex;
        public DynamicVertexBuffer VertexBuffer;
        public int TriangleCount;

        public System.Numerics.Vector4 MaterialColor;
        public float SelfIllumination;
        public int RenderMode;
        public bool IsAdditive;
        public bool IsTranslucent;

        public Vector2 UVOffset;
        public Vector2 UVScale;
        public float UVRotation;
        // Null when the material doesn't scroll.
        public GltfUvAnimation UVAnimation;

        public Texture2D Texture;
        public readonly SamplerState TextureSampler;
        // Null when the material keeps one texture.
        public Texture2D[] ArrayTextureFrame;
        public float TextureFramesPerSecond;

        public Vector3 Centroid;
        public BoundingBox Bounds;
        public int DrawOrder;
        public int Cluster;
        public float ViewDepth;

        // Back to front triangle order, rebuilt from the view at each sorted draw.
        public int[] ArrayTriangleOrder;
        public long[] ArrayTriangleSortKey;
        public int[] ArraySortedIndex;
        public DynamicIndexBuffer SortedIndexBuffer;

        public SceneryPart(GltfMaterialData Material)
        {
            TextureSampler = Material.CreateTextureSampler();
        }
    }
}
