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
        }

        public Vector3 Sample(Vector3 InitialCoordinates, float Frame)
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

            return CinematicScene.InterpolateVectorKeys(PreviousKey, NextKey, InitialCoordinates, Frame);
        }
    }
}
