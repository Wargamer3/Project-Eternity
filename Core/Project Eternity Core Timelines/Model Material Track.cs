using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class ModelMaterialKey
    {
        private int _Frame;
        private string _TexturePath;
        private Vector2 _TextureOffset;
        private float _Opacity;

        public ModelMaterialKey()
        {
            _TexturePath = "";
            _Opacity = 1;
        }

        internal ModelMaterialKey(BinaryReader BR)
        {
            _Frame = BR.ReadInt32();
            _TexturePath = BR.ReadString();
            _TextureOffset = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _Opacity = BR.ReadSingle();
        }

        internal ModelMaterialKey Copy()
        {
            return new ModelMaterialKey { Frame = _Frame, TexturePath = _TexturePath, TextureOffset = _TextureOffset, Opacity = _Opacity };
        }

        internal void Save(BinaryWriter BW)
        {
            BW.Write(_Frame);
            BW.Write(_TexturePath);
            BW.Write(_TextureOffset.X);
            BW.Write(_TextureOffset.Y);
            BW.Write(_Opacity);
        }

        public override string ToString()
        {
            return "Frame " + _Frame;
        }

        #region Properties

        [Category("Material Key")]
        [Description("Frame relative to the start of the 3D scene.")]
        public int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Material Key")]
        [Description("Texture asset under Content, without extension. Empty uses the model material's image.")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = value;
                if (_TexturePath == null)
                {
                    _TexturePath = "";
                }
            }
        }

        [Category("Material Key")]
        [Description("Offset added to the material's UV coordinates.")]
        public Vector2 TextureOffset
        {
            get
            {
                return _TextureOffset;
            }
            set
            {
                _TextureOffset = value;
            }
        }

        [Category("Material Key")]
        [Description("Opacity multiplier from zero to one.")]
        public float Opacity
        {
            get
            {
                return _Opacity;
            }
            set
            {
                _Opacity = MathHelper.Clamp(value, 0, 1);
            }
        }

        #endregion
    }

    public sealed class ModelMaterialTrack
    {
        private const byte AdditiveFlag = 1;
        private const byte WriteOpaqueDepthFlag = 2;

        private int _MaterialIndex;
        private bool _Additive;
        private bool _WriteOpaqueDepth;
        private List<ModelMaterialKey> _ListKey;

        public ModelMaterialTrack()
        {
            _ListKey = new List<ModelMaterialKey>();
        }

        internal ModelMaterialTrack(BinaryReader BR)
        {
            _MaterialIndex = BR.ReadInt32();
            byte MaterialFlags = BR.ReadByte();
            _Additive = (MaterialFlags & AdditiveFlag) != 0;
            _WriteOpaqueDepth = (MaterialFlags & WriteOpaqueDepthFlag) != 0;
            int Count = BR.ReadInt32();
            _ListKey = new List<ModelMaterialKey>(Count);
            for (int K = 0; K < Count; K++)
            {
                _ListKey.Add(new ModelMaterialKey(BR));
            }
        }

        internal ModelMaterialTrack Copy()
        {
            ModelMaterialTrack NewTrack = new ModelMaterialTrack { MaterialIndex = _MaterialIndex, Additive = _Additive, WriteOpaqueDepth = _WriteOpaqueDepth };
            foreach (ModelMaterialKey Key in _ListKey)
            {
                NewTrack._ListKey.Add(Key.Copy());
            }
            return NewTrack;
        }

        internal void Save(BinaryWriter BW)
        {
            BW.Write(_MaterialIndex);
            byte MaterialFlags = 0;
            if (_Additive)
            {
                MaterialFlags |= AdditiveFlag;
            }
            if (_WriteOpaqueDepth)
            {
                MaterialFlags |= WriteOpaqueDepthFlag;
            }
            BW.Write(MaterialFlags);
            BW.Write(_ListKey.Count);
            foreach (ModelMaterialKey Key in _ListKey)
            {
                Key.Save(BW);
            }
        }

        internal bool GetSample(int Frame, out string TexturePath, out Vector2 TextureOffset, out float Opacity)
        {
            ModelMaterialKey Earlier = null;
            ModelMaterialKey Later = null;
            foreach (ModelMaterialKey Key in _ListKey)
            {
                if (Key.Frame <= Frame && (Earlier == null || Key.Frame > Earlier.Frame))
                {
                    Earlier = Key;
                }
                else if (Key.Frame > Frame && (Later == null || Key.Frame < Later.Frame))
                {
                    Later = Key;
                }
            }

            if (Earlier == null)
            {
                TexturePath = "";
                TextureOffset = Vector2.Zero;
                Opacity = 1;
                return false;
            }

            TexturePath = Earlier.TexturePath;
            TextureOffset = Earlier.TextureOffset;
            Opacity = Earlier.Opacity;
            if (Later != null)
            {
                float Progress = Convert.ToSingle(Frame - Earlier.Frame) / (Later.Frame - Earlier.Frame);
                TextureOffset = Vector2.Lerp(TextureOffset, Later.TextureOffset, Progress);
                Opacity = MathHelper.Lerp(Opacity, Later.Opacity, Progress);
            }
            return true;
        }

        public override string ToString()
        {
            return "Material " + _MaterialIndex;
        }

        #region Properties

        [Category("Material Track")]
        [Description("Logical material index in the 3D model.")]
        public int MaterialIndex
        {
            get
            {
                return _MaterialIndex;
            }
            set
            {
                _MaterialIndex = value;
            }
        }

        [Category("Material Track")]
        [Description("Add this material's color to the scene.")]
        [DefaultValue(false)]
        public bool Additive
        {
            get
            {
                return _Additive;
            }
            set
            {
                _Additive = value;
            }
        }

        [Category("Material Track")]
        [Description("Write depth for fully opaque pixels of a blended material. Translucent pixels still blend. Additive materials use their normal draw pass.")]
        [DefaultValue(false)]
        public bool WriteOpaqueDepth
        {
            get
            {
                return _WriteOpaqueDepth;
            }
            set
            {
                _WriteOpaqueDepth = value;
            }
        }

        [Category("Material Track")]
        [Description("Texture, UV, and opacity keys for this material.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ModelMaterialKey> ListKey
        {
            get
            {
                return _ListKey;
            }
            set
            {
                _ListKey = value;
            }
        }

        #endregion
    }
}
