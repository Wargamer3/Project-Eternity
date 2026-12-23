using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The position, scale or camera keys of one object or camera, sorted by frame. Keys sharing a frame keep their scene order.
    /// </summary>
    public sealed class SceneVectorTrack
    {
        private readonly SceneVectorKey[] ArrayKey;
        private readonly int[] ArrayFrame;
        public readonly int FirstFrame;
        private readonly int FirstKeyIndex;

        public SceneVectorTrack(List<SceneVectorKey> ListKey)
        {
            ArrayKey = ListKey.ToArray();
            for (int K = 1; K < ArrayKey.Length; K++)
            {
                SceneVectorKey MovedKey = ArrayKey[K];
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

        public Vector3 Sample(Vector3 InitialCoordinates, float Frame)
        {
            return SampleKeys(InitialCoordinates, new SceneKeyMovement(), Frame);
        }

        private Vector3 SampleKeys(Vector3 InitialCoordinates, SceneKeyMovement FirstMovement, float Frame)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, Frame, out PreviousIndex, out NextIndex);
            SceneVectorKey PreviousKey = null;
            SceneVectorKey NextKey = null;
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
                Vector3 StartSpeed = PreviousKey.GetDepartureSpeed(GetPassingSpeed(PreviousIndex, InitialCoordinates, FirstMovement));
                Vector3 EndSpeed = NextKey.GetArrivalSpeed(GetPassingSpeed(NextIndex, InitialCoordinates, FirstMovement));
                Vector3 PreviousCoordinates = CinematicScene.ReadVector(PreviousKey.Coordinates, InitialCoordinates);
                Vector3 NextCoordinates = CinematicScene.ReadVector(NextKey.Coordinates, InitialCoordinates);
                return Vector3.Hermite(PreviousCoordinates, StartSpeed * FrameCount, NextCoordinates, EndSpeed * FrameCount, (Frame - PreviousKey.Frame) / FrameCount);
            }

            return CinematicScene.InterpolateVectorKeys(PreviousKey, NextKey, InitialCoordinates, Frame);
        }

        /// <summary>
        /// The movement that ends on a key. The one that ends on the first key, if any, starts from where a dialogue left the object.
        /// </summary>
        private SceneKeyMovement GetMovement(int KeyIndex, Vector3 InitialCoordinates, SceneKeyMovement FirstMovement)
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

            Vector3 PreviousCoordinates = CinematicScene.ReadVector(ArrayKey[PreviousIndex].Coordinates, InitialCoordinates);
            Vector3 NextCoordinates = CinematicScene.ReadVector(ArrayKey[KeyIndex].Coordinates, InitialCoordinates);
            return new SceneKeyMovement(NextCoordinates - PreviousCoordinates, ArrayFrame[KeyIndex] - ArrayFrame[PreviousIndex], ArrayKey[KeyIndex].Easing);
        }

        /// <summary>
        /// The speed the movements before and after a key give it.
        /// </summary>
        private Vector3 GetPassingSpeed(int KeyIndex, Vector3 InitialCoordinates, SceneKeyMovement FirstMovement)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, ArrayFrame[KeyIndex], out PreviousIndex, out NextIndex);
            if (NextIndex < 0)
            {
                return Vector3.Zero;
            }

            return SceneKeyMovement.GetPassingSpeed(GetMovement(PreviousIndex, InitialCoordinates, FirstMovement), GetMovement(NextIndex, InitialCoordinates, FirstMovement));
        }

        /// <summary>
        /// Samples keys that take over from a moving object: until the first of them, it goes from where it was on the start frame to that key.
        /// </summary>
        public Vector3 SampleFrom(Vector3 StartCoordinates, int StartFrame, Vector3 InitialCoordinates, float Frame)
        {
            SceneVectorKey FirstKey = ArrayKey[FirstKeyIndex];
            SceneKeyMovement FirstMovement = new SceneKeyMovement();
            Vector3 FirstCoordinates = CinematicScene.ReadVector(FirstKey.Coordinates, InitialCoordinates);
            if (!FirstKey.Cut)
            {
                FirstMovement = new SceneKeyMovement(FirstCoordinates - StartCoordinates, FirstKey.Frame - StartFrame, FirstKey.Easing);
            }

            if (FirstKey.Frame <= Frame)
            {
                return SampleKeys(InitialCoordinates, FirstMovement, Frame);
            }

            if (FirstKey.Cut)
            {
                return StartCoordinates;
            }

            if (FirstKey.ArrivesSmoothly())
            {
                Vector3 EndSpeed = FirstKey.GetArrivalSpeed(GetPassingSpeed(0, InitialCoordinates, FirstMovement)) * FirstMovement.FrameCount;
                return Vector3.Hermite(StartCoordinates, Vector3.Zero, FirstCoordinates, EndSpeed, (Frame - StartFrame) / FirstMovement.FrameCount);
            }

            float Progress = SceneKeyEasing.GetProgress(FirstKey.Easing, (Frame - StartFrame) / (FirstKey.Frame - StartFrame));
            return Vector3.Lerp(StartCoordinates, FirstCoordinates, Progress);
        }
    }
}
