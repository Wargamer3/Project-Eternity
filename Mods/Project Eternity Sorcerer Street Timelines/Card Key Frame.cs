using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCardKeyFrame : SpatialAnimationKeyFrame
    {
        public SorcererStreetCardKeyFrame(Vector2 Position, bool IsProgressive, int NextKeyFrame, Quaternion Orientation)
            : base(Position, IsProgressive, NextKeyFrame)
        {
            _Orientation = Orientation;
        }

        public SorcererStreetCardKeyFrame(BinaryReader BR)
            : base(BR, true)
        {
            _Orientation = new Quaternion(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _SpatialDepthScale = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            SaveTransform(BW, true);
            BW.Write(_Z);
            BW.Write(_Orientation.X);
            BW.Write(_Orientation.Y);
            BW.Write(_Orientation.Z);
            BW.Write(_Orientation.W);
            BW.Write(_SpatialDepthScale);
        }

        protected override VisibleAnimationObjectKeyFrame CopyAsVisibleAnimationObjectKeyFrame(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetCardKeyFrame CopiedKey = new SorcererStreetCardKeyFrame(Position, IsProgressive, NextKeyFrame, _Orientation);
            CopiedKey.UpdateFrom(this);
            return CopiedKey;
        }

        #region Properties

        [Category("3D transform")]
        [Description("Scale along the local Z axis.")]
        [DefaultValue(1f)]
        public float DepthScale
        {
            get
            {
                return _SpatialDepthScale;
            }
            set
            {
                _SpatialDepthScale = value;
            }
        }


        [Category("3D transform")]
        [Description("Pitch, yaw, and roll in degrees. The plane rotates along the shortest path between keys.")]
        public Vector3 Rotation
        {
            get
            {
                Quaternion Orientation = _Orientation;
                float PitchSine = 2 * (Orientation.W * Orientation.X - Orientation.Y * Orientation.Z);
                float Pitch = Convert.ToSingle(Math.Asin(MathHelper.Clamp(PitchSine, -1, 1)));
                float Yaw = Convert.ToSingle(Math.Atan2(2 * (Orientation.W * Orientation.Y + Orientation.X * Orientation.Z), 1 - 2 * (Orientation.X * Orientation.X + Orientation.Y * Orientation.Y)));
                float Roll = Convert.ToSingle(Math.Atan2(2 * (Orientation.W * Orientation.Z + Orientation.X * Orientation.Y), 1 - 2 * (Orientation.X * Orientation.X + Orientation.Z * Orientation.Z)));
                if (Math.Abs(PitchSine) >= 0.999999f)
                {
                    Yaw = 2 * Convert.ToSingle(Math.Atan2(Orientation.Y, Orientation.W));
                    Roll = 0;
                }
                return new Vector3(MathHelper.ToDegrees(Pitch), MathHelper.ToDegrees(Yaw), MathHelper.ToDegrees(Roll));
            }
            set
            {
                _Orientation = Quaternion.CreateFromYawPitchRoll(MathHelper.ToRadians(value.Y), MathHelper.ToRadians(value.X), MathHelper.ToRadians(value.Z));
            }
        }

        #endregion
    }
}

