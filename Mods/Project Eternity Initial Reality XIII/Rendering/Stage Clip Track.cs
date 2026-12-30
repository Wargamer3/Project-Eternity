using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The places or the turns that a clip gives to one joint.
    /// </summary>
    public sealed class StageClipTrack
    {
        private readonly int JointIndex;
        // Whether it turns the joint; it moves it otherwise.
        private readonly bool IsTurn;
        private readonly float[] ArraySecond;
        // The four numbers of a turn, or the three of a place.
        private readonly Vector4[] ArrayValue;
        // The key before the last moment that was asked for: the next one is seldom far from it.
        private int KeyIndex;

        public StageClipTrack(int JointIndex, bool IsTurn, List<float> ListSecond, List<Vector4> ListValue)
        {
            this.JointIndex = JointIndex;
            this.IsTurn = IsTurn;
            ArraySecond = ListSecond.ToArray();
            ArrayValue = ListValue.ToArray();
            if (IsTurn)
            {
                // The same turn can be written in two ways: each key takes the nearest to the one before.
                for (int K = 1; K < ArrayValue.Length; K++)
                {
                    if (Vector4.Dot(ArrayValue[K], ArrayValue[K - 1]) < 0)
                    {
                        ArrayValue[K] = -ArrayValue[K];
                    }
                }
            }
        }

        public void ApplyTo(StageJointPose Pose, float Seconds)
        {
            Vector4 Value = GetValue(Seconds);
            if (IsTurn)
            {
                Pose.SetTurn(JointIndex, Quaternion.Normalize(new Quaternion(Value.X, Value.Y, Value.Z, Value.W)));
            }
            else
            {
                Pose.SetPlace(JointIndex, new Vector3(Value.X, Value.Y, Value.Z));
            }
        }

        private Vector4 GetValue(float Seconds)
        {
            while (KeyIndex > 0 && ArraySecond[KeyIndex] > Seconds)
            {
                KeyIndex--;
            }

            while (KeyIndex + 1 < ArraySecond.Length && ArraySecond[KeyIndex + 1] <= Seconds)
            {
                KeyIndex++;
            }

            if (KeyIndex + 1 == ArraySecond.Length || Seconds <= ArraySecond[KeyIndex])
            {
                return ArrayValue[KeyIndex];
            }

            float Share = (Seconds - ArraySecond[KeyIndex]) / (ArraySecond[KeyIndex + 1] - ArraySecond[KeyIndex]);
            return Vector4.Lerp(ArrayValue[KeyIndex], ArrayValue[KeyIndex + 1], Share);
        }
    }
}
