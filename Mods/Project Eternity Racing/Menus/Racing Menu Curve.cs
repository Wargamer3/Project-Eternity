using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A float track of the original's matinee and menu interpolations with CIM_CurveAuto keys: Unreal Engine 3's cubic Hermite segments,
    /// each inner key's tangent the slope from the key before it to the key after it, the first and last keys flat, CIM_CurveUser keys,
    /// which arrive and leave with the tangent the scene stores, CIM_Constant keys, which arrive with their stored tangent and hold their value
    /// until the next key, and CIM_Linear keys, from which the value goes in a straight line to the next key. Before the first key the track holds its value, and after the last key it holds that key's.
    /// </summary>
    public class RacingMenuCurve
    {
        private readonly List<float> ListKeyTime;
        private readonly List<float> ListKeyValue;
        private readonly List<bool> ListIsUserKey;
        private readonly List<bool> ListIsConstantKey;
        private readonly List<bool> ListIsLinearKey;
        private readonly List<float> ListUserTangent;

        public RacingMenuCurve()
        {
            ListKeyTime = new List<float>();
            ListKeyValue = new List<float>();
            ListIsUserKey = new List<bool>();
            ListIsConstantKey = new List<bool>();
            ListIsLinearKey = new List<bool>();
            ListUserTangent = new List<float>();
        }

        /// <summary>
        /// Keys are added in the order of their times.
        /// </summary>
        public RacingMenuCurve AddKey(float KeyTime, float KeyValue)
        {
            ListKeyTime.Add(KeyTime);
            ListKeyValue.Add(KeyValue);
            ListIsUserKey.Add(false);
            ListIsConstantKey.Add(false);
            ListIsLinearKey.Add(false);
            ListUserTangent.Add(0f);
            return this;
        }

        /// <summary>
        /// A CIM_CurveUser key, with the tangent it arrives and leaves with.
        /// </summary>
        public RacingMenuCurve AddUserKey(float KeyTime, float KeyValue, float Tangent)
        {
            ListKeyTime.Add(KeyTime);
            ListKeyValue.Add(KeyValue);
            ListIsUserKey.Add(true);
            ListIsConstantKey.Add(false);
            ListIsLinearKey.Add(false);
            ListUserTangent.Add(Tangent);
            return this;
        }

        /// <summary>
        /// A CIM_Constant key, with the tangent it arrives with. The track holds its value until the next key.
        /// </summary>
        public RacingMenuCurve AddConstantKey(float KeyTime, float KeyValue, float ArriveTangent)
        {
            ListKeyTime.Add(KeyTime);
            ListKeyValue.Add(KeyValue);
            ListIsUserKey.Add(true);
            ListIsConstantKey.Add(true);
            ListIsLinearKey.Add(false);
            ListUserTangent.Add(ArriveTangent);
            return this;
        }

        /// <summary>
        /// A CIM_Linear key: the value goes in a straight line from it to the next key.
        /// </summary>
        public RacingMenuCurve AddLinearKey(float KeyTime, float KeyValue)
        {
            ListKeyTime.Add(KeyTime);
            ListKeyValue.Add(KeyValue);
            ListIsUserKey.Add(false);
            ListIsConstantKey.Add(false);
            ListIsLinearKey.Add(true);
            ListUserTangent.Add(0f);
            return this;
        }

        public float GetEndTime()
        {
            return ListKeyTime[ListKeyTime.Count - 1];
        }

        public float GetValue(float CurveTime)
        {
            if (CurveTime <= ListKeyTime[0])
            {
                return ListKeyValue[0];
            }

            int LastKeyIndex = ListKeyTime.Count - 1;
            if (CurveTime >= ListKeyTime[LastKeyIndex])
            {
                return ListKeyValue[LastKeyIndex];
            }

            int StartKeyIndex = 0;
            while (CurveTime >= ListKeyTime[StartKeyIndex + 1])
            {
                ++StartKeyIndex;
            }

            if (ListIsConstantKey[StartKeyIndex])
            {
                return ListKeyValue[StartKeyIndex];
            }

            float SegmentLength = ListKeyTime[StartKeyIndex + 1] - ListKeyTime[StartKeyIndex];
            float S = (CurveTime - ListKeyTime[StartKeyIndex]) / SegmentLength;
            if (ListIsLinearKey[StartKeyIndex])
            {
                return MathHelper.Lerp(ListKeyValue[StartKeyIndex], ListKeyValue[StartKeyIndex + 1], S);
            }

            float S2 = S * S;
            float S3 = S2 * S;
            float StartValueWeight = 2f * S3 - 3f * S2 + 1f;
            float StartTangentWeight = S3 - 2f * S2 + S;
            float EndTangentWeight = S3 - S2;
            float EndValueWeight = -2f * S3 + 3f * S2;
            return StartValueWeight * ListKeyValue[StartKeyIndex] + StartTangentWeight * SegmentLength * GetTangent(StartKeyIndex)
                + EndTangentWeight * SegmentLength * GetTangent(StartKeyIndex + 1) + EndValueWeight * ListKeyValue[StartKeyIndex + 1];
        }

        private float GetTangent(int KeyIndex)
        {
            if (ListIsUserKey[KeyIndex])
            {
                return ListUserTangent[KeyIndex];
            }

            if (KeyIndex == 0 || KeyIndex == ListKeyTime.Count - 1)
            {
                return 0f;
            }

            return (ListKeyValue[KeyIndex + 1] - ListKeyValue[KeyIndex - 1]) / (ListKeyTime[KeyIndex + 1] - ListKeyTime[KeyIndex - 1]);
        }
    }
}
