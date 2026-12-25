using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The names a scene gives to its objects, its cameras and its speakers, in all its timelines.
    /// </summary>
    public static class SceneNames
    {
        public static SortedSet<string> GetStageObjectNames(CinematicScene Scene)
        {
            SortedSet<string> SetStageObjectName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageObjectName.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                SetStageObjectName.Add(WorldModel.Name);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneVectorKey PositionKey in SceneTimeline.ListPosition)
                {
                    SetStageObjectName.Add(PositionKey.ObjectName);
                }

                foreach (SceneRotation RotationKey in SceneTimeline.ListRotation)
                {
                    SetStageObjectName.Add(RotationKey.ObjectName);
                }

                foreach (SceneVectorKey ScaleKey in SceneTimeline.ListScale)
                {
                    SetStageObjectName.Add(ScaleKey.ObjectName);
                }
            }

            return SetStageObjectName;
        }

        public static HashSet<string> GetStageModelNames(CinematicScene Scene)
        {
            HashSet<string> SetStageModelName = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                SetStageModelName.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                SetStageModelName.Add(WorldModel.Name);
            }

            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                SetStageModelName.Add(MouthTexture.ModelName);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                AddModelNames(SetStageModelName, SceneTimeline);
            }

            return SetStageModelName;
        }

        public static HashSet<string> GetAnimationNames(CinematicScene Scene)
        {
            HashSet<string> SetAnimationName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneAnimation AnimationClip in SceneTimeline.ListAnimation)
                {
                    SetAnimationName.Add(AnimationClip.Name);
                }
            }

            return SetAnimationName;
        }

        public static HashSet<string> GetOverlayNames(CinematicScene Scene)
        {
            HashSet<string> SetOverlayName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneOverlay OverlayPlacement in SceneTimeline.ListOverlay)
                {
                    SetOverlayName.Add(OverlayPlacement.Name);
                }
            }

            return SetOverlayName;
        }

        /// <summary>
        /// Whether the scene has the sounds of what a model says, written one by one.
        /// </summary>
        public static bool HasSpeech(CinematicScene Scene, string ModelName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneSpeech SpeechCue in SceneTimeline.ListSpeech)
                {
                    if (SpeechCue.ModelName == ModelName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static HashSet<string> GetOpacityTargetNames(CinematicScene Scene)
        {
            HashSet<string> SetOpacityTargetName = new HashSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneOpacity OpacityKey in SceneTimeline.ListOpacity)
                {
                    SetOpacityTargetName.Add(OpacityKey.ObjectName);
                }
            }

            return SetOpacityTargetName;
        }

        public static SortedSet<string> GetCameraNames(CinematicScene Scene)
        {
            SortedSet<string> SetCameraName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneCameraCut CameraChange in SceneTimeline.ListCameraCut)
                {
                    SetCameraName.Add(CameraChange.CameraName);
                }

                foreach (SceneVectorKey PositionKey in SceneTimeline.ListCameraPosition)
                {
                    SetCameraName.Add(PositionKey.ObjectName);
                }

                foreach (SceneVectorKey TargetKey in SceneTimeline.ListCameraTarget)
                {
                    SetCameraName.Add(TargetKey.ObjectName);
                }

                foreach (SceneCameraLens LensKey in SceneTimeline.ListCameraLens)
                {
                    SetCameraName.Add(LensKey.CameraName);
                }

                foreach (SceneCameraRoll RollKey in SceneTimeline.ListCameraRoll)
                {
                    SetCameraName.Add(RollKey.CameraName);
                }

                foreach (SceneCameraFollow FollowCue in SceneTimeline.ListCameraFollow)
                {
                    SetCameraName.Add(FollowCue.CameraName);
                }

                foreach (SceneCameraFocus FocusCue in SceneTimeline.ListCameraFocus)
                {
                    SetCameraName.Add(FocusCue.CameraName);
                }
            }

            return SetCameraName;
        }

        public static SortedSet<string> GetSpeakerNames(CinematicScene Scene)
        {
            SortedSet<string> SetSpeakerName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneDialogue Dialogue in SceneTimeline.ListDialogue)
                {
                    foreach (SceneDialoguePage Page in Dialogue.ListPage)
                    {
                        if (Page.SpeakerSource == SceneDialoguePage.SpeakerSources.FixedName && Page.Speaker.Length > 0)
                        {
                            SetSpeakerName.Add(Page.Speaker);
                        }
                    }
                }
            }

            return SetSpeakerName;
        }

        /// <summary>
        /// The textures the scene and its pages already show on a model.
        /// </summary>
        public static SortedSet<string> GetFaceTexturePaths(CinematicScene Scene, string ModelName)
        {
            SortedSet<string> SetTexturePath = new SortedSet<string>(StringComparer.Ordinal);
            foreach (CinematicScene TexturedScene in Scene.GetAllTimelines())
            {
                foreach (SceneTexture TextureCue in TexturedScene.ListTexture)
                {
                    if (TextureCue.ModelName == ModelName && TextureCue.TexturePath.Length > 0)
                    {
                        SetTexturePath.Add(TextureCue.TexturePath);
                    }
                }
            }

            return SetTexturePath;
        }

        /// <summary>
        /// A name no object of the scene has yet, numbered from that number on.
        /// </summary>
        public static string GetAvailableObjectName(CinematicScene Scene, string NamePrefix, int ObjectNumber)
        {
            SortedSet<string> SetObjectName = GetStageObjectNames(Scene);
            SetObjectName.UnionWith(GetStageModelNames(Scene));
            SetObjectName.UnionWith(GetAnimationNames(Scene));
            SetObjectName.UnionWith(GetOverlayNames(Scene));
            SetObjectName.UnionWith(GetOpacityTargetNames(Scene));
            string ObjectName = NamePrefix + " " + ObjectNumber;
            while (SetObjectName.Contains(ObjectName))
            {
                ObjectNumber++;
                ObjectName = NamePrefix + " " + ObjectNumber;
            }

            return ObjectName;
        }

        private static void AddModelNames(HashSet<string> SetModelName, CinematicScene NamedScene)
        {
            foreach (SceneTexture TextureKey in NamedScene.ListTexture)
            {
                SetModelName.Add(TextureKey.ModelName);
            }

            foreach (SceneMouthKey MouthKey in NamedScene.ListMouthKey)
            {
                SetModelName.Add(MouthKey.ModelName);
            }

            foreach (SceneMaterialUvKey MaterialUvKey in NamedScene.ListMaterialUv)
            {
                SetModelName.Add(MaterialUvKey.ModelName);
            }

            foreach (SceneModelClip ModelClip in NamedScene.ListModelClip)
            {
                SetModelName.Add(ModelClip.ModelName);
            }

            foreach (SceneGesture Gesture in NamedScene.ListGesture)
            {
                SetModelName.Add(Gesture.ModelName);
            }

            foreach (SceneAttachment Attachment in NamedScene.ListAttachment)
            {
                SetModelName.Add(Attachment.ObjectName);
            }

            foreach (SceneFace FaceCue in NamedScene.ListFace)
            {
                SetModelName.Add(FaceCue.ModelName);
            }

            foreach (SceneSpeech SpeechCue in NamedScene.ListSpeech)
            {
                SetModelName.Add(SpeechCue.ModelName);
            }

            foreach (SceneObjectFog ObjectFogKey in NamedScene.ListObjectFog)
            {
                SetModelName.Add(ObjectFogKey.ModelName);
            }

            foreach (SceneShadow ShadowKey in NamedScene.ListShadow)
            {
                SetModelName.Add(ShadowKey.ModelName);
            }
        }
    }
}
