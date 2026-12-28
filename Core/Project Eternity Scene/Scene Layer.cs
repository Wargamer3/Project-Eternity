using System;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What an answer plays while the scene goes on: its timeline, between two frames of the played scene. The scene plays under it as if it wasn't there.
    /// The layer only takes the place of what its timeline holds, and gives it back when it ends.
    /// </summary>
    public sealed class SceneLayer
    {
        public readonly SceneAnswer Answer;
        // The timeline of the answer, its boxes joined.
        public readonly CinematicScene Timeline;
        public readonly int StartFrame;
        // The first frame without it.
        public readonly int EndFrame;
        // How many of its last frames bring what it moves back to where the scene has it.
        public readonly int ReturnFrames;

        public SceneLayer(SceneAnswer Answer, CinematicScene Timeline, int StartFrame, int EndFrame, int ReturnFrames)
        {
            this.Answer = Answer;
            this.Timeline = Timeline;
            this.StartFrame = StartFrame;
            this.EndFrame = EndFrame;
            this.ReturnFrames = ReturnFrames;
        }

        /// <summary>
        /// The same layer, stopped sooner by an answer that takes the place of the scene.
        /// </summary>
        public SceneLayer CreateStoppedLayer(int StopFrame)
        {
            if (StopFrame >= EndFrame)
            {
                return this;
            }

            return new SceneLayer(Answer, Timeline, StartFrame, StopFrame, 0);
        }

        public bool Covers(float SceneFrame)
        {
            return SceneFrame >= StartFrame && SceneFrame < EndFrame;
        }

        /// <summary>
        /// How much of the layer shows on one of its frames: 1, then less and less while it goes back to the scene.
        /// </summary>
        public float GetWeight(float SceneFrame)
        {
            float RemainingFrames = EndFrame - SceneFrame;
            if (RemainingFrames > ReturnFrames)
            {
                return 1;
            }

            return SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, RemainingFrames / (ReturnFrames + 1));
        }
    }
}
