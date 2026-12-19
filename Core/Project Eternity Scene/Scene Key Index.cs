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
        private readonly Dictionary<string, SceneVectorTrack> DicCameraPositionTrackByCamera;
        private readonly Dictionary<string, SceneVectorTrack> DicCameraTargetTrackByCamera;
        private readonly Dictionary<string, SceneLensTrack> DicLensTrackByCamera;
        private readonly Dictionary<string, SceneVectorTrack> DicPositionTrackByObject;
        private readonly Dictionary<string, SceneVectorTrack> DicScaleTrackByObject;
        private readonly Dictionary<string, SceneRotationTrack> DicRotationTrackByObject;

        public SceneKeyIndex(CinematicScene Scene)
        {
            DicCameraPositionTrackByCamera = CreateVectorTracks(Scene.ListCameraPosition);
            DicCameraTargetTrackByCamera = CreateVectorTracks(Scene.ListCameraTarget);
            DicPositionTrackByObject = CreateVectorTracks(Scene.ListPosition);
            DicScaleTrackByObject = CreateVectorTracks(Scene.ListScale);

            Dictionary<string, List<SceneCameraLens>> DicLensKeyByCamera = new Dictionary<string, List<SceneCameraLens>>();
            foreach (SceneCameraLens LensKey in Scene.ListCameraLens)
            {
                List<SceneCameraLens> ListCameraKey;
                if (!DicLensKeyByCamera.TryGetValue(LensKey.CameraName, out ListCameraKey))
                {
                    ListCameraKey = new List<SceneCameraLens>();
                    DicLensKeyByCamera.Add(LensKey.CameraName, ListCameraKey);
                }

                ListCameraKey.Add(LensKey);
            }

            DicLensTrackByCamera = new Dictionary<string, SceneLensTrack>();
            foreach (KeyValuePair<string, List<SceneCameraLens>> CameraKeys in DicLensKeyByCamera)
            {
                DicLensTrackByCamera.Add(CameraKeys.Key, new SceneLensTrack(CameraKeys.Value));
            }

            Dictionary<string, List<SceneRotation>> DicRotationKeyByObject = new Dictionary<string, List<SceneRotation>>();
            foreach (SceneRotation RotationKey in Scene.ListRotation)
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

        public Vector3 GetCameraPosition(string CameraName, float Frame)
        {
            return SampleVector(DicCameraPositionTrackByCamera, CameraName, CinematicScene.DefaultCameraPosition, Frame);
        }

        public Vector3 GetCameraTarget(string CameraName, float Frame)
        {
            return SampleVector(DicCameraTargetTrackByCamera, CameraName, CinematicScene.DefaultCameraTarget, Frame);
        }

        public float GetCameraFieldOfView(string CameraName, float Frame)
        {
            SceneLensTrack CameraTrack;
            if (!DicLensTrackByCamera.TryGetValue(CameraName, out CameraTrack))
            {
                return CinematicScene.DefaultFieldOfView;
            }

            return CameraTrack.Sample(Frame);
        }

        public Vector3 GetObjectPosition(string ObjectName, Vector3 InitialPosition, float Frame)
        {
            return SampleVector(DicPositionTrackByObject, ObjectName, InitialPosition, Frame);
        }

        public Vector3 GetObjectScale(string ObjectName, Vector3 InitialScale, float Frame)
        {
            return SampleVector(DicScaleTrackByObject, ObjectName, InitialScale, Frame);
        }

        public Quaternion GetObjectRotation(string ObjectName, Quaternion InitialRotation, float Frame)
        {
            SceneRotationTrack ObjectTrack;
            if (!DicRotationTrackByObject.TryGetValue(ObjectName, out ObjectTrack))
            {
                return InitialRotation;
            }

            return ObjectTrack.Sample(InitialRotation, Frame);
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

        private static Vector3 SampleVector(Dictionary<string, SceneVectorTrack> DicTrackByObject, string ObjectName, Vector3 InitialCoordinates, float Frame)
        {
            SceneVectorTrack ObjectTrack;
            if (!DicTrackByObject.TryGetValue(ObjectName, out ObjectTrack))
            {
                return InitialCoordinates;
            }

            return ObjectTrack.Sample(InitialCoordinates, Frame);
        }
    }
}
