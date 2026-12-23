using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Where one object or camera is when a segment of the scene starts, kept so the segments before it are only gone through once.
    /// A position or a scale uses the first three numbers of a pose, a rotation all four, a single number only X.
    /// </summary>
    public sealed class SceneMotionStart
    {
        // The last segment that moves the object, up to the one that starts.
        public readonly int SegmentIndex;
        // The pose the object has before its first key. The start only counts for it: an editor can place the object elsewhere.
        public readonly Vector4 InitialPose;
        public readonly Vector4 StartPose;

        public SceneMotionStart(int SegmentIndex, Vector4 InitialPose, Vector4 StartPose)
        {
            this.SegmentIndex = SegmentIndex;
            this.InitialPose = InitialPose;
            this.StartPose = StartPose;
        }
    }
}
