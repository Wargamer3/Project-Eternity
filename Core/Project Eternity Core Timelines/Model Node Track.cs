using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Matrix4x4 = System.Numerics.Matrix4x4;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = Microsoft.Xna.Framework.Vector3;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class ModelNodeKey
    {
        private int _Frame;
        private Vector3 _Translation;
        private Vector3 _Rotation;
        private Quaternion _Orientation;
        private Vector3 _Scale;
        private List<float> _ListMorphWeight;

        public ModelNodeKey()
        {
            _Orientation = Quaternion.Identity;
            _Scale = Vector3.One;
            _ListMorphWeight = new List<float>();
        }

        internal ModelNodeKey(BinaryReader BR, bool UseQuaternionRotation)
        {
            _Frame = BR.ReadInt32();
            _Translation = ReadVector(BR);
            if (UseQuaternionRotation)
            {
                _Orientation = new Quaternion(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                _Rotation = GetRotationInDegrees(_Orientation);
            }
            else
            {
                Rotation = ReadVector(BR);
            }
            _Scale = ReadVector(BR);
            int Count = BR.ReadInt32();
            _ListMorphWeight = new List<float>(Count);
            for (int W = 0; W < Count; W++)
            {
                _ListMorphWeight.Add(BR.ReadSingle());
            }
        }

        private ModelNodeKey(ModelNodeKey Source)
        {
            _Frame = Source._Frame;
            _Translation = Source._Translation;
            _Rotation = Source._Rotation;
            _Orientation = Source._Orientation;
            _Scale = Source._Scale;
            _ListMorphWeight = new List<float>(Source._ListMorphWeight);
        }

        internal ModelNodeKey Copy()
        {
            return new ModelNodeKey(this);
        }

        internal void Save(BinaryWriter BW, bool UseQuaternionRotation)
        {
            BW.Write(_Frame);
            WriteVector(BW, _Translation);
            if (UseQuaternionRotation)
            {
                BW.Write(_Orientation.X);
                BW.Write(_Orientation.Y);
                BW.Write(_Orientation.Z);
                BW.Write(_Orientation.W);
            }
            else
            {
                WriteVector(BW, _Rotation);
            }
            WriteVector(BW, _Scale);
            BW.Write(_ListMorphWeight.Count);
            foreach (float MorphWeight in _ListMorphWeight)
            {
                BW.Write(MorphWeight);
            }
        }

        internal Quaternion GetOrientation()
        {
            return _Orientation;
        }

        private static Vector3 GetRotationInDegrees(Quaternion Orientation)
        {
            float PitchSine = 2 * (Orientation.W * Orientation.X - Orientation.Y * Orientation.Z);
            float Pitch = MathF.Asin(Microsoft.Xna.Framework.MathHelper.Clamp(PitchSine, -1, 1));
            float Yaw = MathF.Atan2(2 * (Orientation.W * Orientation.Y + Orientation.X * Orientation.Z), 1 - 2 * (Orientation.X * Orientation.X + Orientation.Y * Orientation.Y));
            float Roll = MathF.Atan2(2 * (Orientation.W * Orientation.Z + Orientation.X * Orientation.Y), 1 - 2 * (Orientation.X * Orientation.X + Orientation.Z * Orientation.Z));
            if (MathF.Abs(PitchSine) >= 0.999999f)
            {
                Yaw = 2 * MathF.Atan2(Orientation.Y, Orientation.W);
                Roll = 0;
            }
            return new Vector3(Microsoft.Xna.Framework.MathHelper.ToDegrees(Pitch), Microsoft.Xna.Framework.MathHelper.ToDegrees(Yaw), Microsoft.Xna.Framework.MathHelper.ToDegrees(Roll));
        }

        private static Vector3 ReadVector(BinaryReader BR)
        {
            return new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        private static void WriteVector(BinaryWriter BW, Vector3 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
        }

        public override string ToString()
        {
            return "Frame " + _Frame;
        }

        #region Properties

        [Category("Model Key")]
        [Description("Frame relative to the start of the scene.")]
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

        [Category("Model Key")]
        [Description("Position relative to the parent node.")]
        public Vector3 Translation
        {
            get
            {
                return _Translation;
            }
            set
            {
                _Translation = value;
            }
        }

        [Category("Model Key")]
        [Description("Local pitch, yaw, and roll in degrees.")]
        public Vector3 Rotation
        {
            get
            {
                return _Rotation;
            }
            set
            {
                _Rotation = value;
                const float RadiansPerDegree = Microsoft.Xna.Framework.MathHelper.Pi / 180;
                _Orientation = Quaternion.CreateFromYawPitchRoll(value.Y * RadiansPerDegree, value.X * RadiansPerDegree, value.Z * RadiansPerDegree);
            }
        }

        [Category("Model Key")]
        [Description("Local scale along each axis.")]
        public Vector3 Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
            }
        }

        [Category("Model Key")]
        [Description("Weights in the model's morph target order. An empty list keeps the model's weights.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<float> ListMorphWeight
        {
            get
            {
                return _ListMorphWeight;
            }
            set
            {
                _ListMorphWeight = value;
            }
        }

        #endregion
    }

    public sealed class ModelNodeTrack
    {
        private const byte UseTransformFlag = 1;
        private const byte UseQuaternionRotationFlag = 2;

        private int _NodeIndex;
        private bool _UseTransform = true;
        private bool UseQuaternionRotation;
        private ModelBillboardModes _BillboardMode;
        private List<ModelNodeKey> _ListKey;

        public ModelNodeTrack()
        {
            _ListKey = new List<ModelNodeKey>();
        }

        internal ModelNodeTrack(BinaryReader BR)
        {
            _NodeIndex = BR.ReadInt32();
            byte TransformFlags = BR.ReadByte();
            _UseTransform = (TransformFlags & UseTransformFlag) != 0;
            UseQuaternionRotation = (TransformFlags & UseQuaternionRotationFlag) != 0;
            switch (BR.ReadByte())
            {
                case 1:
                    _BillboardMode = ModelBillboardModes.Camera;
                    break;

                case 2:
                    _BillboardMode = ModelBillboardModes.ProjectedVertical;
                    break;
            }
            int Count = BR.ReadInt32();
            _ListKey = new List<ModelNodeKey>(Count);
            for (int K = 0; K < Count; K++)
            {
                _ListKey.Add(new ModelNodeKey(BR, UseQuaternionRotation));
            }
        }

        internal ModelNodeTrack Copy()
        {
            ModelNodeTrack Track = new ModelNodeTrack();
            Track._NodeIndex = _NodeIndex;
            Track._UseTransform = _UseTransform;
            Track.UseQuaternionRotation = UseQuaternionRotation;
            Track._BillboardMode = _BillboardMode;
            foreach (ModelNodeKey Key in _ListKey)
            {
                Track._ListKey.Add(Key.Copy());
            }
            return Track;
        }

        internal void Save(BinaryWriter BW)
        {
            BW.Write(_NodeIndex);
            byte TransformFlags = 0;
            if (_UseTransform)
            {
                TransformFlags |= UseTransformFlag;
            }
            if (UseQuaternionRotation)
            {
                TransformFlags |= UseQuaternionRotationFlag;
            }
            BW.Write(TransformFlags);
            BW.Write(Convert.ToByte(_BillboardMode));
            BW.Write(_ListKey.Count);
            foreach (ModelNodeKey Key in _ListKey)
            {
                Key.Save(BW, UseQuaternionRotation);
            }
        }

        internal ModelNodePose Sample(int Frame)
        {
            ModelNodeKey Earlier = null;
            ModelNodeKey Later = null;
            foreach (ModelNodeKey Key in _ListKey)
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
                return null;
            }
            float Progress = 0;
            if (Later == null)
            {
                Later = Earlier;
            }
            else
            {
                Progress = Convert.ToSingle(Frame - Earlier.Frame) / (Later.Frame - Earlier.Frame);
            }

            Vector3 Scale = Vector3.Lerp(Earlier.Scale, Later.Scale, Progress);
            Quaternion Orientation = Earlier.GetOrientation();
            Quaternion LaterOrientation = Later.GetOrientation();
            if (!UseQuaternionRotation || (Progress > 0 && Orientation != LaterOrientation))
            {
                Orientation = Quaternion.Slerp(Orientation, LaterOrientation, Progress);
            }
            Vector3 Translation = Vector3.Lerp(Earlier.Translation, Later.Translation, Progress);
            Matrix4x4 Local = Matrix4x4.CreateScale(Scale.X, Scale.Y, Scale.Z) * Matrix4x4.CreateFromQuaternion(Orientation) * Matrix4x4.CreateTranslation(Translation.X, Translation.Y, Translation.Z);
            float[] ArrayMorphWeight = null;
            if (Earlier.ListMorphWeight.Count > 0)
            {
                ArrayMorphWeight = new float[Earlier.ListMorphWeight.Count];
                for (int W = 0; W < ArrayMorphWeight.Length; W++)
                {
                    ArrayMorphWeight[W] = Earlier.ListMorphWeight[W];
                    if (Later.ListMorphWeight.Count == ArrayMorphWeight.Length)
                    {
                        ArrayMorphWeight[W] += (Later.ListMorphWeight[W] - ArrayMorphWeight[W]) * Progress;
                    }
                }
            }
            return new ModelNodePose(_UseTransform, Local, ArrayMorphWeight, _BillboardMode);
        }

        public override string ToString()
        {
            return "Node " + _NodeIndex;
        }

        #region Properties

        [Category("Model Track")]
        [Description("Logical node index in the model. Use the joint node index to animate a bone.")]
        public int NodeIndex
        {
            get
            {
                return _NodeIndex;
            }
            set
            {
                _NodeIndex = value;
            }
        }

        [Category("Model Track")]
        [Description("Apply position, rotation, and scale from the keys. Clear this for morph-only keys.")]
        public bool UseTransform
        {
            get
            {
                return _UseTransform;
            }
            set
            {
                _UseTransform = value;
            }
        }

        [Category("Model Track")]
        [Description("Orient this node towards the camera while retaining the rotation in its keys.")]
        [DefaultValue(ModelBillboardModes.None)]
        public ModelBillboardModes BillboardMode
        {
            get
            {
                return _BillboardMode;
            }
            set
            {
                _BillboardMode = value;
            }
        }

        [Category("Model Track")]
        [Description("Transform and morph keys for this node.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ModelNodeKey> ListKey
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

