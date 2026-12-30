using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfMaterialData
    {
        private const int HighestAnisotropy = 16;

        public readonly int Index = -1;
        // Empty for a material without a name.
        public readonly string Name = string.Empty;
        public readonly System.Numerics.Vector4 Color = System.Numerics.Vector4.One;
        public readonly SharpGLTF.Schema2.Texture Texture;
        public readonly int TextureCoordinate;
        public readonly Vector2 UvScale = Vector2.One;
        public readonly Vector2 UvOffset;
        public readonly float UvRotation;
        public readonly AlphaMode Alpha = AlphaMode.OPAQUE;
        public readonly float AlphaCutoff = 0.5f;
        public readonly bool DoubleSided;
        public readonly bool Unlit;
        // From 0 for a mirror to 1 for a surface without any shine.
        public readonly float Roughness = 1f;
        // From 0 for wood, cloth or skin to 1 for bare metal.
        public readonly float Metalness;
        // Made at the first request, and the same one for every part drawn with this material.
        private GltfMaterialData DrawnMaterial;

        public GltfMaterialData(Material Material)
        {
            if (Material == null)
            {
                return;
            }
            Index = Material.LogicalIndex;
            if (Material.Name != null)
            {
                Name = Material.Name;
            }

            Alpha = Material.Alpha;
            AlphaCutoff = Material.AlphaCutoff;
            DoubleSided = Material.DoubleSided;
            Unlit = Material.Unlit;
            System.Nullable<MaterialChannel> MetallicRoughness = Material.FindChannel("MetallicRoughness");
            if (MetallicRoughness.HasValue)
            {
                Roughness = MetallicRoughness.Value.GetFactor("RoughnessFactor");
                Metalness = MetallicRoughness.Value.GetFactor("MetallicFactor");
            }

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

        // The values a drawn part keeps.
        private GltfMaterialData(GltfMaterialData Source)
        {
            Index = Source.Index;
            Name = Source.Name;
            Color = Source.Color;
            TextureCoordinate = Source.TextureCoordinate;
            UvScale = Source.UvScale;
            UvOffset = Source.UvOffset;
            UvRotation = Source.UvRotation;
            Alpha = Source.Alpha;
            AlphaCutoff = Source.AlphaCutoff;
            DoubleSided = Source.DoubleSided;
            Unlit = Source.Unlit;
            Roughness = Source.Roughness;
            Metalness = Source.Metalness;
        }

        // The same material without its Texture, which belongs to the file: a part that kept it would keep the whole file in memory, pictures included.
        public GltfMaterialData GetDrawnMaterial()
        {
            if (DrawnMaterial == null)
            {
                DrawnMaterial = new GltfMaterialData(this);
            }

            return DrawnMaterial;
        }

        public SamplerState CreateTextureSampler()
        {
            if (Texture == null || Texture.Sampler == null)
            {
                return new SamplerState
                {
                    Filter = TextureFilter.Anisotropic,
                    MaxAnisotropy = HighestAnisotropy,
                };
            }

            TextureSampler Sampler = Texture.Sampler;
            TextureMipMapFilter Minification = Sampler.MinFilter;
            bool PointMinification = Minification == TextureMipMapFilter.NEAREST || Minification == TextureMipMapFilter.NEAREST_MIPMAP_NEAREST
                || Minification == TextureMipMapFilter.NEAREST_MIPMAP_LINEAR;
            bool PointMagnification = Sampler.MagFilter == TextureInterpolationFilter.NEAREST;
            bool PointMipFilter = Minification == TextureMipMapFilter.NEAREST || Minification == TextureMipMapFilter.LINEAR
                || Minification == TextureMipMapFilter.NEAREST_MIPMAP_NEAREST || Minification == TextureMipMapFilter.LINEAR_MIPMAP_NEAREST;
            return new SamplerState
            {
                AddressU = GetTextureAddressMode(Sampler.WrapS),
                AddressV = GetTextureAddressMode(Sampler.WrapT),
                Filter = GetTextureFilter(PointMinification, PointMagnification, PointMipFilter),
                MaxAnisotropy = HighestAnisotropy,
            };
        }

        private static TextureAddressMode GetTextureAddressMode(TextureWrapMode WrapMode)
        {
            switch (WrapMode)
            {
                case TextureWrapMode.CLAMP_TO_EDGE:
                    return TextureAddressMode.Clamp;

                case TextureWrapMode.MIRRORED_REPEAT:
                    return TextureAddressMode.Mirror;

                default:
                    return TextureAddressMode.Wrap;
            }
        }

        private static TextureFilter GetTextureFilter(bool PointMinification, bool PointMagnification, bool PointMipFilter)
        {
            if (PointMinification)
            {
                if (PointMagnification)
                {
                    if (PointMipFilter)
                    {
                        return TextureFilter.Point;
                    }
                    return TextureFilter.PointMipLinear;
                }
                if (PointMipFilter)
                {
                    return TextureFilter.MinPointMagLinearMipPoint;
                }
                return TextureFilter.MinPointMagLinearMipLinear;
            }

            if (PointMagnification)
            {
                if (PointMipFilter)
                {
                    return TextureFilter.MinLinearMagPointMipPoint;
                }
                return TextureFilter.MinLinearMagPointMipLinear;
            }
            if (PointMipFilter)
            {
                return TextureFilter.LinearMipPoint;
            }

            // The ground and the walls seen from the side stay sharp.
            return TextureFilter.Anisotropic;
        }
    }
}
