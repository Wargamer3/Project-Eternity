using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The rotation keys of one object, sorted by frame. Keys sharing a frame keep their scene order.
    /// </summary>
    public sealed class SceneRotationTrack
    {
        private readonly SceneRotation[] ArrayKey;
        private readonly int[] ArrayFrame;
        public readonly int FirstFrame;
        private readonly int FirstKeyIndex;

        public SceneRotationTrack(List<SceneRotation> ListKey)
        {
            ArrayKey = ListKey.ToArray();
            for (int K = 1; K < ArrayKey.Length; K++)
            {
                SceneRotation MovedKey = ArrayKey[K];
                int InsertIndex = K - 1;
                while (InsertIndex >= 0 && ArrayKey[InsertIndex].Frame > MovedKey.Frame)
                {
                    ArrayKey[InsertIndex + 1] = ArrayKey[InsertIndex];
                    InsertIndex--;
                }

                ArrayKey[InsertIndex + 1] = MovedKey;
            }

            ArrayFrame = new int[ArrayKey.Length];
            for (int K = 0; K < ArrayKey.Length; K++)
            {
                ArrayFrame[K] = ArrayKey[K].Frame;
            }

            FirstFrame = ArrayFrame[0];
            FirstKeyIndex = SceneKeyIndex.FindFirstKey(ArrayFrame);
        }

        public Quaternion Sample(Quaternion InitialRotation, float Frame)
        {
            return SampleKeys(InitialRotation, new SceneKeyMovement(), Frame);
        }

        private Quaternion SampleKeys(Quaternion InitialRotation, SceneKeyMovement FirstMovement, float Frame)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, Frame, out PreviousIndex, out NextIndex);
            SceneRotation PreviousKey = null;
            SceneRotation NextKey = null;
            if (PreviousIndex >= 0)
            {
                PreviousKey = ArrayKey[PreviousIndex];
            }

            if (NextIndex >= 0)
            {
                NextKey = ArrayKey[NextIndex];
            }

            if (PreviousKey != null && NextKey != null && NextKey.ArrivesSmoothly())
            {
                int FrameCount = NextKey.Frame - PreviousKey.Frame;
                Vector3 StartSpeed = PreviousKey.GetDepartureSpeed(GetPassingSpeed(PreviousIndex, FirstMovement));
                Vector3 EndSpeed = NextKey.GetArrivalSpeed(GetPassingSpeed(NextIndex, FirstMovement));
                return TurnSmoothly(PreviousKey.GetOrientation(), StartSpeed * FrameCount, NextKey.GetOrientation(), EndSpeed * FrameCount, (Frame - PreviousKey.Frame) / FrameCount);
            }

            return CinematicScene.InterpolateRotation(PreviousKey, NextKey, InitialRotation, Frame);
        }

        /// <summary>
        /// The movement that ends on a key. The one that ends on the first key, if any, starts from where a dialogue left the object.
        /// </summary>
        private SceneKeyMovement GetMovement(int KeyIndex, SceneKeyMovement FirstMovement)
        {
            int PreviousIndex = SceneKeyIndex.FindKeyBefore(ArrayFrame, KeyIndex);
            if (PreviousIndex < 0)
            {
                return FirstMovement;
            }

            if (ArrayKey[KeyIndex].Cut)
            {
                return new SceneKeyMovement();
            }

            Vector3 Turn = GetTurn(ArrayKey[PreviousIndex].GetOrientation(), ArrayKey[KeyIndex].GetOrientation());
            return new SceneKeyMovement(Turn, ArrayFrame[KeyIndex] - ArrayFrame[PreviousIndex], ArrayKey[KeyIndex].Easing);
        }

        /// <summary>
        /// The speed the movements before and after a key give it.
        /// </summary>
        private Vector3 GetPassingSpeed(int KeyIndex, SceneKeyMovement FirstMovement)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, ArrayFrame[KeyIndex], out PreviousIndex, out NextIndex);
            if (NextIndex < 0)
            {
                return Vector3.Zero;
            }

            return SceneKeyMovement.GetPassingSpeed(GetMovement(PreviousIndex, FirstMovement), GetMovement(NextIndex, FirstMovement));
        }

        /// <summary>
        /// The shortest turn between two orientations, in degrees around each axis.
        /// </summary>
        public static Vector3 GetTurn(Quaternion StartRotation, Quaternion EndRotation)
        {
            Quaternion Turn = EndRotation * Quaternion.Inverse(StartRotation);
            if (Turn.W < 0)
            {
                Turn = -Turn;
            }

            Vector3 Axis = new Vector3(Turn.X, Turn.Y, Turn.Z);
            float AxisLength = Axis.Length();
            if (AxisLength == 0)
            {
                return Vector3.Zero;
            }

            return Axis * MathHelper.ToDegrees(2 * Convert.ToSingle(Math.Atan2(AxisLength, Turn.W))) / AxisLength;
        }

        private static Quaternion ApplyTurn(Quaternion Rotation, Vector3 Turn)
        {
            float Angle = Turn.Length();
            if (Angle == 0)
            {
                return Rotation;
            }

            return Quaternion.CreateFromAxisAngle(Turn / Angle, MathHelper.ToRadians(Angle)) * Rotation;
        }

        /// <summary>
        /// Goes from one orientation to another on a curve that leaves and arrives at the given speeds, in degrees over the whole movement.
        /// </summary>
        private static Quaternion TurnSmoothly(Quaternion StartRotation, Vector3 StartSpeed, Quaternion EndRotation, Vector3 EndSpeed, float Progress)
        {
            // A Bezier curve on rotations: its two inner points lie a third of the movement away from its ends.
            Quaternion StartPoint = ApplyTurn(StartRotation, StartSpeed / 3);
            Quaternion EndPoint = ApplyTurn(EndRotation, -EndSpeed / 3);
            Quaternion FirstStep = Quaternion.Slerp(StartRotation, StartPoint, Progress);
            Quaternion MiddleStep = Quaternion.Slerp(StartPoint, EndPoint, Progress);
            Quaternion LastStep = Quaternion.Slerp(EndPoint, EndRotation, Progress);
            return Quaternion.Slerp(Quaternion.Slerp(FirstStep, MiddleStep, Progress), Quaternion.Slerp(MiddleStep, LastStep, Progress), Progress);
        }

        /// <summary>
        /// Samples keys that take over from a moving object: until the first of them, it goes from where it was on the start frame to that key.
        /// </summary>
        public Quaternion SampleFrom(Quaternion StartRotation, int StartFrame, float Frame)
        {
            SceneRotation FirstKey = ArrayKey[FirstKeyIndex];
            SceneKeyMovement FirstMovement = new SceneKeyMovement();
            if (!FirstKey.Cut)
            {
                FirstMovement = new SceneKeyMovement(GetTurn(StartRotation, FirstKey.GetOrientation()), FirstKey.Frame - StartFrame, FirstKey.Easing);
            }

            if (FirstKey.Frame <= Frame)
            {
                return SampleKeys(StartRotation, FirstMovement, Frame);
            }

            if (FirstKey.Cut)
            {
                return StartRotation;
            }

            if (FirstKey.ArrivesSmoothly())
            {
                Vector3 EndSpeed = FirstKey.GetArrivalSpeed(GetPassingSpeed(0, FirstMovement)) * FirstMovement.FrameCount;
                return TurnSmoothly(StartRotation, Vector3.Zero, FirstKey.GetOrientation(), EndSpeed, (Frame - StartFrame) / FirstMovement.FrameCount);
            }

            float Progress = SceneKeyEasing.GetProgress(FirstKey.Easing, (Frame - StartFrame) / (FirstKey.Frame - StartFrame));
            return Quaternion.Slerp(StartRotation, FirstKey.GetOrientation(), Progress);
        }
    }
}
