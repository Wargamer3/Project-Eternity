using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The keys for one number of a camera, sorted by frame. Keys sharing a frame keep their scene order.
    /// </summary>
    public sealed class SceneCameraValueTrack
    {
        private readonly SceneCameraValueKey[] ArrayKey;
        private readonly int[] ArrayFrame;
        public readonly int FirstFrame;
        private readonly int FirstKeyIndex;

        public SceneCameraValueTrack(List<SceneCameraValueKey> ListKey)
        {
            ArrayKey = ListKey.ToArray();
            for (int K = 1; K < ArrayKey.Length; K++)
            {
                SceneCameraValueKey MovedKey = ArrayKey[K];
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

        public float Sample(float InitialValue, float Frame)
        {
            return SampleKeys(InitialValue, new SceneKeyMovement(), Frame);
        }

        private float SampleKeys(float InitialValue, SceneKeyMovement FirstMovement, float Frame)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, Frame, out PreviousIndex, out NextIndex);
            SceneCameraValueKey PreviousKey = null;
            SceneCameraValueKey NextKey = null;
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
                float StartSpeed = PreviousKey.GetDepartureSpeed(GetPassingSpeed(PreviousIndex, FirstMovement)).X;
                float EndSpeed = NextKey.GetArrivalSpeed(GetPassingSpeed(NextIndex, FirstMovement)).X;
                return MathHelper.Hermite(PreviousKey.GetValue(), StartSpeed * FrameCount, NextKey.GetValue(), EndSpeed * FrameCount, (Frame - PreviousKey.Frame) / FrameCount);
            }

            return CinematicScene.InterpolateCameraValue(PreviousKey, NextKey, InitialValue, Frame);
        }

        /// <summary>
        /// The movement that ends on a key. The one that ends on the first key, if any, starts from where a dialogue left the camera.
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

            float ValueChange = ArrayKey[KeyIndex].GetValue() - ArrayKey[PreviousIndex].GetValue();
            return new SceneKeyMovement(new Vector3(ValueChange, 0, 0), ArrayFrame[KeyIndex] - ArrayFrame[PreviousIndex], ArrayKey[KeyIndex].Easing);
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
        /// Samples keys that take over from a moving camera: until the first of them, it goes from where it was on the start frame to that key.
        /// </summary>
        public float SampleFrom(float StartValue, int StartFrame, float Frame)
        {
            SceneCameraValueKey FirstKey = ArrayKey[FirstKeyIndex];
            SceneKeyMovement FirstMovement = new SceneKeyMovement();
            if (!FirstKey.Cut)
            {
                FirstMovement = new SceneKeyMovement(new Vector3(FirstKey.GetValue() - StartValue, 0, 0), FirstKey.Frame - StartFrame, FirstKey.Easing);
            }

            if (FirstKey.Frame <= Frame)
            {
                return SampleKeys(StartValue, FirstMovement, Frame);
            }

            if (FirstKey.Cut)
            {
                return StartValue;
            }

            if (FirstKey.ArrivesSmoothly())
            {
                float EndSpeed = FirstKey.GetArrivalSpeed(GetPassingSpeed(0, FirstMovement)).X * FirstMovement.FrameCount;
                return MathHelper.Hermite(StartValue, 0, FirstKey.GetValue(), EndSpeed, (Frame - StartFrame) / FirstMovement.FrameCount);
            }

            float Progress = SceneKeyEasing.GetProgress(FirstKey.Easing, (Frame - StartFrame) / (FirstKey.Frame - StartFrame));
            return MathHelper.Lerp(StartValue, FirstKey.GetValue(), Progress);
        }
    }
}
