using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    public sealed class CinematicScene
    {
        public const float DefaultFieldOfView = 45;
        public static readonly Vector3 DefaultCameraPosition = new Vector3(0, 2, 6);
        public static readonly Vector3 DefaultCameraTarget = Vector3.Up;

        public int FrameCount = 300;
        public SceneNextScene NextScene;
        public SceneFog Fog;
        public readonly List<SceneAudio> ListAudio;
        public readonly List<SceneModel> ListModel;
        public readonly List<SceneCameraCut> ListCameraCut;
        public readonly List<SceneVectorKey> ListCameraPosition;
        public readonly List<SceneVectorKey> ListCameraTarget;
        public readonly List<SceneCameraLens> ListCameraLens;
        public readonly List<SceneVectorKey> ListPosition;
        public readonly List<SceneVectorKey> ListScale;
        public readonly List<SceneModelClip> ListModelClip;
        public readonly List<SceneRotation> ListRotation;
        public readonly List<SceneAnimation> ListAnimation;
        public readonly List<SceneTexture> ListTexture;
        public readonly List<SceneMaterialUvKey> ListMaterialUv;
        public readonly List<SceneOverlay> ListOverlay;
        public readonly List<SceneVideo> ListVideo;
        public readonly List<SceneOpacity> ListOpacity;
        public readonly List<SceneLight> ListLight;
        public readonly List<ScenePointLight> ListPointLight;
        public readonly List<SceneObjectFog> ListObjectFog;
        public readonly List<SceneTransparency> ListTransparency;
        public readonly List<SceneFade> ListFade;
        public readonly List<SceneShake> ListShake;
        public readonly List<SceneLightingTransition> ListLightingTransition;
        public readonly List<SceneSignalWait> ListSignalWait;
        public readonly List<SceneDialogue> ListDialogue;
        public readonly List<SceneEvent> ListCustomEvent;

        public CinematicScene()
        {
            NextScene = new SceneNextScene();
            ListModel = new List<SceneModel>();
            ListCameraCut = new List<SceneCameraCut>();
            ListCameraPosition = new List<SceneVectorKey>();
            ListCameraTarget = new List<SceneVectorKey>();
            ListCameraLens = new List<SceneCameraLens>();
            ListPosition = new List<SceneVectorKey>();
            ListScale = new List<SceneVectorKey>();
            ListModelClip = new List<SceneModelClip>();
            ListRotation = new List<SceneRotation>();
            ListAnimation = new List<SceneAnimation>();
            ListTexture = new List<SceneTexture>();
            ListMaterialUv = new List<SceneMaterialUvKey>();
            ListOverlay = new List<SceneOverlay>();
            ListVideo = new List<SceneVideo>();
            ListOpacity = new List<SceneOpacity>();
            ListLight = new List<SceneLight>();
            ListPointLight = new List<ScenePointLight>();
            Fog = new SceneFog();
            ListObjectFog = new List<SceneObjectFog>();
            ListTransparency = new List<SceneTransparency>();
            ListFade = new List<SceneFade>();
            ListShake = new List<SceneShake>();
            ListLightingTransition = new List<SceneLightingTransition>();
            ListSignalWait = new List<SceneSignalWait>();
            ListDialogue = new List<SceneDialogue>();
            ListAudio = new List<SceneAudio>();
            ListCustomEvent = new List<SceneEvent>();
        }

        public static Dictionary<string, SceneEvent> LoadAllSceneEvents()
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = new Dictionary<string, SceneEvent>();
            List<Assembly> ListSceneEventAssembly = ReflectionHelper.GetPluginAssemblies("Scenes", SearchOption.TopDirectoryOnly);
            ListSceneEventAssembly.Insert(0, typeof(SceneEvent).Assembly);
            foreach (Assembly ActiveAssembly in ListSceneEventAssembly)
            {
                foreach (SceneEvent Instance in ReflectionHelper.GetObjectsFromBaseTypes<SceneEvent>(typeof(SceneEvent), ActiveAssembly.GetTypes()))
                {
                    DicSceneEventByType.Add(Instance.SceneEventType, Instance);
                }
            }

            return DicSceneEventByType;
        }

        public CinematicScene(string ScenePath)
            : this()
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = LoadAllSceneEvents();
            using BinaryReader BR = new BinaryReader(File.OpenRead(ScenePath));
            FrameCount = BR.ReadInt32();
            for (int F = 0; F < FrameCount; F++)
            {
                int EventCount = BR.ReadInt32();
                for (int E = 0; E < EventCount; E++)
                {
                    SceneEvent LoadedEvent = DicSceneEventByType[BR.ReadString()].Copy();
                    LoadedEvent.Frame = F;
                    LoadedEvent.Load(BR);
                    LoadedEvent.AddToScene(this);
                }
            }
        }

        public List<SceneEvent> GetSceneEvents()
        {
            List<SceneEvent> ListSceneEvent = new List<SceneEvent>();
            ListSceneEvent.Add(Fog);
            ListSceneEvent.AddRange(ListModel);
            ListSceneEvent.AddRange(ListCameraCut);
            ListSceneEvent.AddRange(ListCameraPosition);
            ListSceneEvent.AddRange(ListCameraTarget);
            ListSceneEvent.AddRange(ListCameraLens);
            ListSceneEvent.AddRange(ListPosition);
            ListSceneEvent.AddRange(ListScale);
            ListSceneEvent.AddRange(ListModelClip);
            ListSceneEvent.AddRange(ListRotation);
            ListSceneEvent.AddRange(ListAnimation);
            ListSceneEvent.AddRange(ListTexture);
            ListSceneEvent.AddRange(ListMaterialUv);
            ListSceneEvent.AddRange(ListOverlay);
            ListSceneEvent.AddRange(ListVideo);
            ListSceneEvent.AddRange(ListOpacity);
            ListSceneEvent.AddRange(ListLight);
            ListSceneEvent.AddRange(ListPointLight);
            ListSceneEvent.AddRange(ListObjectFog);
            ListSceneEvent.AddRange(ListTransparency);
            ListSceneEvent.AddRange(ListFade);
            ListSceneEvent.AddRange(ListShake);
            ListSceneEvent.AddRange(ListLightingTransition);
            ListSceneEvent.AddRange(ListSignalWait);
            if (NextScene.ScenePath.Length > 0)
            {
                ListSceneEvent.Add(NextScene);
            }

            ListSceneEvent.AddRange(ListAudio);
            ListSceneEvent.AddRange(ListDialogue);
            ListSceneEvent.AddRange(ListCustomEvent);
            return ListSceneEvent;
        }

        public void Save(string ScenePath)
        {
            using BinaryWriter BW = new BinaryWriter(File.Create(ScenePath));
            WriteSceneEvents(BW, FrameCount, GetSceneEvents());
        }

        public static void WriteSceneEvents(BinaryWriter BW, int FrameCount, List<SceneEvent> ListSceneEvent)
        {
            Dictionary<int, List<SceneEvent>> DicSceneEventByFrame = new Dictionary<int, List<SceneEvent>>();
            foreach (SceneEvent SavedEvent in ListSceneEvent)
            {
                if (!DicSceneEventByFrame.ContainsKey(SavedEvent.Frame))
                {
                    DicSceneEventByFrame.Add(SavedEvent.Frame, new List<SceneEvent>());
                }

                DicSceneEventByFrame[SavedEvent.Frame].Add(SavedEvent);
            }

            BW.Write(FrameCount);
            for (int F = 0; F < FrameCount; F++)
            {
                if (!DicSceneEventByFrame.ContainsKey(F))
                {
                    BW.Write(0);
                    continue;
                }

                BW.Write(DicSceneEventByFrame[F].Count);
                foreach (SceneEvent SavedEvent in DicSceneEventByFrame[F])
                {
                    BW.Write(SavedEvent.SceneEventType);
                    SavedEvent.Save(BW);
                }
            }
        }

        public bool CuesFitLength()
        {
            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                if (!CueFitsLength(CameraCut.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneCameraLens LensKey in ListCameraLens)
            {
                if (!CueFitsLength(LensKey.Frame, -1))
                {
                    return false;
                }
            }

            if (!TransformKeysFitLength(ListCameraPosition) || !TransformKeysFitLength(ListCameraTarget) || !TransformKeysFitLength(ListPosition) || !TransformKeysFitLength(ListScale))
            {
                return false;
            }

            foreach (SceneModelClip ModelClipCue in ListModelClip)
            {
                if (!CueFitsLength(ModelClipCue.Frame, ModelClipCue.EndFrame))
                {
                    return false;
                }
            }

            foreach (SceneRotation RotationKey in ListRotation)
            {
                if (RotationKey.Frame < 0 || RotationKey.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneAnimation AnimationCue in ListAnimation)
            {
                if (!CueFitsLength(AnimationCue.Frame, AnimationCue.StopFrame))
                {
                    return false;
                }
            }

            foreach (SceneTexture TextureCue in ListTexture)
            {
                if (TextureCue.Frame < 0 || TextureCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneMaterialUvKey UvKey in ListMaterialUv)
            {
                if (!CueFitsLength(UvKey.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneOverlay OverlayCue in ListOverlay)
            {
                if (!CueFitsLength(OverlayCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneVideo VideoCue in ListVideo)
            {
                if (!CueFitsLength(VideoCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneOpacity OpacityCue in ListOpacity)
            {
                if (!CueFitsLength(OpacityCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneLight LightCue in ListLight)
            {
                if (LightCue.Frame < 0 || LightCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (ScenePointLight PointLightCue in ListPointLight)
            {
                if (!CueFitsLength(PointLightCue.Frame, -1))
                {
                    return false;
                }
            }

            foreach (SceneObjectFog ObjectFogCue in ListObjectFog)
            {
                if (ObjectFogCue.Frame < 0 || ObjectFogCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneTransparency TransparencyCue in ListTransparency)
            {
                if (TransparencyCue.Frame < 0 || TransparencyCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneFade FadeCue in ListFade)
            {
                if (FadeCue.Frame < 0 || FadeCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneShake ShakeCue in ListShake)
            {
                if (ShakeCue.Frame < 0 || ShakeCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneLightingTransition LightingTransitionCue in ListLightingTransition)
            {
                if (LightingTransitionCue.Frame < 0 || LightingTransitionCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneSignalWait SignalWaitCue in ListSignalWait)
            {
                if (SignalWaitCue.Frame < 0 || SignalWaitCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneAudio AudioCue in ListAudio)
            {
                if (AudioCue.Frame < 0 || AudioCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            foreach (SceneDialogue DialogueCue in ListDialogue)
            {
                if (DialogueCue.Frame < 0 || DialogueCue.Frame >= FrameCount)
                {
                    return false;
                }
            }

            return true;
        }

        private bool TransformKeysFitLength(List<SceneVectorKey> ListKey)
        {
            foreach (SceneVectorKey TransformKey in ListKey)
            {
                if (!CueFitsLength(TransformKey.Frame, -1))
                {
                    return false;
                }
            }

            return true;
        }

        private bool CueFitsLength(int StartFrame, int EndFrame)
        {
            return StartFrame >= 0 && StartFrame < FrameCount && (EndFrame == -1 || EndFrame > StartFrame && EndFrame <= FrameCount);
        }

        public bool SampleMaterialUv(string ModelName, string MaterialName, string MaterialSlot, float Frame, out Vector2 Offset)
        {
            SceneMaterialUvKey PreviousKey = null;
            SceneMaterialUvKey NextKey = null;
            SceneMaterialUvKey FollowingKey = null;
            foreach (SceneMaterialUvKey UvKey in ListMaterialUv)
            {
                if (UvKey.ModelName != ModelName || string.IsNullOrEmpty(UvKey.Material) || (UvKey.Material != MaterialName && UvKey.Material != MaterialSlot))
                {
                    continue;
                }

                if (UvKey.Frame <= Frame)
                {
                    if (PreviousKey == null || UvKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = UvKey;
                    }
                }
                else if (NextKey == null || UvKey.Frame < NextKey.Frame)
                {
                    FollowingKey = NextKey;
                    NextKey = UvKey;
                }
                else if (UvKey.Frame == NextKey.Frame)
                {
                    NextKey = UvKey;
                }
                else if (FollowingKey == null || UvKey.Frame <= FollowingKey.Frame)
                {
                    FollowingKey = UvKey;
                }
            }

            // Extend the first segment backward and hold the final key.
            if (PreviousKey == null)
            {
                PreviousKey = NextKey;
                NextKey = FollowingKey;
            }

            Offset = Vector2.Zero;
            if (PreviousKey == null)
            {
                return false;
            }

            Offset = new Vector2(PreviousKey.UOffset, PreviousKey.VOffset);
            if (NextKey != null)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                Offset = Vector2.Lerp(Offset, new Vector2(NextKey.UOffset, NextKey.VOffset), Progress);
            }

            return true;
        }

        public bool SampleOpacity(string ObjectName, float Frame, out float Opacity, string MaterialName = "", string MaterialSlot = "")
        {
            SceneOpacity PreviousKey = null;
            SceneOpacity NextKey = null;
            SceneOpacity FollowingKey = null;
            foreach (SceneOpacity OpacityKey in ListOpacity)
            {
                if (OpacityKey.ObjectName != ObjectName || string.IsNullOrEmpty(OpacityKey.Material) != string.IsNullOrEmpty(MaterialSlot))
                {
                    continue;
                }

                if (OpacityKey.Material != MaterialName && OpacityKey.Material != MaterialSlot)
                {
                    continue;
                }

                if (OpacityKey.Frame <= Frame)
                {
                    if (PreviousKey == null || OpacityKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = OpacityKey;
                    }
                }
                else if (NextKey == null || OpacityKey.Frame < NextKey.Frame)
                {
                    FollowingKey = NextKey;
                    NextKey = OpacityKey;
                }
                else if (OpacityKey.Frame == NextKey.Frame)
                {
                    NextKey = OpacityKey;
                }
                else if (FollowingKey == null || OpacityKey.Frame <= FollowingKey.Frame)
                {
                    FollowingKey = OpacityKey;
                }
            }

            // The first segment also supplies the opacity before its first key.
            if (PreviousKey == null)
            {
                PreviousKey = NextKey;
                NextKey = FollowingKey;
            }

            Opacity = 1;
            if (PreviousKey == null)
            {
                return false;
            }

            float Percent = PreviousKey.Percent;
            if (NextKey != null)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                Percent = MathHelper.Lerp(PreviousKey.Percent, NextKey.Percent, Progress);
            }

            Opacity = Math.Clamp(Percent * 0.01f, 0, 1);
            return true;
        }

        public Vector3 GetObjectPosition(string ObjectName, Vector3 InitialPosition, float Frame)
        {
            return SampleVectorKeys(ListPosition, ObjectName, InitialPosition, Frame);
        }

        public Vector3 GetObjectScale(string ObjectName, Vector3 InitialScale, float Frame)
        {
            return SampleVectorKeys(ListScale, ObjectName, InitialScale, Frame);
        }

        private static Vector3 SampleVectorKeys(List<SceneVectorKey> ListKey, string ObjectName, Vector3 InitialCoordinates, float Frame)
        {
            SceneVectorKey PreviousKey = null;
            SceneVectorKey NextKey = null;
            foreach (SceneVectorKey TransformKey in ListKey)
            {
                if (TransformKey.ObjectName != ObjectName)
                {
                    continue;
                }

                if (TransformKey.Frame <= Frame)
                {
                    if (PreviousKey == null || TransformKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = TransformKey;
                    }
                }
                else if (NextKey == null || TransformKey.Frame <= NextKey.Frame)
                {
                    NextKey = TransformKey;
                }
            }

            return InterpolateVectorKeys(PreviousKey, NextKey, InitialCoordinates, Frame);
        }

        public static Vector3 InterpolateVectorKeys(SceneVectorKey PreviousKey, SceneVectorKey NextKey, Vector3 InitialCoordinates, float Frame)
        {
            if (PreviousKey == null)
            {
                return InitialCoordinates;
            }

            Vector3 PreviousCoordinates = ReadVector(PreviousKey.Coordinates, InitialCoordinates);
            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                return Vector3.Lerp(PreviousCoordinates, ReadVector(NextKey.Coordinates, InitialCoordinates), Progress);
            }

            return PreviousCoordinates;
        }

        internal static Vector3 ReadVector(string Coordinates, Vector3 DefaultCoordinates)
        {
            string[] ArrayComponent = Coordinates.Split(',');
            if (ArrayComponent.Length == 3 && float.TryParse(ArrayComponent[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float X)
                && float.TryParse(ArrayComponent[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float Y)
                && float.TryParse(ArrayComponent[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float Z))
            {
                return new Vector3(X, Y, Z);
            }

            return DefaultCoordinates;
        }

        public Quaternion GetObjectRotation(string ObjectName, Quaternion InitialRotation, float Frame)
        {
            SceneRotation PreviousKey = null;
            SceneRotation NextKey = null;
            foreach (SceneRotation RotationKey in ListRotation)
            {
                if (RotationKey.ObjectName != ObjectName)
                {
                    continue;
                }

                if (RotationKey.Frame <= Frame)
                {
                    if (PreviousKey == null || RotationKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = RotationKey;
                    }
                }
                else if (NextKey == null || RotationKey.Frame <= NextKey.Frame)
                {
                    NextKey = RotationKey;
                }
            }

            return InterpolateRotation(PreviousKey, NextKey, InitialRotation, Frame);
        }

        public static Quaternion InterpolateRotation(SceneRotation PreviousKey, SceneRotation NextKey, Quaternion InitialRotation, float Frame)
        {
            if (PreviousKey == null)
            {
                return InitialRotation;
            }

            Quaternion Facing = PreviousKey.GetOrientation();
            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                return Quaternion.Slerp(Facing, NextKey.GetOrientation(), Progress);
            }

            return Facing;
        }

        public SceneCameraCut GetCameraCut(float Frame)
        {
            SceneCameraCut ActiveCut = null;
            foreach (SceneCameraCut CameraCut in ListCameraCut)
            {
                if (CameraCut.Frame <= Frame && (ActiveCut == null || CameraCut.Frame >= ActiveCut.Frame))
                {
                    ActiveCut = CameraCut;
                }
            }

            return ActiveCut;
        }

        public Vector3 GetCameraPosition(string CameraName, float Frame)
        {
            return SampleVectorKeys(ListCameraPosition, CameraName, DefaultCameraPosition, Frame);
        }

        public Vector3 GetCameraTarget(string CameraName, float Frame)
        {
            return SampleVectorKeys(ListCameraTarget, CameraName, DefaultCameraTarget, Frame);
        }

        public float GetCameraFieldOfView(string CameraName, float Frame)
        {
            SceneCameraLens PreviousKey = null;
            SceneCameraLens NextKey = null;
            foreach (SceneCameraLens LensKey in ListCameraLens)
            {
                if (LensKey.CameraName != CameraName)
                {
                    continue;
                }

                if (LensKey.Frame <= Frame)
                {
                    if (PreviousKey == null || LensKey.Frame >= PreviousKey.Frame)
                    {
                        PreviousKey = LensKey;
                    }
                }
                else if (NextKey == null || LensKey.Frame <= NextKey.Frame)
                {
                    NextKey = LensKey;
                }
            }

            return InterpolateFieldOfView(PreviousKey, NextKey, Frame);
        }

        public static float InterpolateFieldOfView(SceneCameraLens PreviousKey, SceneCameraLens NextKey, float Frame)
        {
            if (PreviousKey == null)
            {
                return DefaultFieldOfView;
            }

            if (NextKey != null && !NextKey.Cut)
            {
                float Progress = (Frame - PreviousKey.Frame) / (NextKey.Frame - PreviousKey.Frame);
                return MathHelper.Lerp(PreviousKey.FieldOfView, NextKey.FieldOfView, Progress);
            }

            return PreviousKey.FieldOfView;
        }
    }

    public sealed class SceneModel : SceneEvent
    {
        private int _Frame;
        private string _Name = "Model";
        private string _ModelPath = "";
        private string _PositionText = "0, 0, 0";
        private float _Scale = 1f;
        private float _Yaw = 0f;
        private string _IdleClip = "";
        private string _ParentModelName = "";
        private int _ParentNodeIndex = -1;

        private string _LightingGroup = "Characters";
        private bool _UseStoryPlayerModel;
        private float _StoryPlayerModelScale = 1f;

        public SceneModel()
            : base("Model")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            ModelPath = BR.ReadString();
            PositionText = BR.ReadString();
            Scale = BR.ReadSingle();
            Yaw = BR.ReadSingle();
            IdleClip = BR.ReadString();
            LightingGroup = BR.ReadString();
            UseStoryPlayerModel = BR.ReadBoolean();
            StoryPlayerModelScale = BR.ReadSingle();
            ParentModelName = BR.ReadString();
            ParentNodeIndex = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(ModelPath);
            BW.Write(PositionText);
            BW.Write(Scale);
            BW.Write(Yaw);
            BW.Write(IdleClip);
            BW.Write(LightingGroup);
            BW.Write(UseStoryPlayerModel);
            BW.Write(StoryPlayerModelScale);
            BW.Write(ParentModelName);
            BW.Write(ParentNodeIndex);
        }

        public override SceneEvent Copy()
        {
            return new SceneModel();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListModel.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Use the current story player's stage model. Model Path is used when the player's model is unavailable.")]
        [DefaultValue(false)]
        public bool UseStoryPlayerModel
        {
            get
            {
                return _UseStoryPlayerModel;
            }
            set
            {
                _UseStoryPlayerModel = value;
            }
        }

        [Category("Scene")]
        [Description("Additional scale applied to the story player's model so it fits the scene's units.")]
        [DefaultValue(1f)]
        public float StoryPlayerModelScale
        {
            get
            {
                return _StoryPlayerModelScale;
            }
            set
            {
                _StoryPlayerModelScale = value;
            }
        }

        [Category("Scene")]
        [Description("Name used to select this model in a motion cue.")]
        [DefaultValue("Model")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Content-relative path to the stage model.")]
        [DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = string.Empty;
                if (value != null)
                {
                    _ModelPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Position in the scene as X, Y, Z.")]
        [DefaultValue("0, 0, 0")]
        public string PositionText
        {
            get
            {
                return _PositionText;
            }
            set
            {
                _PositionText = string.Empty;
                if (value != null)
                {
                    _PositionText = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Uniform scale of the model.")]
        [DefaultValue(1f)]
        public float Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
            }
        }

        [Category("Scene")]
        [Description("Model rotation around the vertical axis, in degrees.")]
        [DefaultValue(0f)]
        public float Yaw
        {
            get
            {
                return _Yaw;
            }
            set
            {
                _Yaw = value;
            }
        }

        [Category("Attachment")]
        [Description("Name of the Stage model this model follows. Its position, rotation and scale are relative to the parent.")]
        [DefaultValue("")]
        public string ParentModelName
        {
            get
            {
                return _ParentModelName;
            }
            set
            {
                _ParentModelName = string.Empty;
                if (value != null)
                {
                    _ParentModelName = value;
                }
            }
        }

        [Category("Attachment")]
        [Description("Zero-based glTF node on the parent model. Use -1 for the parent model origin.")]
        [DefaultValue(-1)]
        public int ParentNodeIndex
        {
            get
            {
                return _ParentNodeIndex;
            }
            set
            {
                _ParentNodeIndex = value;
            }
        }

        [Category("Scene")]
        [Description("Optional model animation that loops outside motion cues.")]
        [DefaultValue("")]
        public string IdleClip
        {
            get
            {
                return _IdleClip;
            }
            set
            {
                _IdleClip = string.Empty;
                if (value != null)
                {
                    _IdleClip = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Name of the lighting group for this stage model.")]
        [DefaultValue("Characters")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        [Browsable(false)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        #endregion
    }

    public sealed class SceneCameraCut : SceneEvent
    {
        private int _Frame;
        private string _CameraName = "Camera 1";

        public SceneCameraCut()
            : base("CameraCut")
        {
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraCut();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraCut.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which this camera takes over.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the camera to put on screen.")]
        [DefaultValue("Camera 1")]
        public string CameraName
        {
            get
            {
                return _CameraName;
            }
            set
            {
                _CameraName = value;
                if (_CameraName == null)
                {
                    _CameraName = string.Empty;
                }
            }
        }

        #endregion
    }

    public sealed class SceneCameraLens : SceneEvent
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        private float _FieldOfView = 45f;
        private bool _Cut;

        public SceneCameraLens()
            : base("CameraLens")
        {
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
            FieldOfView = BR.ReadSingle();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
            BW.Write(FieldOfView);
            BW.Write(Cut);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraLens();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraLens.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the lens reaches this field of view.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the camera whose lens this key controls.")]
        [DefaultValue("Camera 1")]
        public string CameraName
        {
            get
            {
                return _CameraName;
            }
            set
            {
                _CameraName = value;
                if (_CameraName == null)
                {
                    _CameraName = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Vertical field of view in degrees.")]
        [DefaultValue(45f)]
        public float FieldOfView
        {
            get
            {
                return _FieldOfView;
            }
            set
            {
                _FieldOfView = value;
            }
        }

        [Category("Scene")]
        [Description("Set the field of view immediately instead of interpolating from the previous key.")]
        [DefaultValue(false)]
        public bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public abstract class SceneVectorKey : SceneEvent
    {
        private int _Frame;
        private string _ObjectName = "";
        private string _Coordinates = "";
        private bool _Cut;

        protected SceneVectorKey(string SceneEventType)
            : base(SceneEventType)
        {
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            Coordinates = BR.ReadString();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(Coordinates);
            BW.Write(Cut);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the object reaches these coordinates.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model or .pea instance.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("X, Y, Z position or scale values, separated by commas.")]
        [DefaultValue("")]
        public string Coordinates
        {
            get
            {
                return _Coordinates;
            }
            set
            {
                _Coordinates = string.Empty;
                if (value != null)
                {
                    _Coordinates = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Apply this key immediately instead of interpolating from the previous key.")]
        [DefaultValue(false)]
        public bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public sealed class SceneCameraPositionKey : SceneVectorKey
    {
        public SceneCameraPositionKey()
            : base("CameraPosition")
        {
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraPositionKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraPosition.Add(this);
        }
    }

    public sealed class SceneCameraTargetKey : SceneVectorKey
    {
        public SceneCameraTargetKey()
            : base("CameraTarget")
        {
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraTargetKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraTarget.Add(this);
        }
    }

    public sealed class ScenePositionKey : SceneVectorKey
    {
        public ScenePositionKey()
            : base("Position")
        {
        }

        public override SceneEvent Copy()
        {
            return new ScenePositionKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListPosition.Add(this);
        }
    }

    public sealed class SceneScaleKey : SceneVectorKey
    {
        public SceneScaleKey()
            : base("Scale")
        {
        }

        public override SceneEvent Copy()
        {
            return new SceneScaleKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListScale.Add(this);
        }
    }

    public sealed class SceneModelClip : SceneEvent
    {
        private int _Frame = 0;
        private string _ModelName = "";
        private int _EndFrame = -1;
        private string _Clip = "";

        private int _BlendFrames = 0;
        private bool _Loop = true;

        public SceneModelClip()
            : base("ModelClip")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            EndFrame = BR.ReadInt32();
            Clip = BR.ReadString();
            BlendFrames = BR.ReadInt32();
            Loop = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(EndFrame);
            BW.Write(Clip);
            BW.Write(BlendFrames);
            BW.Write(Loop);
        }

        public override SceneEvent Copy()
        {
            return new SceneModelClip();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListModelClip.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the model placed on the Stage track.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frame to return to idle. Use -1 to keep this clip until another clip starts.")]
        [DefaultValue(-1)]
        public int EndFrame
        {
            get
            {
                return _EndFrame;
            }
            set
            {
                _EndFrame = value;
            }
        }

        [Category("Scene")]
        [Description("Animation clip in the selected glTF model. Leave empty to return to idle.")]
        [DefaultValue("")]
        public string Clip
        {
            get
            {
                return _Clip;
            }
            set
            {
                _Clip = string.Empty;
                if (value != null)
                {
                    _Clip = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames spent blending from the previous animation into this clip.")]
        [DefaultValue(0)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = value;
            }
        }

        [Category("Scene")]
        [Description("Repeat the clip. A non-looping clip holds its final pose.")]
        [DefaultValue(true)]
        public bool Loop
        {
            get
            {
                return _Loop;
            }
            set
            {
                _Loop = value;
            }
        }

        #endregion
    }

    public sealed class SceneRotation : SceneEvent
    {
        private int _Frame;
        private string _ObjectName = "";
        private float _Yaw;
        private float _Pitch;
        private float _Roll;
        private bool _Cut;

        public SceneRotation()
            : base("Rotation")
        {
        }

        public Quaternion GetOrientation()
        {
            return Quaternion.CreateFromYawPitchRoll(MathHelper.ToRadians(_Yaw), MathHelper.ToRadians(_Pitch), MathHelper.ToRadians(_Roll));
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            Yaw = BR.ReadSingle();
            Pitch = BR.ReadSingle();
            Roll = BR.ReadSingle();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(Yaw);
            BW.Write(Pitch);
            BW.Write(Roll);
            BW.Write(Cut);
        }

        public override SceneEvent Copy()
        {
            return new SceneRotation();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListRotation.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the model reaches this orientation.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model or .pea instance.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Turn left or right around the vertical axis, in degrees.")]
        [DefaultValue(0f)]
        public float Yaw
        {
            get
            {
                return _Yaw;
            }
            set
            {
                _Yaw = value;
            }
        }

        [Category("Scene")]
        [Description("Tilt forward or back, in degrees.")]
        [DefaultValue(0f)]
        public float Pitch
        {
            get
            {
                return _Pitch;
            }
            set
            {
                _Pitch = value;
            }
        }

        [Category("Scene")]
        [Description("Tilt sideways, in degrees.")]
        [DefaultValue(0f)]
        public float Roll
        {
            get
            {
                return _Roll;
            }
            set
            {
                _Roll = value;
            }
        }

        [Category("Scene")]
        [Description("Switch to this orientation immediately instead of turning from the previous key.")]
        [DefaultValue(false)]
        public bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }

    public sealed class SceneAnimation : SceneEvent
    {
        private int _Frame = 0;
        private string _Name = "";
        private int _StopFrame = -1;
        private string _AnimationPath = "";
        private string _PositionText = "0, 0, 0";
        private string _LightingGroup = "";

        public SceneAnimation()
            : base("Animation")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            StopFrame = BR.ReadInt32();
            AnimationPath = BR.ReadString();
            PositionText = BR.ReadString();
            LightingGroup = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(StopFrame);
            BW.Write(AnimationPath);
            BW.Write(PositionText);
            BW.Write(LightingGroup);
        }

        public override SceneEvent Copy()
        {
            return new SceneAnimation();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListAnimation.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of this animation instance for Position, Rotation and Scale keys.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Scene")]
        [Description("First frame where this instance is hidden and silent. Use -1 to play the full clip.")]
        [DefaultValue(-1)]
        public int StopFrame
        {
            get
            {
                return _StopFrame;
            }
            set
            {
                _StopFrame = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative path to the animation file.")]
        [DefaultValue("")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = string.Empty;
                if (value != null)
                {
                    _AnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Position in the scene as X, Y, Z.")]
        [DefaultValue("0, 0, 0")]
        public string PositionText
        {
            get
            {
                return _PositionText;
            }
            set
            {
                _PositionText = string.Empty;
                if (value != null)
                {
                    _PositionText = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Lighting group whose lights shade this animation's models.")]
        [DefaultValue("")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneTexture : SceneEvent
    {
        private int _Frame = 0;
        private string _ModelName = "";
        private string _Material = "";
        private string _TexturePath = "";

        public SceneTexture()
            : base("Texture")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Material = BR.ReadString();
            TexturePath = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Material);
            BW.Write(TexturePath);
        }

        public override SceneEvent Copy()
        {
            return new SceneTexture();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListTexture.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the cue takes effect.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Stage model that receives the texture.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("GlTF material name or zero-based material index.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = string.Empty;
                if (value != null)
                {
                    _Material = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Texture asset under Content, without extension. Clear the path to restore the model texture.")]
        [DefaultValue("")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = string.Empty;
                if (value != null)
                {
                    _TexturePath = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneLight : SceneEvent
    {
        private int _Frame = 0;
        private string _LightingGroup = "Characters";
        private bool _Enabled = true;
        private string _Ambient = "0.6, 0.6, 0.6";
        private string _Direction = "0, 1, 0";
        private string _Color = "0.4, 0.4, 0.4";

        private string _FillDirection = "0, 1, 0";
        private string _FillColor = "0, 0, 0";

        public SceneLight()
            : base("Light")
        {
        }

        public override void Load(BinaryReader BR)
        {
            LightingGroup = BR.ReadString();
            Enabled = BR.ReadBoolean();
            Ambient = BR.ReadString();
            Direction = BR.ReadString();
            Color = BR.ReadString();
            FillDirection = BR.ReadString();
            FillColor = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(LightingGroup);
            BW.Write(Enabled);
            BW.Write(Ambient);
            BW.Write(Direction);
            BW.Write(Color);
            BW.Write(FillDirection);
            BW.Write(FillColor);
        }

        public override SceneEvent Copy()
        {
            return new SceneLight();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListLight.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the cue takes effect.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Lighting group such as Map or Characters. Use Effects for models inside .pea clips.")]
        [DefaultValue("Characters")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Apply this group lighting. Turn off to restore unlit rendering.")]
        [DefaultValue(true)]
        public bool Enabled
        {
            get
            {
                return _Enabled;
            }
            set
            {
                _Enabled = value;
            }
        }

        [Category("Scene")]
        [Description("Ambient red, green and blue intensity.")]
        [DefaultValue("0.6, 0.6, 0.6")]
        public string Ambient
        {
            get
            {
                return _Ambient;
            }
            set
            {
                _Ambient = string.Empty;
                if (value != null)
                {
                    _Ambient = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Direction toward the light as X, Y, Z.")]
        [DefaultValue("0, 1, 0")]
        public string Direction
        {
            get
            {
                return _Direction;
            }
            set
            {
                _Direction = string.Empty;
                if (value != null)
                {
                    _Direction = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Directional red, green and blue intensity.")]
        [DefaultValue("0.4, 0.4, 0.4")]
        public string Color
        {
            get
            {
                return _Color;
            }
            set
            {
                _Color = string.Empty;
                if (value != null)
                {
                    _Color = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Direction toward the second light as X, Y, Z.")]
        [DefaultValue("0, 1, 0")]
        public string FillDirection
        {
            get
            {
                return _FillDirection;
            }
            set
            {
                _FillDirection = string.Empty;
                if (value != null)
                {
                    _FillDirection = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Second directional light red, green and blue intensity.")]
        [DefaultValue("0, 0, 0")]
        public string FillColor
        {
            get
            {
                return _FillColor;
            }
            set
            {
                _FillColor = string.Empty;
                if (value != null)
                {
                    _FillColor = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneDialogue : SceneEvent
    {
        private int _Frame = 0;
        private int _Duration = 120;
        private bool _WaitForConfirm = true;
        private string _ConfirmSoundPath = "";
        private float _ConfirmSoundVolume = 1f;
        private string _BoxAnimationPath = "";
        private int _RevealFramesPerCharacter = 2;
        private int _OpeningDelay = 0;
        public readonly List<SceneDialoguePage> ListPage;

        public SceneDialogue()
            : base("Dialogue")
        {
            ListPage = new List<SceneDialoguePage>();
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            WaitForConfirm = BR.ReadBoolean();
            ConfirmSoundPath = BR.ReadString();
            ConfirmSoundVolume = BR.ReadSingle();
            BoxAnimationPath = BR.ReadString();
            RevealFramesPerCharacter = BR.ReadInt32();
            OpeningDelay = BR.ReadInt32();
            int PageCount = BR.ReadInt32();
            for (int P = 0; P < PageCount; P++)
            {
                SceneDialoguePage LoadedPage = new SceneDialoguePage();
                LoadedPage.Text = BR.ReadString();
                LoadedPage.VoicePath = BR.ReadString();
                LoadedPage.Speaker = BR.ReadString();
                LoadedPage.PortraitAnimationPath = BR.ReadString();
                LoadedPage.SpeakerSource = Enum.Parse<SceneDialoguePage.SpeakerSources>(BR.ReadString());
                LoadedPage.VoiceDelay = BR.ReadInt32();
                LoadedPage.VoiceVolume = BR.ReadSingle();
                ListPage.Add(LoadedPage);
            }
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(WaitForConfirm);
            BW.Write(ConfirmSoundPath);
            BW.Write(ConfirmSoundVolume);
            BW.Write(BoxAnimationPath);
            BW.Write(RevealFramesPerCharacter);
            BW.Write(OpeningDelay);
            BW.Write(ListPage.Count);
            foreach (SceneDialoguePage SavedPage in ListPage)
            {
                BW.Write(SavedPage.Text);
                BW.Write(SavedPage.VoicePath);
                BW.Write(SavedPage.Speaker);
                BW.Write(SavedPage.PortraitAnimationPath);
                BW.Write(SavedPage.SpeakerSource.ToString());
                BW.Write(SavedPage.VoiceDelay);
                BW.Write(SavedPage.VoiceVolume);
            }
        }

        public override SceneEvent Copy()
        {
            return new SceneDialogue();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListDialogue.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where this cue begins.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Length on the timeline in frames. Timed dialogue shares this time between the pages.")]
        [DefaultValue(120)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Pause the scene while the player reads and advances through the pages.")]
        [DefaultValue(true)]
        public bool WaitForConfirm
        {
            get
            {
                return _WaitForConfirm;
            }
            set
            {
                _WaitForConfirm = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.SFXSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Sound played when confirm reveals text, advances a page, or closes this dialogue.")]
        [DefaultValue("")]
        public string ConfirmSoundPath
        {
            get
            {
                return _ConfirmSoundPath;
            }
            set
            {
                _ConfirmSoundPath = string.Empty;
                if (value != null)
                {
                    _ConfirmSoundPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Volume of the dialogue confirmation sound.")]
        [DefaultValue(1f)]
        public float ConfirmSoundVolume
        {
            get
            {
                return _ConfirmSoundVolume;
            }
            set
            {
                _ConfirmSoundVolume = Math.Clamp(value, 0f, 1f);
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative .pea animation that draws the dialog box. Its timelines show the current page.")]
        [DefaultValue("")]
        public string BoxAnimationPath
        {
            get
            {
                return _BoxAnimationPath;
            }
            set
            {
                _BoxAnimationPath = string.Empty;
                if (value != null)
                {
                    _BoxAnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames each character of a page takes to appear.")]
        [DefaultValue(2)]
        public int RevealFramesPerCharacter
        {
            get
            {
                return _RevealFramesPerCharacter;
            }
            set
            {
                _RevealFramesPerCharacter = Math.Max(1, value);
            }
        }

        [Category("Scene")]
        [Description("Frames a waiting dialogue holds after it opens before its text appears and confirm is read.")]
        [DefaultValue(0)]
        public int OpeningDelay
        {
            get
            {
                return _OpeningDelay;
            }
            set
            {
                _OpeningDelay = Math.Max(0, value);
            }
        }

        #endregion
    }

    public sealed class SceneDialoguePage
    {
        public enum SpeakerSources { FixedName, StoryPlayer }

        private SpeakerSources _SpeakerSource;
        private string _Text = "";
        private string _VoicePath = "";
        private string _Speaker = "";
        private string _PortraitAnimationPath = "";
        private int _VoiceDelay;
        private float _VoiceVolume = 1f;

        public string GetSpeakerName(string StoryPlayerName)
        {
            if (_SpeakerSource == SpeakerSources.StoryPlayer)
            {
                return StoryPlayerName;
            }

            return _Speaker;
        }

        #region Properties

        [Category("Scene")]
        [Description("Use a fixed speaker or the current story player's name and portrait. The page portrait is used when the player has no portrait animation.")]
        [DefaultValue(SpeakerSources.FixedName)]
        public SpeakerSources SpeakerSource
        {
            get
            {
                return _SpeakerSource;
            }
            set
            {
                _SpeakerSource = value;
            }
        }

        [Category("Scene")]
        [Description("Name shown above the subtitle when the speaker source is Fixed Name.")]
        [DefaultValue("")]
        public string Speaker
        {
            get
            {
                return _Speaker;
            }
            set
            {
                _Speaker = string.Empty;
                if (value != null)
                {
                    _Speaker = value;
                }
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.AnimationSelector), typeof(UITypeEditor))]
#endif
        [Category("Scene")]
        [Description("Content-relative .pea animation of the speaker's portrait, played for the whole page.")]
        [DefaultValue("")]
        public string PortraitAnimationPath
        {
            get
            {
                return _PortraitAnimationPath;
            }
            set
            {
                _PortraitAnimationPath = string.Empty;
                if (value != null)
                {
                    _PortraitAnimationPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Subtitle displayed on this page.")]
        [DefaultValue("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = string.Empty;
                if (value != null)
                {
                    _Text = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Optional content-relative voice clip for this page.")]
        [DefaultValue("")]
        public string VoicePath
        {
            get
            {
                return _VoicePath;
            }
            set
            {
                _VoicePath = string.Empty;
                if (value != null)
                {
                    _VoicePath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Dialogue frames to wait before playing the voice.")]
        [DefaultValue(0)]
        public int VoiceDelay
        {
            get
            {
                return _VoiceDelay;
            }
            set
            {
                _VoiceDelay = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("Volume of the page voice.")]
        [DefaultValue(1f)]
        public float VoiceVolume
        {
            get
            {
                return _VoiceVolume;
            }
            set
            {
                _VoiceVolume = Math.Clamp(value, 0f, 1f);
            }
        }

        #endregion
    }
}
