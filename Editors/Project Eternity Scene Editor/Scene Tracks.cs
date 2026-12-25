using System;
using System.Collections.Generic;
using System.Drawing;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Makes the tracks that show a timeline: which ones there are, what they hold and their colors. What the scene names has its tracks, even those the timeline leaves empty.
    /// </summary>
    public static class SceneTracks
    {
        /// <summary>
        /// The tracks of everything the scene plays, with the answers it is shown through.
        /// </summary>
        public static List<SceneWorkbenchTrack> GetSceneTracks(CinematicScene Scene, SceneShownPath ShownPath)
        {
            SceneRouteEntries RouteEntries = new SceneRouteEntries(ShownPath);
            return SceneRouteTrack.LinkTracks(ShownPath, RouteEntries, GetTimelineTracks(Scene, RouteEntries.GatheredScene, true));
        }

        /// <summary>
        /// The tracks of a box, or those of the whole scene with what sets its stage.
        /// </summary>
        public static List<SceneWorkbenchTrack> GetTimelineTracks(CinematicScene Scene, CinematicScene TrackScene, bool WholeScene)
        {
            List<SceneWorkbenchTrack> ListSceneTrack = new List<SceneWorkbenchTrack>();
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera changes", TrackScene.ListCameraCut, typeof(SceneCameraCut), Color.SkyBlue, nameof(SceneCameraCut.DissolveFrames)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Dialogue", TrackScene.ListDialogue, typeof(SceneDialogue), Color.Goldenrod, nameof(SceneDialogue.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Buttons", TrackScene.ListButtonPrompt, typeof(SceneButtonPrompt), Color.PaleVioletRed, nameof(SceneButtonPrompt.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Audio", TrackScene.ListAudio, typeof(SceneAudio), Color.LightGreen, nameof(SceneAudio.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Videos", TrackScene.ListVideo, typeof(SceneVideo), Color.SteelBlue, string.Empty));
            AddStageObjectTracks(ListSceneTrack, Scene, TrackScene, WholeScene);
            AddCameraTracks(ListSceneTrack, Scene, TrackScene);
            ListSceneTrack.Add(new SceneWorkbenchTrack("Lighting", TrackScene.ListLight, typeof(SceneLight), Color.Khaki, nameof(SceneLight.BlendFrames)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Point lights", TrackScene.ListPointLight, typeof(ScenePointLight), Color.Orange, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Fades", TrackScene.ListFade, typeof(SceneFade), Color.Gainsboro, nameof(SceneFade.Duration)));
            ListSceneTrack.Add(CreateColorTrack(TrackScene));
            ListSceneTrack.Add(CreateFilmTrack(TrackScene));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Camera shake", TrackScene.ListShake, typeof(SceneShake), Color.Salmon, nameof(SceneShake.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Light dimming", TrackScene.ListLightingTransition, typeof(SceneLightingTransition), Color.Khaki, nameof(SceneLightingTransition.Duration)));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Signal waits", TrackScene.ListSignalWait, typeof(SceneSignalWait), Color.Cyan, string.Empty));
            ListSceneTrack.Add(new SceneWorkbenchTrack("Transparency", TrackScene.ListTransparency, typeof(SceneTransparency), Color.MediumPurple, string.Empty));
            return ListSceneTrack;
        }

        /// <summary>
        /// The tracks of a dialogue page: it can only move what is on the stage already.
        /// </summary>
        public static List<SceneWorkbenchTrack> GetPageTracks(CinematicScene Scene, CinematicScene PageMotion)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            List<SceneWorkbenchTrack> ListPageTrack = new List<SceneWorkbenchTrack>();
            ListPageTrack.Add(new SceneWorkbenchTrack("Camera changes", PageMotion.ListCameraCut, typeof(SceneCameraCut), Color.SkyBlue, nameof(SceneCameraCut.DissolveFrames)));
            ListPageTrack.Add(new SceneWorkbenchTrack("Audio", PageMotion.ListAudio, typeof(SceneAudio), Color.LightGreen, nameof(SceneAudio.Duration)));
            ListPageTrack.Add(CreateColorTrack(PageMotion));
            ListPageTrack.Add(CreateFilmTrack(PageMotion));
            HashSet<string> SetStageModelName = SceneNames.GetStageModelNames(Scene);
            SortedSet<string> SetStageObjectName = SceneNames.GetStageObjectNames(Scene);
            SetStageObjectName.UnionWith(SetStageModelName);
            SetStageObjectName.UnionWith(SceneNames.GetAnimationNames(Scene));
            foreach (string StageObjectName in SetStageObjectName)
            {
                ListPageTrack.Add(new SceneWorkbenchTrack(Group, StageObjectName));
                AddTransformTracks(ListPageTrack, PageMotion, StageObjectName);
                if (SetStageModelName.Contains(StageObjectName))
                {
                    AddAttachmentTrack(ListPageTrack, PageMotion, StageObjectName);
                    AddModelClipTrack(ListPageTrack, PageMotion, StageObjectName);
                    AddFaceTracks(ListPageTrack, Scene, PageMotion, StageObjectName);
                }
            }

            AddCameraTracks(ListPageTrack, Scene, PageMotion);
            return ListPageTrack;
        }

        private static void AddStageObjectTracks(List<SceneWorkbenchTrack> ListSceneTrack, CinematicScene Scene, CinematicScene TrackScene, bool WholeScene)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            HashSet<string> SetStageModelName = SceneNames.GetStageModelNames(Scene);
            HashSet<string> SetAnimationName = SceneNames.GetAnimationNames(Scene);
            HashSet<string> SetOverlayName = SceneNames.GetOverlayNames(Scene);
            SortedSet<string> SetStageObjectName = SceneNames.GetStageObjectNames(Scene);
            SetStageObjectName.UnionWith(SetStageModelName);
            SetStageObjectName.UnionWith(SetAnimationName);
            SortedSet<string> SetObjectGroupName = new SortedSet<string>(SetStageObjectName, StringComparer.Ordinal);
            SetObjectGroupName.UnionWith(SetOverlayName);
            SetObjectGroupName.UnionWith(SceneNames.GetOpacityTargetNames(Scene));
            foreach (string ObjectGroupName in SetObjectGroupName)
            {
                ListSceneTrack.Add(new SceneWorkbenchTrack(Group, ObjectGroupName));
                if (SetAnimationName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Animation clips", TrackScene.ListAnimation, typeof(SceneAnimation), Color.Plum, nameof(SceneAnimation.StopFrame), Group, ObjectGroupName, nameof(SceneAnimation.Name)));
                }

                if (SetOverlayName.Contains(ObjectGroupName))
                {
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Overlay placements", TrackScene.ListOverlay, typeof(SceneOverlay), Color.LightSkyBlue, string.Empty, Group, ObjectGroupName, nameof(SceneOverlay.Name)));
                }

                if (SetStageObjectName.Contains(ObjectGroupName))
                {
                    AddTransformTracks(ListSceneTrack, TrackScene, ObjectGroupName);
                }

                if (SetStageModelName.Contains(ObjectGroupName))
                {
                    AddAttachmentTrack(ListSceneTrack, TrackScene, ObjectGroupName);
                }

                ListSceneTrack.Add(new SceneWorkbenchTrack("Opacity", TrackScene.ListOpacity, typeof(SceneOpacity), Color.MediumVioletRed, string.Empty, Group, ObjectGroupName, nameof(SceneOpacity.ObjectName)));
                if (SetStageModelName.Contains(ObjectGroupName))
                {
                    AddFaceTracks(ListSceneTrack, Scene, TrackScene, ObjectGroupName);
                    if (WholeScene)
                    {
                        ListSceneTrack.Add(new SceneWorkbenchTrack("Mouth textures", Scene.ListMouthTexture, typeof(SceneMouthTexture), Color.Pink, string.Empty, Group, ObjectGroupName, nameof(SceneMouthTexture.ModelName)));
                    }

                    ListSceneTrack.Add(new SceneWorkbenchTrack("Material UV", TrackScene.ListMaterialUv, typeof(SceneMaterialUvKey), Color.Aqua, string.Empty, Group, ObjectGroupName, nameof(SceneMaterialUvKey.ModelName)));
                    AddModelClipTrack(ListSceneTrack, TrackScene, ObjectGroupName);
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Object fog", TrackScene.ListObjectFog, typeof(SceneObjectFog), Color.LightSlateGray, string.Empty, Group, ObjectGroupName, nameof(SceneObjectFog.ModelName)));
                    ListSceneTrack.Add(new SceneWorkbenchTrack("Shadow", TrackScene.ListShadow, typeof(SceneShadow), Color.DimGray, string.Empty, Group, ObjectGroupName, nameof(SceneShadow.ModelName)));
                }
            }
        }

        private static void AddTransformTracks(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ObjectName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Position", TrackScene.ListPosition, typeof(ScenePositionKey), Color.LightSkyBlue, string.Empty, Group, ObjectName, nameof(SceneVectorKey.ObjectName)));
            ListTrack.Add(new SceneWorkbenchTrack("Rotation", TrackScene.ListRotation, typeof(SceneRotation), Color.Coral, string.Empty, Group, ObjectName, nameof(SceneRotation.ObjectName)));
            ListTrack.Add(new SceneWorkbenchTrack("Scale", TrackScene.ListScale, typeof(SceneScaleKey), Color.LightBlue, string.Empty, Group, ObjectName, nameof(SceneVectorKey.ObjectName)));
        }

        private static void AddAttachmentTrack(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ModelName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Attachments", TrackScene.ListAttachment, typeof(SceneAttachment), Color.Gold, string.Empty, Group, ModelName, nameof(SceneAttachment.ObjectName)));
        }

        private static void AddModelClipTrack(List<SceneWorkbenchTrack> ListTrack, CinematicScene TrackScene, string ModelName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Model clips", TrackScene.ListModelClip, typeof(SceneModelClip), Color.MediumAquamarine, nameof(SceneModelClip.EndFrame), Group, ModelName, nameof(SceneModelClip.ModelName)));
            ListTrack.Add(new SceneWorkbenchTrack("Gestures", TrackScene.ListGesture, typeof(SceneGesture), Color.Khaki, nameof(SceneGesture.Duration), Group, ModelName, nameof(SceneGesture.ModelName)));
        }

        private static void AddFaceTracks(List<SceneWorkbenchTrack> ListTrack, CinematicScene Scene, CinematicScene TrackScene, string ModelName)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.StageObject;
            ListTrack.Add(new SceneWorkbenchTrack("Faces", TrackScene.ListFace, typeof(SceneFace), Color.Tomato, nameof(SceneFace.BlendFrames), Group, ModelName, nameof(SceneFace.ModelName)));
            if (SceneNames.HasSpeech(Scene, ModelName))
            {
                // The mouth follows a voice by itself: only scenes taken from a game have its sounds written one by one.
                ListTrack.Add(new SceneWorkbenchTrack("Speech", TrackScene.ListSpeech, typeof(SceneSpeech), Color.LightPink, string.Empty, Group, ModelName, nameof(SceneSpeech.ModelName)));
            }

            ListTrack.Add(new SceneWorkbenchTrack("Textures", TrackScene.ListTexture, typeof(SceneTexture), Color.PaleGreen, string.Empty, Group, ModelName, nameof(SceneTexture.ModelName)));
            ListTrack.Add(new SceneWorkbenchTrack("Mouth", TrackScene.ListMouthKey, typeof(SceneMouthKey), Color.HotPink, string.Empty, Group, ModelName, nameof(SceneMouthKey.ModelName)));
        }

        private static void AddCameraTracks(List<SceneWorkbenchTrack> ListSceneTrack, CinematicScene Scene, CinematicScene TrackScene)
        {
            const SceneWorkbenchTrack.TrackGroups Group = SceneWorkbenchTrack.TrackGroups.Camera;
            foreach (string CameraName in SceneNames.GetCameraNames(Scene))
            {
                ListSceneTrack.Add(new SceneWorkbenchTrack(Group, CameraName));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Position", TrackScene.ListCameraPosition, typeof(SceneCameraPositionKey), Color.MediumAquamarine, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Target", TrackScene.ListCameraTarget, typeof(SceneCameraTargetKey), Color.MediumOrchid, string.Empty, Group, CameraName, nameof(SceneVectorKey.ObjectName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Lens", TrackScene.ListCameraLens, typeof(SceneCameraLens), Color.Khaki, string.Empty, Group, CameraName, nameof(SceneCameraLens.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Roll", TrackScene.ListCameraRoll, typeof(SceneCameraRoll), Color.LightPink, string.Empty, Group, CameraName, nameof(SceneCameraRoll.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Follow", TrackScene.ListCameraFollow, typeof(SceneCameraFollow), Color.LightGreen, nameof(SceneCameraFollow.BlendFrames), Group, CameraName, nameof(SceneCameraFollow.CameraName)));
                ListSceneTrack.Add(new SceneWorkbenchTrack("Focus", TrackScene.ListCameraFocus, typeof(SceneCameraFocus), Color.LightSalmon, nameof(SceneCameraFocus.BlendFrames), Group, CameraName, nameof(SceneCameraFocus.CameraName)));
            }
        }

        private static SceneWorkbenchTrack CreateFilmTrack(CinematicScene TrackScene)
        {
            return new SceneWorkbenchTrack("Film", TrackScene.ListFilmLook, typeof(SceneFilmLook), Color.Thistle, nameof(SceneFilmLook.BlendFrames));
        }

        private static SceneWorkbenchTrack CreateColorTrack(CinematicScene TrackScene)
        {
            return new SceneWorkbenchTrack("Colors", TrackScene.ListColorGrade, typeof(SceneColorGrade), Color.Orchid, nameof(SceneColorGrade.BlendFrames));
        }
    }
}
