using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A float a cue node draws, as the cue file keeps it: a byte for its type, then its values.
    /// Constant gives its value. Uniform gives a value picked at random between Min and Max each time it is drawn.
    /// Parameter reads the named parameter of the playing sound, or Constant when the sound does not set it, and maps it as its mode says.
    /// ParameterCurve reads the named parameter through its curve, or gives Constant when the sound does not set it or the curve has no point.
    /// </summary>
    public class SoundCueValue
    {
        public enum ValueTypes : byte { Constant, Uniform, Parameter, ParameterCurve }

        /// <summary>
        /// Normal maps the input, clamped to its range, linearly to the output range, Absolute does it on the input's absolute value, Direct gives the input.
        /// </summary>
        public enum ParameterModes : byte { Normal, Absolute, Direct }

        public readonly ValueTypes ValueType;
        public readonly float Constant;
        public readonly float Min;
        public readonly float Max;
        public readonly string ParameterName;
        public readonly float MinInput;
        public readonly float MaxInput;
        public readonly float MinOutput;
        public readonly float MaxOutput;
        public readonly ParameterModes ParameterMode;
        public readonly List<SoundCueCurvePoint> ListCurvePoint;

        public SoundCueValue(BinaryReader BR)
        {
            ParameterName = string.Empty;
            ListCurvePoint = new List<SoundCueCurvePoint>();
            ValueType = (ValueTypes)BR.ReadByte();
            switch (ValueType)
            {
                case ValueTypes.Constant:
                    Constant = BR.ReadSingle();
                    break;

                case ValueTypes.Uniform:
                    Min = BR.ReadSingle();
                    Max = BR.ReadSingle();
                    break;

                case ValueTypes.Parameter:
                    ParameterName = BR.ReadString();
                    MinInput = BR.ReadSingle();
                    MaxInput = BR.ReadSingle();
                    MinOutput = BR.ReadSingle();
                    MaxOutput = BR.ReadSingle();
                    ParameterMode = (ParameterModes)BR.ReadByte();
                    Constant = BR.ReadSingle();
                    break;

                case ValueTypes.ParameterCurve:
                    ParameterName = BR.ReadString();
                    int PointCount = BR.ReadInt32();
                    for (int P = 0; P < PointCount; ++P)
                    {
                        ListCurvePoint.Add(new SoundCueCurvePoint(BR));
                    }

                    Constant = BR.ReadSingle();
                    break;
            }
        }

        public float GetValue(SoundCuePlayback ActiveSound)
        {
            switch (ValueType)
            {
                case ValueTypes.Uniform:
                    return Min + (Max - Min) * ActiveSound.GetRandomShare();

                case ValueTypes.Parameter:
                    if (!ActiveSound.HasParameter(ParameterName))
                    {
                        return GetMappedValue(Constant);
                    }

                    return GetMappedValue(ActiveSound.GetParameter(ParameterName));

                case ValueTypes.ParameterCurve:
                    if (!ActiveSound.HasParameter(ParameterName) || ListCurvePoint.Count == 0)
                    {
                        return Constant;
                    }

                    return SoundCueCurvePoint.GetCurveValue(ListCurvePoint, ActiveSound.GetParameter(ParameterName));

                default:
                    return Constant;
            }
        }

        private float GetMappedValue(float ParameterValue)
        {
            if (ParameterMode == ParameterModes.Direct)
            {
                return ParameterValue;
            }

            if (ParameterMode == ParameterModes.Absolute)
            {
                ParameterValue = Math.Abs(ParameterValue);
            }

            if (MaxInput <= MinInput)
            {
                return MinOutput;
            }

            float ClampedInput = Math.Min(Math.Max(ParameterValue, MinInput), MaxInput);
            return MinOutput + (ClampedInput - MinInput) / (MaxInput - MinInput) * (MaxOutput - MinOutput);
        }
    }
}
