using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The camera and transform keys of one scene grouped by camera or object and sorted by frame, so a frame finds its two keys
    /// with a binary search instead of reading every key of the scene. A stage builds it; an edited scene is loaded again.
    /// </summary>
    public sealed class SceneKeyIndex
    {
        public enum VectorTracks { CameraPosition, CameraTarget, Position, Scale }
        public enum CameraValues { FieldOfView, Roll }

        private readonly Dictionary<string, SceneVectorTrack> DicCameraPositionTrackByCamera;
        private readonly Dictionary<string, SceneVectorTrack> DicCameraTargetTrackByCamera;
        private readonly Dictionary<string, SceneCameraValueTrack> DicFieldOfViewTrackByCamera;
        private readonly Dictionary<string, SceneCameraValueTrack> DicRollTrackByCamera;
        private readonly Dictionary<string, SceneVectorTrack> DicPositionTrackByObject;
        private readonly Dictionary<string, SceneVectorTrack> DicScaleTrackByObject;
        private readonly Dictionary<string, SceneRotationTrack> DicRotationTrackByObject;

        public SceneKeyIndex(CinematicScene Scene)
        {
            DicCameraPositionTrackByCamera = CreateVectorTracks(Scene.ListCameraPosition);
            DicCameraTargetTrackByCamera = CreateVectorTracks(Scene.ListCameraTarget);
            // The keys of the attachments come last: they place the object whatever else is on their frame.
            List<SceneVectorKey> ListPositionKey = new List<SceneVectorKey>(Scene.ListPosition);
            List<SceneVectorKey> ListScaleKey = new List<SceneVectorKey>(Scene.ListScale);
            List<SceneRotation> ListRotationKey = new List<SceneRotation>(Scene.ListRotation);
            foreach (SceneAttachment Attachment in Scene.ListAttachment)
            {
                ListPositionKey.Add(Attachment.GetPositionKey());
                ListScaleKey.Add(Attachment.GetScaleKey());
                ListRotationKey.Add(Attachment.GetRotationKey());
            }

            DicPositionTrackByObject = CreateVectorTracks(ListPositionKey);
            DicScaleTrackByObject = CreateVectorTracks(ListScaleKey);

            DicFieldOfViewTrackByCamera = CreateCameraValueTracks(new List<SceneCameraValueKey>(Scene.ListCameraLens));
            DicRollTrackByCamera = CreateCameraValueTracks(new List<SceneCameraValueKey>(Scene.ListCameraRoll));

            Dictionary<string, List<SceneRotation>> DicRotationKeyByObject = new Dictionary<string, List<SceneRotation>>();
            foreach (SceneRotation RotationKey in ListRotationKey)
            {
                List<SceneRotation> ListObjectKey;
                if (!DicRotationKeyByObject.TryGetValue(RotationKey.ObjectName, out ListObjectKey))
                {
                    ListObjectKey = new List<SceneRotation>();
                    DicRotationKeyByObject.Add(RotationKey.ObjectName, ListObjectKey);
                }

                ListObjectKey.Add(RotationKey);
            }

            DicRotationTrackByObject = new Dictionary<string, SceneRotationTrack>();
            foreach (KeyValuePair<string, List<SceneRotation>> ObjectKeys in DicRotationKeyByObject)
            {
                DicRotationTrackByObject.Add(ObjectKeys.Key, new SceneRotationTrack(ObjectKeys.Value));
            }
        }

        /// <summary>
        /// The keys of one object or camera; null when it has none.
        /// </summary>
        public SceneVectorTrack GetVectorTrack(VectorTracks Track, string ObjectName)
        {
            Dictionary<string, SceneVectorTrack> DicTrackByObject;
            switch (Track)
            {
                case VectorTracks.CameraPosition:
                    DicTrackByObject = DicCameraPositionTrackByCamera;
                    break;

                case VectorTracks.CameraTarget:
                    DicTrackByObject = DicCameraTargetTrackByCamera;
                    break;

                case VectorTracks.Position:
                    DicTrackByObject = DicPositionTrackByObject;
                    break;

                default:
                    DicTrackByObject = DicScaleTrackByObject;
                    break;
            }

            SceneVectorTrack ObjectTrack;
            DicTrackByObject.TryGetValue(ObjectName, out ObjectTrack);
            return ObjectTrack;
        }

        public SceneRotationTrack GetRotationTrack(string ObjectName)
        {
            SceneRotationTrack ObjectTrack;
            DicRotationTrackByObject.TryGetValue(ObjectName, out ObjectTrack);
            return ObjectTrack;
        }

        public SceneCameraValueTrack GetCameraValueTrack(CameraValues Value, string CameraName)
        {
            Dictionary<string, SceneCameraValueTrack> DicTrackByCamera = DicFieldOfViewTrackByCamera;
            if (Value == CameraValues.Roll)
            {
                DicTrackByCamera = DicRollTrackByCamera;
            }

            SceneCameraValueTrack CameraTrack;
            DicTrackByCamera.TryGetValue(CameraName, out CameraTrack);
            return CameraTrack;
        }

        /// <summary>
        /// The key a frame starts from, the last one at or before it, and the key it moves toward, the last of the keys on the first
        /// frame after it; -1 when there is none. Keys sharing a frame keep their scene order, as the scene's own samplers read them.
        /// </summary>
        public static void FindKeys(int[] ArrayFrame, float Frame, out int PreviousIndex, out int NextIndex)
        {
            int Low = 0;
            int High = ArrayFrame.Length;
            while (Low < High)
            {
                int Middle = (Low + High) / 2;
                if (ArrayFrame[Middle] <= Frame)
                {
                    Low = Middle + 1;
                }
                else
                {
                    High = Middle;
                }
            }

            PreviousIndex = Low - 1;
            NextIndex = -1;
            if (Low < ArrayFrame.Length)
            {
                NextIndex = Low;
                while (NextIndex + 1 < ArrayFrame.Length && ArrayFrame[NextIndex + 1] == ArrayFrame[Low])
                {
                    NextIndex++;
                }
            }
        }

        /// <summary>
        /// The key a track starts with: the last of those on its first frame.
        /// </summary>
        public static int FindFirstKey(int[] ArrayFrame)
        {
            int FirstIndex = 0;
            while (FirstIndex + 1 < ArrayFrame.Length && ArrayFrame[FirstIndex + 1] == ArrayFrame[0])
            {
                FirstIndex++;
            }

            return FirstIndex;
        }

        /// <summary>
        /// The last key on the frame before that of a key; -1 when there is none.
        /// </summary>
        public static int FindKeyBefore(int[] ArrayFrame, int KeyIndex)
        {
            int PreviousIndex = KeyIndex - 1;
            while (PreviousIndex >= 0 && ArrayFrame[PreviousIndex] == ArrayFrame[KeyIndex])
            {
                PreviousIndex--;
            }

            return PreviousIndex;
        }

        private static Dictionary<string, SceneCameraValueTrack> CreateCameraValueTracks(List<SceneCameraValueKey> ListKey)
        {
            Dictionary<string, List<SceneCameraValueKey>> DicKeyByCamera = new Dictionary<string, List<SceneCameraValueKey>>();
            foreach (SceneCameraValueKey ValueKey in ListKey)
            {
                List<SceneCameraValueKey> ListCameraKey;
                if (!DicKeyByCamera.TryGetValue(ValueKey.CameraName, out ListCameraKey))
                {
                    ListCameraKey = new List<SceneCameraValueKey>();
                    DicKeyByCamera.Add(ValueKey.CameraName, ListCameraKey);
                }

                ListCameraKey.Add(ValueKey);
            }

            Dictionary<string, SceneCameraValueTrack> DicTrackByCamera = new Dictionary<string, SceneCameraValueTrack>();
            foreach (KeyValuePair<string, List<SceneCameraValueKey>> CameraKeys in DicKeyByCamera)
            {
                DicTrackByCamera.Add(CameraKeys.Key, new SceneCameraValueTrack(CameraKeys.Value));
            }

            return DicTrackByCamera;
        }

        private static Dictionary<string, SceneVectorTrack> CreateVectorTracks(List<SceneVectorKey> ListKey)
        {
            Dictionary<string, List<SceneVectorKey>> DicKeyByObject = new Dictionary<string, List<SceneVectorKey>>();
            foreach (SceneVectorKey TransformKey in ListKey)
            {
                List<SceneVectorKey> ListObjectKey;
                if (!DicKeyByObject.TryGetValue(TransformKey.ObjectName, out ListObjectKey))
                {
                    ListObjectKey = new List<SceneVectorKey>();
                    DicKeyByObject.Add(TransformKey.ObjectName, ListObjectKey);
                }

                ListObjectKey.Add(TransformKey);
            }

            Dictionary<string, SceneVectorTrack> DicTrackByObject = new Dictionary<string, SceneVectorTrack>();
            foreach (KeyValuePair<string, List<SceneVectorKey>> ObjectKeys in DicKeyByObject)
            {
                DicTrackByObject.Add(ObjectKeys.Key, new SceneVectorTrack(ObjectKeys.Value));
            }

            return DicTrackByObject;
        }
    }
}
