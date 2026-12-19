using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// One point of a value curve, as Unreal Engine 3's InterpCurveFloat keeps it. A curve gives its first point's value before it, its last point's value after it,
    /// and between two points the value of the first point's InterpMode: a straight line, the first value held, or a cubic Hermite curve from the first point's
    /// LeaveTangent to the second point's ArriveTangent, both scaled by the distance between the points.
    /// </summary>
    public class SoundCueCurvePoint
    {
        public enum InterpModes : byte { Linear, CurveAuto, Constant, CurveUser, CurveBreak, CurveAutoClamped }

        public readonly float InValue;
        public readonly float OutValue;
        public readonly float ArriveTangent;
        public readonly float LeaveTangent;
        public readonly InterpModes InterpMode;

        public SoundCueCurvePoint(BinaryReader BR)
        {
            InValue = BR.ReadSingle();
            OutValue = BR.ReadSingle();
            ArriveTangent = BR.ReadSingle();
            LeaveTangent = BR.ReadSingle();
            InterpMode = (InterpModes)BR.ReadByte();
        }

        public static float GetCurveValue(List<SoundCueCurvePoint> ListCurvePoint, float InputValue)
        {
            if (ListCurvePoint.Count == 0)
            {
                return 0f;
            }

            if (InputValue <= ListCurvePoint[0].InValue)
            {
                return ListCurvePoint[0].OutValue;
            }

            SoundCueCurvePoint LastPoint = ListCurvePoint[ListCurvePoint.Count - 1];
            if (InputValue >= LastPoint.InValue)
            {
                return LastPoint.OutValue;
            }

            for (int P = 1; P < ListCurvePoint.Count; ++P)
            {
                SoundCueCurvePoint EndPoint = ListCurvePoint[P];
                if (InputValue >= EndPoint.InValue)
                {
                    continue;
                }

                return ListCurvePoint[P - 1].GetSegmentValue(EndPoint, InputValue);
            }

            return LastPoint.OutValue;
        }

        private float GetSegmentValue(SoundCueCurvePoint EndPoint, float InputValue)
        {
            float SegmentLength = EndPoint.InValue - InValue;
            if (SegmentLength <= 0f || InterpMode == InterpModes.Constant)
            {
                return OutValue;
            }

            float Alpha = (InputValue - InValue) / SegmentLength;
            if (InterpMode == InterpModes.Linear)
            {
                return OutValue + (EndPoint.OutValue - OutValue) * Alpha;
            }

            float AlphaSquared = Alpha * Alpha;
            float AlphaCubed = AlphaSquared * Alpha;
            float StartWeight = 2f * AlphaCubed - 3f * AlphaSquared + 1f;
            float LeaveWeight = AlphaCubed - 2f * AlphaSquared + Alpha;
            float ArriveWeight = AlphaCubed - AlphaSquared;
            float EndWeight = -2f * AlphaCubed + 3f * AlphaSquared;
            return StartWeight * OutValue + LeaveWeight * LeaveTangent * SegmentLength + ArriveWeight * EndPoint.ArriveTangent * SegmentLength + EndWeight * EndPoint.OutValue;
        }
    }
}
