using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// An object or a camera that goes from one key to the next one of its track.
    /// </summary>
    public sealed class SceneMovement
    {
        public readonly string ObjectName;
        public readonly int StartFrame;
        public readonly int EndFrame;

        public SceneMovement(string ObjectName, int StartFrame, int EndFrame)
        {
            this.ObjectName = ObjectName;
            this.StartFrame = StartFrame;
            this.EndFrame = EndFrame;
        }

        /// <summary>
        /// Whether something changes between two keys that follow each other. An object that waits on its place doesn't move.
        /// </summary>
        public static bool Moves(SceneMovingKey PreviousKey, SceneMovingKey NextKey)
        {
            if (NextKey.Cut)
            {
                return false;
            }

            if (PreviousKey is SceneVectorKey)
            {
                return ((SceneVectorKey)PreviousKey).Coordinates != ((SceneVectorKey)NextKey).Coordinates;
            }

            if (PreviousKey is SceneRotation)
            {
                return ((SceneRotation)PreviousKey).GetOrientation() != ((SceneRotation)NextKey).GetOrientation();
            }

            return ((SceneCameraValueKey)PreviousKey).GetValue() != ((SceneCameraValueKey)NextKey).GetValue();
        }

        public static string GetObjectName(SceneMovingKey MovingKey)
        {
            if (MovingKey is SceneVectorKey)
            {
                return ((SceneVectorKey)MovingKey).ObjectName;
            }

            if (MovingKey is SceneRotation)
            {
                return ((SceneRotation)MovingKey).ObjectName;
            }

            return ((SceneCameraValueKey)MovingKey).CameraName;
        }

        public static int CompareFrames(SceneEvent FirstEvent, SceneEvent SecondEvent)
        {
            return FirstEvent.Frame.CompareTo(SecondEvent.Frame);
        }
    }
}
