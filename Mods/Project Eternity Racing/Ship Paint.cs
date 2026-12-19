using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The paint of a ship, as the original's vehicle profile keeps it: the base color of its body, whether it is metallic, and a decal over the parts that take it.
    /// A metallic paint darkens as the surface turns from the camera and shines with highlights of its own color, on every painted part but the canopy.
    /// As in the original's paint material, the decal's texture coordinates are the part's, scaled then offset, and the decal covers the paint by its alpha.
    /// On a cylinder or a cone, U goes around from underneath, with the top at 0.5, and V goes from the front at 0 to the back at 1.
    /// A scale of 4 and an offset of -1.5 put a decal a quarter of the way around, centered on the top. Outside the texture its edge repeats,
    /// so a decal needs a transparent border.
    /// As MasterPaint_Mat, a two-tone paint turns from its second color, where the surface faces the camera, to its base color at grazing angles,
    /// lerp(BaseColour1, BaseColour2, pow(N.V, TwoToneExponent)), and a custom texture paint replaces the color with its texture at UV * its scale.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipPaint
    {
        private Color _BaseColor = Color.RoyalBlue;
        private string _DecalPath = "";
        private float _DecalScaleU = 1f;
        private float _DecalScaleV = 1f;
        private float _DecalOffsetU = 0f;
        private float _DecalOffsetV = 0f;
        private bool _IsMetallic = false;
        private float _MetallicMultiplier = 5f;
        private float _MetallicExponent = 2f;
        private bool _IsTwoTone = false;
        private Color _BaseColor2 = Color.White;
        private float _TwoToneExponent = 4f;
        private string _CustomTexturePath = "";
        private float _CustomTextureScale = 1f;

        public ShipPaint()
        {
        }

        public ShipPaint(BinaryReader BR)
        {
            _BaseColor = new Color(BR.ReadByte(), BR.ReadByte(), BR.ReadByte(), BR.ReadByte());
            _DecalPath = BR.ReadString();
            _DecalScaleU = BR.ReadSingle();
            _DecalScaleV = BR.ReadSingle();
            _DecalOffsetU = BR.ReadSingle();
            _DecalOffsetV = BR.ReadSingle();
            _IsMetallic = BR.ReadBoolean();
            _MetallicMultiplier = BR.ReadSingle();
            _MetallicExponent = BR.ReadSingle();
            _IsTwoTone = BR.ReadBoolean();
            _BaseColor2 = new Color(BR.ReadByte(), BR.ReadByte(), BR.ReadByte(), BR.ReadByte());
            _TwoToneExponent = BR.ReadSingle();
            _CustomTexturePath = BR.ReadString();
            _CustomTextureScale = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_BaseColor.R);
            BW.Write(_BaseColor.G);
            BW.Write(_BaseColor.B);
            BW.Write(_BaseColor.A);
            BW.Write(_DecalPath);
            BW.Write(_DecalScaleU);
            BW.Write(_DecalScaleV);
            BW.Write(_DecalOffsetU);
            BW.Write(_DecalOffsetV);
            BW.Write(_IsMetallic);
            BW.Write(_MetallicMultiplier);
            BW.Write(_MetallicExponent);
            BW.Write(_IsTwoTone);
            BW.Write(_BaseColor2.R);
            BW.Write(_BaseColor2.G);
            BW.Write(_BaseColor2.B);
            BW.Write(_BaseColor2.A);
            BW.Write(_TwoToneExponent);
            BW.Write(_CustomTexturePath);
            BW.Write(_CustomTextureScale);
        }

        public Color GetBaseColor()
        {
            return _BaseColor;
        }

        public Color GetBaseColor2()
        {
            return _BaseColor2;
        }

        public bool HasCustomTexture()
        {
            return _CustomTexturePath != "";
        }

        public bool HasDecal()
        {
            return _DecalPath != "";
        }

        public Vector2 GetDecalScale()
        {
            return new Vector2(_DecalScaleU, _DecalScaleV);
        }

        public Vector2 GetDecalOffset()
        {
            return new Vector2(_DecalOffsetU, _DecalOffsetV);
        }

        #region Properties

        [Category("Paint"),
        Description("Color of the ship's body. The trim mixes it with white and the nacelles with black."),
        DefaultValue(typeof(System.Drawing.Color), "RoyalBlue")]
        public System.Drawing.Color BaseColor
        {
            get
            {
                return System.Drawing.Color.FromArgb(_BaseColor.A, _BaseColor.R, _BaseColor.G, _BaseColor.B);
            }
            set
            {
                _BaseColor = new Color(value.R, value.G, value.B, value.A);
            }
        }

        [Category("Decal"),
        Description("Texture of the decal, relative to Content, without the extension. Empty for no decal."),
        DefaultValue("")]
        public string DecalPath
        {
            get
            {
                return _DecalPath;
            }
            set
            {
                _DecalPath = value;
            }
        }

        [Category("Decal"),
        Description("Times the decal fits around the part. Higher makes it narrower."),
        DefaultValue(1f)]
        public float DecalScaleU
        {
            get
            {
                return _DecalScaleU;
            }
            set
            {
                _DecalScaleU = value;
            }
        }

        [Category("Decal"),
        Description("Times the decal fits along the part. Higher makes it shorter."),
        DefaultValue(1f)]
        public float DecalScaleV
        {
            get
            {
                return _DecalScaleV;
            }
            set
            {
                _DecalScaleV = value;
            }
        }

        [Category("Decal"),
        Description("Added to the decal's U after the scale. 0.5 minus half the scale centers it on the top."),
        DefaultValue(0f)]
        public float DecalOffsetU
        {
            get
            {
                return _DecalOffsetU;
            }
            set
            {
                _DecalOffsetU = value;
            }
        }

        [Category("Decal"),
        Description("Added to the decal's V after the scale. 0.5 minus half the scale centers it along the part."),
        DefaultValue(0f)]
        public float DecalOffsetV
        {
            get
            {
                return _DecalOffsetV;
            }
            set
            {
                _DecalOffsetV = value;
            }
        }

        [Category("Metallic"),
        Description("Whether the paint is metallic: darker where the surface turns from the camera, with highlights of its own color. The canopy is never metallic."),
        DefaultValue(false)]
        public bool IsMetallic
        {
            get
            {
                return _IsMetallic;
            }
            set
            {
                _IsMetallic = value;
            }
        }

        [Category("Metallic"),
        Description("Brightness of the metallic highlights, as a multiple of the paint color."),
        DefaultValue(5f)]
        public float MetallicMultiplier
        {
            get
            {
                return _MetallicMultiplier;
            }
            set
            {
                _MetallicMultiplier = value;
            }
        }

        [Category("Metallic"),
        Description("Sharpness of the metallic highlights. Higher makes them smaller."),
        DefaultValue(2f)]
        public float MetallicExponent
        {
            get
            {
                return _MetallicExponent;
            }
            set
            {
                _MetallicExponent = value;
            }
        }

        [Category("Two tone"),
        Description("Whether the paint has two tones: the second color where the surface faces the camera, the base color at grazing angles."),
        DefaultValue(false)]
        public bool IsTwoTone
        {
            get
            {
                return _IsTwoTone;
            }
            set
            {
                _IsTwoTone = value;
            }
        }

        [Category("Two tone"),
        Description("Color of a two-tone paint where the surface faces the camera."),
        DefaultValue(typeof(System.Drawing.Color), "White")]
        public System.Drawing.Color BaseColor2
        {
            get
            {
                return System.Drawing.Color.FromArgb(_BaseColor2.A, _BaseColor2.R, _BaseColor2.G, _BaseColor2.B);
            }
            set
            {
                _BaseColor2 = new Color(value.R, value.G, value.B, value.A);
            }
        }

        [Category("Two tone"),
        Description("How quickly a two-tone paint turns to the base color as the surface turns from the camera. Higher keeps the second color only where the surface faces the camera."),
        DefaultValue(4f)]
        public float TwoToneExponent
        {
            get
            {
                return _TwoToneExponent;
            }
            set
            {
                _TwoToneExponent = value;
            }
        }

        [Category("Custom texture"),
        Description("Texture that replaces the paint color, relative to Content, without the extension. Empty for a paint of its color."),
        DefaultValue("")]
        public string CustomTexturePath
        {
            get
            {
                return _CustomTexturePath;
            }
            set
            {
                _CustomTexturePath = value;
            }
        }

        [Category("Custom texture"),
        Description("Times the custom texture repeats over the part's texture coordinates."),
        DefaultValue(1f)]
        public float CustomTextureScale
        {
            get
            {
                return _CustomTextureScale;
            }
            set
            {
                _CustomTextureScale = value;
            }
        }

        #endregion
    }
}
