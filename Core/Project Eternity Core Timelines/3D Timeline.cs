using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
#if !WINDOWS_UAP
using System.Windows.Forms;
#endif
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class SceneKeyFrame : SpatialAnimationKeyFrame
    {
        private float _Pitch;
        private float _Yaw;
        private float _DepthScale;

        private SceneKeyFrame()
        {
            _DepthScale = 1;
        }

        public SceneKeyFrame(Vector2 Position, bool IsProgressive, int NextKeyFrame)
            : base(Position, IsProgressive, NextKeyFrame)
        {
            _DepthScale = 1;
        }

        public SceneKeyFrame(BinaryReader BR)
            : base(BR)
        {
            _Pitch = BR.ReadSingle();
            _Yaw = BR.ReadSingle();
            _DepthScale = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            base.Save(BW);

            BW.Write(_Pitch);
            BW.Write(_Yaw);
            BW.Write(_DepthScale);
        }

        protected override VisibleAnimationObjectKeyFrame CopyAsVisibleAnimationObjectKeyFrame(AnimationClass.AnimationLayer ActiveLayer)
        {
            SceneKeyFrame NewSceneKeyFrame = new SceneKeyFrame();

            NewSceneKeyFrame.UpdateFrom(this);
            NewSceneKeyFrame._Pitch = _Pitch;
            NewSceneKeyFrame._Yaw = _Yaw;
            NewSceneKeyFrame._DepthScale = _DepthScale;

            return NewSceneKeyFrame;
        }

        #region Properties

        [CategoryAttribute("3D transform"),
        DescriptionAttribute(".")]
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

        [CategoryAttribute("3D transform"),
        DescriptionAttribute(".")]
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

        [CategoryAttribute("3D transform"),
        DescriptionAttribute(".")]
        public float DepthScale
        {
            get
            {
                return _DepthScale;
            }
            set
            {
                _DepthScale = value;
            }
        }

        #endregion
    }

    public class SceneTimeline : CoreTimeline
    {
        private const string TimelineType = "3D Scene";

        private ContentManager Content;
        private AnimationClass Owner;
        private AnimationClass.AnimationLayer Layer;
        private EffectPlayer Model;
        private AlphaTestEffect Effect;
        private GraphicsDevice Device;
        private string LoadedPath;
        // The model file read ahead for the next loading; null when the model reads its own.
        private ModelFile ReadFile;
        private string LoadedClip;
        private string _ScenePath = "";
        private string _Clip = "";
        private bool _Loop;
        private bool _Mirror;
        private float _ModelScale = 1;
        private double _PlaybackSpeed = 1;
        private double _StartSeconds;
        private double _ClipSeconds;
        private float _PerspectiveFieldOfView;
        private float _CameraDistance = 100;
        private float Z;
        private float Pitch;
        private float Yaw;
        private float DepthScale = 1;
        private int SampleFrame;
        // Lent by the game for this playback. Never saved.
        private readonly Dictionary<string, Texture2D> DicTextureByMaterialName;
        private readonly Dictionary<int, ModelNodePose> DicNodePose;
        private List<ModelNodeTrack> _ListNodeTrack;
        private readonly Dictionary<int, ModelMaterialSample> DicMaterialSample;
        private List<ModelMaterialTrack> _ListMaterialTrack;

        public SceneTimeline()
            : this(TimelineType)
        {
        }

        protected SceneTimeline(string TimelineType)
            : base(TimelineType, "New 3D Scene", true, true)
        {
            DicTextureByMaterialName = new Dictionary<string, Texture2D>();
            DicNodePose = new Dictionary<int, ModelNodePose>();
            _ListNodeTrack = new List<ModelNodeTrack>();
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            _ListMaterialTrack = new List<ModelMaterialTrack>();
            ScaleFactor = Vector2.One;
            Alpha = 255;
        }

        protected SceneTimeline(BinaryReader BR, ContentManager Content, string TimelineType)
            : base(BR, TimelineType, true, true)
        {
            DicTextureByMaterialName = new Dictionary<string, Texture2D>();
            DicNodePose = new Dictionary<int, ModelNodePose>();
            _ListNodeTrack = new List<ModelNodeTrack>();
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            _ListMaterialTrack = new List<ModelMaterialTrack>();
            this.Content = Content;
            ScenePath = BR.ReadString();
            Clip = BR.ReadString();
            Loop = BR.ReadBoolean();
            Mirror = BR.ReadBoolean();
            ModelScale = BR.ReadSingle();
            PlaybackSpeed = BR.ReadDouble();
            StartSeconds = BR.ReadDouble();
            PerspectiveFieldOfView = BR.ReadSingle();
            CameraDistance = BR.ReadSingle();

            ValidateCamera();
            int KeyFrameCount = BR.ReadInt32();
            if (KeyFrameCount < 1)
            {
                throw new InvalidDataException("A 3D scene timeline needs a transform key.");
            }

            for (int E = 0; E < KeyFrameCount; E++)
            {
                int Key = BR.ReadInt32();
                DicAnimationKeyFrame.Add(Key, new SceneKeyFrame(BR));
            }

            int NodeTrackCount = BR.ReadInt32();
            for (int N = 0; N < NodeTrackCount; N++)
            {
                _ListNodeTrack.Add(new ModelNodeTrack(BR));
            }

            int MaterialTrackCount = BR.ReadInt32();
            for (int M = 0; M < MaterialTrackCount; M++)
            {
                _ListMaterialTrack.Add(new ModelMaterialTrack(BR));
            }
        }

        public static string ResolvePath(string Relative)
        {
            string Root = Path.GetFullPath(ContentPaths.GetReadPath("Content")) + Path.DirectorySeparatorChar;
            string Extension = Path.GetExtension(Relative);

            if (string.IsNullOrWhiteSpace(Relative) || Path.IsPathRooted(Relative) || !string.Equals(Extension, ".glb", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("A 3D scene must be a GLB path relative to Content.");
            }

            string Full = Path.GetFullPath(Path.Combine(Root, Relative));
            if (!Full.StartsWith(Root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The 3D scene is outside Content.");
            }

            return Full;
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            SceneTimeline LoadedSceneTimeline = new SceneTimeline(BR, Content, TimelineType);
            LoadedSceneTimeline.Layer = ActiveLayer;
            return LoadedSceneTimeline;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            ResolvePath(ScenePath);
            if (DicAnimationKeyFrame.Count == 0)
            {
                throw new InvalidDataException("A 3D scene timeline needs a transform key.");
            }

            ValidateCamera();
            BW.Write(ScenePath);
            BW.Write(Clip);
            BW.Write(Loop);
            BW.Write(Mirror);
            BW.Write(ModelScale);
            BW.Write(PlaybackSpeed);
            BW.Write(StartSeconds);
            BW.Write(PerspectiveFieldOfView);
            BW.Write(CameraDistance);

            int[] ArrayKey = new int[DicAnimationKeyFrame.Count];
            int KeyIndex = 0;
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> KeyFrame in DicAnimationKeyFrame)
            {
                ArrayKey[KeyIndex] = KeyFrame.Key;
                KeyIndex++;
            }

            Array.Sort(ArrayKey);
            BW.Write(ArrayKey.Length);
            for (int K = 0; K < ArrayKey.Length; K++)
            {
                BW.Write(ArrayKey[K]);
                DicAnimationKeyFrame[ArrayKey[K]].Save(BW);
            }

            BW.Write(_ListNodeTrack.Count);
            foreach (ModelNodeTrack NodeTrack in _ListNodeTrack)
            {
                NodeTrack.Save(BW);
            }

            BW.Write(_ListMaterialTrack.Count);
            foreach (ModelMaterialTrack MaterialTrack in _ListMaterialTrack)
            {
                MaterialTrack.Save(BW);
            }
        }

        public override void Add(int Key, AnimationObjectKeyFrame Frame)
        {
            if (Frame == null)
            {
                SceneKeyFrame NewSceneKeyFrame = new SceneKeyFrame(Position, true, -1);
                NewSceneKeyFrame.ScaleFactor = ScaleFactor;
                NewSceneKeyFrame.AngleInRad = Angle;
                NewSceneKeyFrame.Alpha = Alpha;
                NewSceneKeyFrame.DrawingDepth = DrawingDepth;
                NewSceneKeyFrame.Z = Z;
                NewSceneKeyFrame.Pitch = Pitch;
                NewSceneKeyFrame.Yaw = Yaw;
                NewSceneKeyFrame.DepthScale = DepthScale;
                Frame = NewSceneKeyFrame;
            }

            if (!(Frame is SceneKeyFrame))
            {
                throw new ArgumentException("3D scene tracks require SceneKeyFrame transforms.", nameof(Frame));
            }

            base.Add(Key, Frame);
        }

        private void ValidateCamera()
        {
            if (!FloatingPoint.IsFinite(PerspectiveFieldOfView) || PerspectiveFieldOfView < 0 || PerspectiveFieldOfView >= MathHelper.Pi || !FloatingPoint.IsFinite(CameraDistance) || CameraDistance <= 1)
            {
                throw new InvalidDataException("Invalid scene perspective camera.");
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SceneTimeline NewSceneTimeline = new SceneTimeline();

            CopySceneSettingsTo(NewSceneTimeline, ActiveLayer);

            return NewSceneTimeline;
        }

        protected void CopySceneSettingsTo(SceneTimeline NewSceneTimeline, AnimationClass.AnimationLayer ActiveLayer)
        {
            NewSceneTimeline.ScenePath = ScenePath;
            NewSceneTimeline.Clip = Clip;
            NewSceneTimeline.Loop = Loop;
            NewSceneTimeline.Mirror = Mirror;
            NewSceneTimeline.PerspectiveFieldOfView = PerspectiveFieldOfView;
            NewSceneTimeline.CameraDistance = CameraDistance;
            NewSceneTimeline.ModelScale = ModelScale;
            NewSceneTimeline.PlaybackSpeed = PlaybackSpeed;
            NewSceneTimeline.StartSeconds = StartSeconds;
            NewSceneTimeline.Content = Content;
            NewSceneTimeline.Owner = Owner;
            NewSceneTimeline.Layer = ActiveLayer;
            NewSceneTimeline.GroupIndex = GroupIndex;
            NewSceneTimeline.UpdateFrom(this, ActiveLayer);
            foreach (ModelNodeTrack NodeTrack in _ListNodeTrack)
            {
                NewSceneTimeline._ListNodeTrack.Add(NodeTrack.Copy());
            }
            foreach (ModelMaterialTrack MaterialTrack in _ListMaterialTrack)
            {
                NewSceneTimeline._ListMaterialTrack.Add(MaterialTrack.Copy());
            }
        }

#if !WINDOWS_UAP
        public override void OnAnimationEditorLoad(AnimationClass ActiveAnimation)
        {
            Owner = ActiveAnimation;
            Content = ActiveAnimation.Content;
        }
#endif

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListReturnValue = new List<VisibleTimeline>();
            SceneTimeline NewSceneTimeline = new SceneTimeline();
            if (NewSceneTimeline.PickEditorScene(ActiveAnimation, ActiveLayer, KeyFrame, MousePosition))
            {
                ListReturnValue.Add(NewSceneTimeline);
            }

            return ListReturnValue;
        }

        /// <summary>Asks for the model file and places this new scene in the editor. False when the dialog is cancelled.</summary>
        protected bool PickEditorScene(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            using (OpenFileDialog Dialog = new OpenFileDialog())
            {
                Dialog.Title = "Select a scene inside Content";
                Dialog.Filter = "glTF models (*.glb)|*.glb";
                Dialog.InitialDirectory = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
                if (Dialog.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }

                string Relative = Path.GetRelativePath(Path.GetFullPath(ContentPaths.GetReadPath("Content")), Dialog.FileName);
                ScenePath = Relative;
                Name = Path.GetFileNameWithoutExtension(Relative);
                Owner = ActiveAnimation;
                Layer = ActiveLayer;
                Content = ActiveAnimation.Content;
                SpawnFrame = KeyFrame;
                IsUsed = true;
                Position = new Vector2(MousePosition.X, MousePosition.Y);
                GraphicsDevice Graphics = GameScreen.GraphicsDevice;
                IGraphicsDeviceService Service = ActiveAnimation.Content.ServiceProvider.GetService(typeof(IGraphicsDeviceService)) as IGraphicsDeviceService;
                if (Service != null)
                {
                    Graphics = Service.GraphicsDevice;
                }

                EnsureModel(Graphics);
                double Length = 1;
                if (Model.SelectedAnimationIndex >= 0)
                {
                    Length = Model.AnimationDuration(Model.ActiveAnimationName);
                }

                int FrameCount = (int)Math.Ceiling(Length * FramesPerSeconds);
                if (FrameCount < 1)
                {
                    FrameCount = 1;
                }

                DeathFrame = checked(KeyFrame + FrameCount);
                Add(KeyFrame, new SceneKeyFrame(Position, true, -1));
                UpdateAnimationObject(KeyFrame);
            }

            return true;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            Owner = ActiveAnimation;
            Layer = ActiveLayer;
            Content = ActiveAnimation.Content;
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            SampleFrame = KeyFrame;
            bool FoundPrevious = false;
            int Previous = int.MinValue;
            bool FoundNext = false;
            int Next = int.MaxValue;
            foreach (int Key in DicAnimationKeyFrame.Keys)
            {
                if (Key <= KeyFrame)
                {
                    if (!FoundPrevious || Key > Previous)
                    {
                        Previous = Key;
                        FoundPrevious = true;
                    }
                }
                else if (!FoundNext || Key < Next)
                {
                    Next = Key;
                    FoundNext = true;
                }
            }

            if (!FoundPrevious)
            {
                return;
            }

            SceneKeyFrame From = (SceneKeyFrame)DicAnimationKeyFrame[Previous];

            SceneKeyFrame To = From;
            if (FoundNext)
            {
                To = (SceneKeyFrame)DicAnimationKeyFrame[Next];
            }

            float Progress = 0;
            if (FoundNext && To.IsProgressive)
            {
                Progress = (KeyFrame - Previous) / (float)(Next - Previous);
            }

            Position = Vector2.Lerp(From.Position, To.Position, Progress);
            if (From.ListSpecialEffectNode.Count > 0 && Progress > 0)
            {
                List<Vector2> ListPoint = new List<Vector2>();
                ListPoint.Add(From.Position);
                ListPoint.AddRange(From.ListSpecialEffectNode);
                ListPoint.Add(To.Position);
                for (int C = ListPoint.Count - 1; C > 0; C--)
                {
                    for (int I = 0; I < C; I++)
                    {
                        ListPoint[I] = Vector2.Lerp(ListPoint[I], ListPoint[I + 1], Progress);
                    }
                }

                Position = ListPoint[0];
            }

            ScaleFactor = Vector2.Lerp(From.ScaleFactor, To.ScaleFactor, Progress);
            Angle = MathHelper.Lerp(From.AngleInRad, To.AngleInRad, Progress);
            Alpha = (int)MathHelper.Lerp(From.Alpha, To.Alpha, Progress);
            DrawingDepth = MathHelper.Lerp(From.DrawingDepth, To.DrawingDepth, Progress);
            Z = MathHelper.Lerp(From.Z, To.Z, Progress);
            Pitch = MathHelper.Lerp(From.Pitch, To.Pitch, Progress);
            Yaw = MathHelper.Lerp(From.Yaw, To.Yaw, Progress);
            DepthScale = MathHelper.Lerp(From.DepthScale, To.DepthScale, Progress);
            ClipSeconds = StartSeconds + Math.Max(0, KeyFrame - SpawnFrame) / FramesPerSeconds * PlaybackSpeed;
        }

        private void EnsureModel(GraphicsDevice Graphics)
        {
            if (Graphics == null)
            {
                throw new InvalidOperationException("A 3D scene needs a graphics device.");
            }

            string Path = ResolvePath(ScenePath);
            if (Model != null && Device == Graphics && LoadedPath == Path && LoadedClip == Clip)
            {
                return;
            }

            ReleaseResources();
            Device = Graphics;
            if (ReadFile != null && ReadFile.FilePath == Path)
            {
                Model = new EffectPlayer(Graphics, Content, ReadFile);
            }
            else
            {
                Model = new EffectPlayer(Graphics, Content, Path);
            }

            ReadFile = null;
            Model.IsPaused = true;
            Model.IsLooping = false;
            Model.Lighting = SceneLighting.Unlit;
            foreach (KeyValuePair<string, Texture2D> MaterialTexture in DicTextureByMaterialName)
            {
                Model.BindMaterialTexture(MaterialTexture.Key, MaterialTexture.Value);
            }

            if (!string.IsNullOrEmpty(Clip))
            {
                Model.PlayAnimation(Clip);
            }

            Effect = new AlphaTestEffect(Graphics);
            LoadedPath = Path;
            LoadedClip = Clip;
        }

        /// <summary>Shows a texture lent by the caller on one of the model's materials, in place of the model's own. Kept when the model is loaded again.</summary>
        protected void ShowTextureOnMaterial(string MaterialName, Texture2D MaterialTexture)
        {
            DicTextureByMaterialName[MaterialName] = MaterialTexture;
            if (Model != null)
            {
                Model.BindMaterialTexture(MaterialName, MaterialTexture);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
        }

        public override void Draw3D(CustomSpriteBatch g, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            if (SampleFrame < SpawnFrame || SampleFrame >= DeathFrame)
            {
                return;
            }

            if (Owner == null || Layer == null)
            {
                throw new InvalidOperationException("Spawn the 3D scene track before drawing it.");
            }

            EnsureModel(g.GraphicsDevice);
            // The canvas flips Y and the return to clip space flips it back, so the perspective path keeps the ordinary face winding.
            Model.ReverseCullWinding = false;
            SampleModel();
            GraphicsDevice Graphics = g.GraphicsDevice;
            Texture Texture = Graphics.Textures[0];
            IndexBuffer Indices = Graphics.Indices;
            try
            {
                DrawOnCanvas(Transform, Graphics);
            }
            finally
            {
                Graphics.Textures[0] = Texture;
                Graphics.Indices = Indices;
            }
        }

        public override void DrawWorld(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, float WorldOpacity)
        {
            DrawWorldModel(Graphics, Origin, World, View, Projection, Frame, Lighting, null, WorldOpacity);
        }

        public override void QueueWorldModels(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, AnimatedModelDrawBatch ModelBatch, float WorldOpacity)
        {
            DrawWorldModel(Graphics, Origin, World, View, Projection, Frame, Lighting, ModelBatch, WorldOpacity);
        }

        private void DrawWorldModel(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, AnimatedModelDrawBatch ModelBatch, float WorldOpacity)
        {
            if (Frame < SpawnFrame || Frame >= DeathFrame)
            {
                return;
            }

            UpdateAnimationObject(Frame);
            EnsureModel(Graphics);
            if (Model.Lighting != Lighting)
            {
                Model.Lighting = Lighting;
            }

            Model.ReverseCullWinding = false;
            SampleModel();
            float HorizontalSign = 1;
            if (Mirror)
            {
                HorizontalSign = -1;
            }

            Vector3 Offset = new Vector3(Position.X - Origin.X, Origin.Y - Position.Y, Z);
            Matrix Placement = Matrix.CreateScale(HorizontalSign * ModelScale * ScaleFactor.X, ModelScale * ScaleFactor.Y, ModelScale * DepthScale)
                * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), Angle) * Matrix.CreateTranslation(Offset);
            Matrix ModelWorld = Matrix.CreateScale(1, 1, -1) * Placement * World;
            float Opacity = MathHelper.Clamp(Alpha / 255f, 0, 1) * WorldOpacity;
            if (ModelBatch != null)
            {
                Model.AddToDrawBatch(ModelBatch, Effect, ModelWorld, Opacity);
            }
            else
            {
                Model.Draw(Graphics, new GameTime(), Effect, View, Projection, ModelWorld, Opacity);
            }
        }

        private void SampleModel()
        {
            double Time = ClipSeconds;
            if (Loop && Model.SelectedAnimationIndex >= 0)
            {
                double Duration = Model.AnimationDuration(Model.ActiveAnimationName);
                if (Duration > 0)
                {
                    Time = Time % Duration;
                }
            }

            if (_ListNodeTrack.Count > 0 || DicNodePose.Count > 0)
            {
                DicNodePose.Clear();
                foreach (ModelNodeTrack NodeTrack in _ListNodeTrack)
                {
                    ModelNodePose Pose = NodeTrack.Sample(SampleFrame - SpawnFrame);
                    if (Pose != null)
                    {
                        DicNodePose[NodeTrack.NodeIndex] = Pose;
                    }
                }
                Model.SetNodePoses(DicNodePose);
            }
            SampleMaterials(SampleFrame - SpawnFrame);
            Model.SetAnimationSeconds(Time, true);
        }

        private void DrawOnCanvas(Matrix Transform, GraphicsDevice Graphics)
        {
            // Models use Y-up; the authored canvas and marker positions use Y-down.
            float HorizontalSign = 1;
            if (Mirror)
            {
                HorizontalSign = -1;
            }

            Vector2 Position2D = Position;
            Matrix World = Matrix.CreateScale(HorizontalSign * ModelScale * ScaleFactor.X, ModelScale * ScaleFactor.Y,
                ModelScale * DepthScale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), 0) * Matrix.CreateScale(1, -1,
                1) * Matrix.CreateRotationZ(Angle) * Matrix.CreateTranslation(Position2D.X, Position2D.Y, Z);
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Graphics.Viewport.Width, Graphics.Viewport.Height, 0, -10000, 10000);
            if (PerspectiveFieldOfView > 0)
            {
                ValidateCamera();
                World = Matrix.CreateScale(HorizontalSign * ModelScale * ScaleFactor.X, ModelScale * ScaleFactor.Y,
                    ModelScale * DepthScale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), Angle);
                // The perspective depth orders the model, so the canvas depth Z is not added.
                float CanvasScale = Owner.ScreenHeight / (2f * CameraDistance * (float)Math.Tan(PerspectiveFieldOfView / 2f));
                Matrix Perspective = CanvasCamera.GetProjection(CanvasScale, CameraDistance, Position2D, Transform, Graphics.Viewport);
                Model.Draw(Graphics, new GameTime(), Effect, CanvasCamera.GetView(CameraDistance), Perspective, World, MathHelper.Clamp(Alpha / 255f, 0, 1));
            }
            else
            {
                Model.Draw(Graphics, new GameTime(), Effect, Matrix.Identity, Projection, World * Transform, MathHelper.Clamp(Alpha / 255f, 0, 1));
            }
        }

        private void SampleMaterials(int Frame)
        {
            if (_ListMaterialTrack.Count == 0 && DicMaterialSample.Count == 0)
            {
                return;
            }
            DicMaterialSample.Clear();
            foreach (ModelMaterialTrack MaterialTrack in _ListMaterialTrack)
            {
                if (!MaterialTrack.GetSample(Frame, out string TexturePath, out Vector2 TextureOffset, out float Opacity))
                {
                    continue;
                }
                Texture2D Texture = null;
                if (!string.IsNullOrEmpty(TexturePath))
                {
                    Texture = Content.Load<Texture2D>(TexturePath);
                }
                DicMaterialSample[MaterialTrack.MaterialIndex] = new ModelMaterialSample(Texture, TextureOffset, Opacity, MaterialTrack.Additive, MaterialTrack.WriteOpaqueDepth);
            }
            Model.SetMaterialSamples(DicMaterialSample);
        }

        // The model and its textures stay loaded when the track dies or the animation restarts, so a loop or a replay does not read them again.
        // The animation's Unload frees them.
        public override void ResetAnimationLayer()
        {
            SampleFrame = int.MinValue;
            base.ResetAnimationLayer();
        }

        public override void ReadModels(ModelLibrary Library)
        {
            string Path = ResolvePath(ScenePath);
            if (File.Exists(Path))
            {
                ReadFile = Library.Read(Path);
            }
        }

        public override void LoadResources(GraphicsDevice Graphics)
        {
            EnsureModel(Graphics);
            foreach (ModelMaterialTrack MaterialTrack in _ListMaterialTrack)
            {
                foreach (ModelMaterialKey MaterialKey in MaterialTrack.ListKey)
                {
                    if (!string.IsNullOrEmpty(MaterialKey.TexturePath))
                    {
                        Content.Load<Texture2D>(MaterialKey.TexturePath);
                    }
                }
            }
        }

        public override void ReleaseResources()
        {
            if (Model != null)
            {
                Model.Dispose();
            }

            if (Effect != null)
            {
                Effect.Dispose();
            }

            DicMaterialSample.Clear();
            DicNodePose.Clear();
            Model = null;
            Effect = null;
            Device = null;
            LoadedPath = null;
            LoadedClip = null;
        }

        #region Properties

        [Category("Model Animation")]
        [Description("Keyframes for model nodes, skeleton joints, and morph targets.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ModelNodeTrack> ListNodeTrack
        {
            get
            {
                return _ListNodeTrack;
            }
            set
            {
                _ListNodeTrack = value;
            }
        }

        [Category("Model Animation")]
        [Description("Texture, UV, and opacity keyframes for the model's materials.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ModelMaterialTrack> ListMaterialTrack
        {
            get
            {
                return _ListMaterialTrack;
            }
            set
            {
                _ListMaterialTrack = value;
            }
        }

        [CategoryAttribute("3D camera"),
        DescriptionAttribute("Vertical field of view in radians; zero uses the canvas orthographic projection.")]
        public float PerspectiveFieldOfView
        {
            get
            {
                return _PerspectiveFieldOfView;
            }
            set
            {
                _PerspectiveFieldOfView = value;
            }
        }

        [CategoryAttribute("3D camera"),
        DescriptionAttribute("Distance between the perspective camera and the scene origin.")]
        public float CameraDistance
        {
            get
            {
                return _CameraDistance;
            }
            set
            {
                _CameraDistance = value;
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute("GLB model path relative to Content.")]
        public string ScenePath
        {
            get
            {
                return _ScenePath;
            }
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    ResolvePath(value);
                }

                if (_ScenePath == value)
                {
                    return;
                }

                ReleaseResources();
                _ScenePath = value;
                if (_ScenePath == null)
                {
                    _ScenePath = "";
                }
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute("Empty selects the asset's default animation.")]
        public string Clip
        {
            get
            {
                return _Clip;
            }
            set
            {
                _Clip = value;
                if (_Clip == null)
                {
                    _Clip = "";
                }
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute(".")]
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

        [CategoryAttribute("3D scene"),
        DescriptionAttribute(".")]
        public bool Mirror
        {
            get
            {
                return _Mirror;
            }
            set
            {
                _Mirror = value;
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute("Pixels per exported model unit in the animation's authored canvas.")]
        public float ModelScale
        {
            get
            {
                return _ModelScale;
            }
            set
            {
                if (!FloatingPoint.IsFinite(value) || value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _ModelScale = value;
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute(".")]
        public double PlaybackSpeed
        {
            get
            {
                return _PlaybackSpeed;
            }
            set
            {
                if (!FloatingPoint.IsFinite(value) || value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _PlaybackSpeed = value;
            }
        }

        [CategoryAttribute("3D scene"),
        DescriptionAttribute("Clip offset in seconds. Scene time is driven only by the animation editor's frame.")]
        public double StartSeconds
        {
            get
            {
                return _StartSeconds;
            }
            set
            {
                if (!FloatingPoint.IsFinite(value) || value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _StartSeconds = value;
            }
        }

        [Browsable(false)]
        public double ClipSeconds
        {
            get
            {
                return _ClipSeconds;
            }
            private set
            {
                _ClipSeconds = value;
            }
        }

        public override int Width
        {
            get
            {
                return 96;
            }
        }

        public override int Height
        {
            get
            {
                return 96;
            }
        }

        #endregion
    }
}
