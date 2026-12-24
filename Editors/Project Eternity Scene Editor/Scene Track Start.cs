using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// How a box takes an object or a camera over from the boxes before it.
    /// </summary>
    public sealed class SceneTrackStart
    {
        // The first key the box moves it with.
        public readonly SceneMovingKey FirstKey;
        // Where the boxes before leave it.
        public readonly Vector4 LeftPose;
        // Whether it is suddenly elsewhere on the first frame of the box.
        public readonly bool Jumps;

        public SceneTrackStart(SceneMovingKey FirstKey, Vector4 LeftPose, bool Jumps)
        {
            this.FirstKey = FirstKey;
            this.LeftPose = LeftPose;
            this.Jumps = Jumps;
        }

        /// <summary>
        /// Whether the box moves it from wherever it was left, without a place of its own to start from.
        /// </summary>
        public bool MovesOn()
        {
            return FirstKey.Frame > 0 && !FirstKey.Cut;
        }
    }
}
