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
    public sealed class SceneKeyFrame : VisibleAnimationObjectKeyFrame
    {
        private float _Z;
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
            _Z = BR.ReadSingle();
            _Pitch = BR.ReadSingle();
            _Yaw = BR.ReadSingle();
            _DepthScale = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            base.Save(BW);

            BW.Write(_Z);
            BW.Write(_Pitch);
            BW.Write(_Yaw);
            BW.Write(_DepthScale);
        }

        protected override VisibleAnimationObjectKeyFrame CopyAsVisibleAnimationObjectKeyFrame(AnimationClass.AnimationLayer ActiveLayer)
        {
            SceneKeyFrame NewSceneKeyFrame = new SceneKeyFrame();

            NewSceneKeyFrame.UpdateFrom(this);
            NewSceneKeyFrame._Z = _Z;
            NewSceneKeyFrame._Pitch = _Pitch;
            NewSceneKeyFrame._Yaw = _Yaw;
            NewSceneKeyFrame._DepthScale = _DepthScale;

            return NewSceneKeyFrame;
        }

        #region Properties

        [CategoryAttribute("3D transform"),
        DescriptionAttribute(".")]
        public float Z
        {
            get
            {
                return _Z;
            }
            set
            {
                _Z = value;
            }
        }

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

    public sealed class SceneTimeline : CoreTimeline, IEffectTextureBindings
    {
        private const string TimelineType = "3D Scene";

        private ContentManager Content;
        private AnimationClass Owner;
        private AnimationClass.AnimationLayer Layer;
        private EffectPlayer Model;
        private AlphaTestEffect Effect;
        private GraphicsDevice Device;
        private string LoadedPath;
        private string LoadedClip;
        private string _ScenePath = "";
        private string _Clip = "";
        private string _AnchorMarker = "";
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
        // Runtime bindings are per animation instance and never serialized into an effect asset.
        private readonly Dictionary<string, Texture2D> DicMaterialTexture;

        public SceneTimeline()
            : base(TimelineType, "New 3D Scene")
        {
            DicMaterialTexture = new Dictionary<string, Texture2D>();
            ScaleFactor = Vector2.One;
            Alpha = 255;
        }

        private SceneTimeline(BinaryReader BR, ContentManager Content)
            : base(BR, TimelineType)
        {
            DicMaterialTexture = new Dictionary<string, Texture2D>();
            this.Content = Content;
            int Version = BR.ReadInt32();
            if (Version != 1 && Version != 2)
            {
                throw new InvalidDataException("Unsupported 3D scene timeline version.");
            }

            ScenePath = BR.ReadString();
            Clip = BR.ReadString();
            AnchorMarker = BR.ReadString();
            Loop = BR.ReadBoolean();
            Mirror = BR.ReadBoolean();
            ModelScale = BR.ReadSingle();
            PlaybackSpeed = BR.ReadDouble();
            StartSeconds = BR.ReadDouble();
            if (Version >= 2)
            {
                PerspectiveFieldOfView = BR.ReadSingle();
                CameraDistance = BR.ReadSingle();
            }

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
        }

        public static string ResolvePath(string Relative)
        {
            string Root = Path.GetFullPath(ContentPaths.GetReadPath("Content")) + Path.DirectorySeparatorChar;
            string Extension = Path.GetExtension(Relative);

            if (string.IsNullOrWhiteSpace(Relative) || Path.IsPathRooted(Relative) || (!string.Equals(Extension, ".glb", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Extension, ".pefx", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidDataException("A 3D scene must be a GLB or PEFX path relative to Content.");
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
            SceneTimeline LoadedSceneTimeline = new SceneTimeline(BR, Content);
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
            int Version = 1;
            if (PerspectiveFieldOfView != 0)
            {
                Version = 2;
            }

            BW.Write(Version);
            BW.Write(ScenePath);
            BW.Write(Clip);
            BW.Write(AnchorMarker);
            BW.Write(Loop);
            BW.Write(Mirror);
            BW.Write(ModelScale);
            BW.Write(PlaybackSpeed);
            BW.Write(StartSeconds);
            if (PerspectiveFieldOfView != 0)
            {
                BW.Write(PerspectiveFieldOfView);
                BW.Write(CameraDistance);
            }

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

            NewSceneTimeline.ScenePath = ScenePath;
            NewSceneTimeline.Clip = Clip;
            NewSceneTimeline.AnchorMarker = AnchorMarker;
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

            return NewSceneTimeline;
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
            using (OpenFileDialog Dialog = new OpenFileDialog())
            {
                Dialog.Title = "Select a scene inside Content";
                Dialog.Filter = "Effect or glTF scene (*.pefx;*.glb)|*.pefx;*.glb";
                Dialog.InitialDirectory = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
                if (Dialog.ShowDialog() != DialogResult.OK)
                {
                    return ListReturnValue;
                }

                string Relative = Path.GetRelativePath(Path.GetFullPath(ContentPaths.GetReadPath("Content")), Dialog.FileName);
                SceneTimeline NewSceneTimeline = new SceneTimeline();
                NewSceneTimeline.ScenePath = Relative;
                NewSceneTimeline.Name = Path.GetFileNameWithoutExtension(Relative);
                NewSceneTimeline.Owner = ActiveAnimation;
                NewSceneTimeline.Layer = ActiveLayer;
                NewSceneTimeline.Content = ActiveAnimation.Content;
                NewSceneTimeline.SpawnFrame = KeyFrame;
                NewSceneTimeline.IsUsed = true;
                NewSceneTimeline.Position = new Vector2(MousePosition.X, MousePosition.Y);
                try
                {
                    GraphicsDevice Graphics = GameScreen.GraphicsDevice;
                    IGraphicsDeviceService Service = ActiveAnimation.Content.ServiceProvider.GetService(typeof(IGraphicsDeviceService)) as IGraphicsDeviceService;
                    if (Service != null)
                    {
                        Graphics = Service.GraphicsDevice;
                    }

                    NewSceneTimeline.EnsureModel(Graphics);
                    double Length = 1;
                    if (NewSceneTimeline.Model.SelectedAnimationIndex >= 0)
                    {
                        Length = NewSceneTimeline.Model.AnimationDuration(NewSceneTimeline.Model.ActiveAnimationName);
                    }

                    int FrameCount = (int)Math.Ceiling(Length * FramesPerSeconds);
                    if (FrameCount < 1)
                    {
                        FrameCount = 1;
                    }

                    NewSceneTimeline.DeathFrame = checked(KeyFrame + FrameCount);
                    NewSceneTimeline.Add(KeyFrame, new SceneKeyFrame(NewSceneTimeline.Position, true, -1));
                    NewSceneTimeline.UpdateAnimationObject(KeyFrame);
                    ListReturnValue.Add(NewSceneTimeline);
                }
                catch
                {
                    NewSceneTimeline.ReleaseResources();
                    throw;
                }
            }

            return ListReturnValue;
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
            foreach (int Key in Keys)
            {
                if (Key <= KeyFrame && (!FoundPrevious || Key > Previous))
                {
                    Previous = Key;
                    FoundPrevious = true;
                }
            }

            if (!FoundPrevious)
            {
                return;
            }

            SceneKeyFrame From = (SceneKeyFrame)DicAnimationKeyFrame[Previous];
            bool FoundNext = false;
            int Next = int.MaxValue;
            foreach (int Key in Keys)
            {
                if (Key > KeyFrame && (!FoundNext || Key < Next))
                {
                    Next = Key;
                    FoundNext = true;
                }
            }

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
            try
            {
                Model = new EffectPlayer(Graphics, Content, Path);
                Model.IsPaused = true;
                Model.IsLooping = false;
                Model.Lighting = SceneLighting.Unlit;
                foreach (KeyValuePair<string, Texture2D> Binding in DicMaterialTexture)
                {
                    Model.BindMaterialTexture(Binding.Key, Binding.Value);
                }

                if (!string.IsNullOrEmpty(Clip))
                {
                    Model.PlayAnimation(Clip);
                }

                Effect = new AlphaTestEffect(Graphics);
                LoadedPath = Path;
                LoadedClip = Clip;
            }
            catch
            {
                ReleaseResources();
                throw;
            }
        }

        public void BindMaterialTexture(string MaterialName, Texture2D Texture)
        {
            if (Texture == null || Texture.IsDisposed)
            {
                throw new ArgumentException("A live texture is required.", nameof(Texture));
            }

            DicMaterialTexture[MaterialName] = Texture;
            if (Model != null)
            {
                Model.BindMaterialTexture(MaterialName, Texture);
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
            // The clip-to-canvas Y reflection changes the face winding relative to ordinary scene playback.
            Model.ReverseCullWinding = PerspectiveFieldOfView > 0;
            Vector2 Anchor = Vector2.Zero;
            Vector2 AnchorScale = Vector2.One;
            float AnchorAngle = 0;
            if (!string.IsNullOrEmpty(AnchorMarker))
            {
                List<MarkerTimeline> ListMarker = new List<MarkerTimeline>();
                for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
                {
                    if (Layer.ListActiveMarker[M].MarkerType == AnchorMarker)
                    {
                        ListMarker.Add(Layer.ListActiveMarker[M]);
                    }
                }

                if (ListMarker.Count != 1)
                {
                    throw new InvalidDataException("3D scene anchor requires exactly one active marker of type '" + AnchorMarker + "'.");
                }

                Anchor = ListMarker[0].Position;
                AnchorScale = ListMarker[0].ScaleFactor;
                AnchorAngle = ListMarker[0].Angle;
            }

            double Time = ClipSeconds;
            if (Loop && Model.SelectedAnimationIndex >= 0)
            {
                double Duration = Model.AnimationDuration(Model.ActiveAnimationName);
                if (Duration > 0)
                {
                    Time = Time % Duration;
                }
            }

            Model.SetAnimationSeconds(Time, true);
            GraphicsDevice Graphics = g.GraphicsDevice;
            Texture Texture = Graphics.Textures[0];
            IndexBuffer Indices = Graphics.Indices;
            try
            {
                // Models use Y-up; the authored canvas and marker positions use Y-down.
                float HorizontalSign = 1;
                if (Mirror)
                {
                    HorizontalSign = -1;
                }

                Vector2 OffsetPosition = Vector2.Transform(Position * AnchorScale, Matrix.CreateRotationZ(AnchorAngle));
                Vector2 Position2D = Anchor + OffsetPosition;
                Matrix World = Matrix.CreateScale(HorizontalSign * ModelScale * ScaleFactor.X * AnchorScale.X, ModelScale * ScaleFactor.Y * AnchorScale.Y,
                    ModelScale * DepthScale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), 0) * Matrix.CreateScale(1, -1,
                    1) * Matrix.CreateRotationZ(Angle + AnchorAngle) * Matrix.CreateTranslation(Position2D.X, Position2D.Y, Z);
                Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Graphics.Viewport.Width, Graphics.Viewport.Height, 0, -10000, 10000);
                if (PerspectiveFieldOfView > 0)
                {
                    ValidateCamera();
                    World = Matrix.CreateScale(HorizontalSign * ModelScale * ScaleFactor.X, ModelScale * ScaleFactor.Y,
                        ModelScale * DepthScale) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(Yaw), MathHelper.ToRadians(Pitch), Angle);
                    Matrix View = Matrix.CreateLookAt(new Vector3(0, 0, CameraDistance), Vector3.Zero, Vector3.Up);
                    Matrix Perspective = Matrix.CreatePerspectiveFieldOfView(PerspectiveFieldOfView, Owner.ScreenWidth / (float)Owner.ScreenHeight, 1, 12000);
                    Matrix Canvas = Matrix.CreateScale(Owner.ScreenWidth / 2f, -Owner.ScreenHeight / 2f, 1) * Matrix.CreateTranslation(Position2D.X, Position2D.Y, Z) * Transform;
                    Model.Draw(Graphics, new GameTime(), Effect, View, Perspective * Canvas * Projection, World, MathHelper.Clamp(Alpha / 255f, 0, 1));
                }
                else
                {
                    Model.Draw(Graphics, new GameTime(), Effect, Matrix.Identity, Projection, World * Transform, MathHelper.Clamp(Alpha / 255f, 0, 1));
                }
            }
            finally
            {
                Graphics.Textures[0] = Texture;
                Graphics.Indices = Indices;
            }
        }

        public override void OnDeathFrame(AnimationClass ActiveAnimation)
        {
            ReleaseResources();
            base.OnDeathFrame(ActiveAnimation);
        }

        public override void ResetAnimationLayer()
        {
            ReleaseResources();
            SampleFrame = int.MinValue;
            base.ResetAnimationLayer();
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

            Model = null;
            Effect = null;
            Device = null;
            LoadedPath = null;
            LoadedClip = null;
        }

        #region Properties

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
        DescriptionAttribute(".")]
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
        DescriptionAttribute("PEFX effect or GLB model path relative to Content.")]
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
        DescriptionAttribute("Optional MarkerType in this layer. Position keys become offsets from that marker.")]
        public string AnchorMarker
        {
            get
            {
                return _AnchorMarker;
            }
            set
            {
                _AnchorMarker = value;
                if (_AnchorMarker == null)
                {
                    _AnchorMarker = "";
                }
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
        public override bool HasSceneRendering
        {
            get
            {
                return true;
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
