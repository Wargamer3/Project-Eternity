using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfMaterialData
    {
        public readonly int Index = -1;
        public readonly System.Numerics.Vector4 Color = System.Numerics.Vector4.One;
        public readonly Texture Texture;
        public readonly int TextureCoordinate;
        public readonly Vector2 UvScale = Vector2.One;
        public readonly Vector2 UvOffset;
        public readonly float UvRotation;
        public readonly AlphaMode Alpha = AlphaMode.OPAQUE;
        public readonly float AlphaCutoff = 0.5f;
        public readonly bool DoubleSided;

        public GltfMaterialData(Material Material)
        {
            if (Material == null)
            {
                return;
            }
            Index = Material.LogicalIndex;
            Alpha = Material.Alpha;
            AlphaCutoff = Material.AlphaCutoff;
            DoubleSided = Material.DoubleSided;
            System.Nullable<MaterialChannel> BaseColor = Material.FindChannel("BaseColor");
            if (BaseColor.HasValue)
            {
                Color = BaseColor.Value.Color;
                Texture = BaseColor.Value.Texture;
                TextureCoordinate = BaseColor.Value.TextureCoordinate;
                TextureTransform Transform = BaseColor.Value.TextureTransform;
                if (Texture != null && Transform != null)
                {
                    UvScale = new Vector2(Transform.Scale.X, Transform.Scale.Y);
                    UvOffset = new Vector2(Transform.Offset.X, Transform.Offset.Y);
                    UvRotation = Transform.Rotation;
                    if (Transform.TextureCoordinateOverride.HasValue)
                    {
                        TextureCoordinate = Transform.TextureCoordinateOverride.Value;
                    }
                }
            }
        }
    }
}
