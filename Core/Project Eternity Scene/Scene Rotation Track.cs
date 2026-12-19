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
        }

        public Quaternion Sample(Quaternion InitialRotation, float Frame)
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

            return CinematicScene.InterpolateRotation(PreviousKey, NextKey, InitialRotation, Frame);
        }
    }
}
