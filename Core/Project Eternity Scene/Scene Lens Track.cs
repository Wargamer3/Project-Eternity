using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The lens keys of one camera, sorted by frame. Keys sharing a frame keep their scene order.
    /// </summary>
    public sealed class SceneLensTrack
    {
        private readonly SceneCameraLens[] ArrayKey;
        private readonly int[] ArrayFrame;

        public SceneLensTrack(List<SceneCameraLens> ListKey)
        {
            ArrayKey = ListKey.ToArray();
            for (int K = 1; K < ArrayKey.Length; K++)
            {
                SceneCameraLens MovedKey = ArrayKey[K];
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
        }

        public float Sample(float Frame)
        {
            int PreviousIndex;
            int NextIndex;
            SceneKeyIndex.FindKeys(ArrayFrame, Frame, out PreviousIndex, out NextIndex);
            SceneCameraLens PreviousKey = null;
            SceneCameraLens NextKey = null;
            if (PreviousIndex >= 0)
            {
                PreviousKey = ArrayKey[PreviousIndex];
            }

            if (NextIndex >= 0)
            {
                NextKey = ArrayKey[NextIndex];
            }

            return CinematicScene.InterpolateFieldOfView(PreviousKey, NextKey, Frame);
        }
    }
}
