using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What moves an object or a camera from one key to the next one of its track.
    /// </summary>
    public static class SceneMovement
    {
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

        /// <summary>
        /// Moves an entry some frames later, with the frame a clip ends on.
        /// </summary>
        public static void MoveEvent(SceneEvent MovedEvent, int AddedFrames)
        {
            MovedEvent.Frame += AddedFrames;
            SceneModelClip ModelClip = MovedEvent as SceneModelClip;
            if (ModelClip != null && ModelClip.EndFrame >= 0)
            {
                ModelClip.EndFrame += AddedFrames;
            }

            SceneAnimation AnimationClip = MovedEvent as SceneAnimation;
            if (AnimationClip != null && AnimationClip.StopFrame >= 0)
            {
                AnimationClip.StopFrame += AddedFrames;
            }
        }

        public static int CompareFrames(SceneEvent FirstEvent, SceneEvent SecondEvent)
        {
            return FirstEvent.Frame.CompareTo(SecondEvent.Frame);
        }
    }
}
