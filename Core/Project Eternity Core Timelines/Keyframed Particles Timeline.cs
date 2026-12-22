using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class ParticleMotionKey
    {
        private int _Frame;
        private Vector3 _Position;
        private Vector3 _CenterOffset;
        private Vector3 _HorizontalAxis;
        private Vector3 _VerticalAxis;
        private Vector3 _Tint;
        private float _Opacity = 1;
        private Vector2 _TextureOffset;
        private string _TexturePath = "";

        public ParticleMotionKey()
        {
            _HorizontalAxis = Vector3.UnitX * 8;
            _VerticalAxis = -Vector3.UnitY * 8;
            _Tint = Vector3.One;
        }

        internal ParticleMotionKey(BinaryReader BR)
        {
            _Frame = BR.ReadInt32();
            _Position = ReadVector(BR);
            _CenterOffset = ReadVector(BR);
            _HorizontalAxis = ReadVector(BR);
            _VerticalAxis = ReadVector(BR);
            _Tint = ReadVector(BR);
            _Opacity = BR.ReadSingle();
            _TextureOffset = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _TexturePath = BR.ReadString();
        }

        internal void Save(BinaryWriter BW)
        {
            BW.Write(_Frame);
            WriteVector(BW, _Position);
            WriteVector(BW, _CenterOffset);
            WriteVector(BW, _HorizontalAxis);
            WriteVector(BW, _VerticalAxis);
            WriteVector(BW, _Tint);
            BW.Write(_Opacity);
            BW.Write(_TextureOffset.X);
            BW.Write(_TextureOffset.Y);
            BW.Write(_TexturePath);
        }

        internal static Vector3 ReadVector(BinaryReader BR)
        {
            return new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        internal static void WriteVector(BinaryWriter BW, Vector3 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
        }

        public override string ToString()
        {
            return "Frame " + _Frame;
        }

        #region Properties

        [Category("Particle Key")]
        [Description("Frame relative to the start of the particle timeline.")]
        public int Frame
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

        [Category("Particle Key")]
        [Description("Position of the particle pivot.")]
        public Vector3 Position
        {
            get
            {
                return _Position;
            }
            set
            {
                _Position = value;
            }
        }

        [Category("Particle Key")]
        [Description("Offset from the pivot to the center of the image.")]
        public Vector3 CenterOffset
        {
            get
            {
                return _CenterOffset;
            }
            set
            {
                _CenterOffset = value;
            }
        }

        [Category("Particle Key")]
        [Description("Direction and half width of the image.")]
        public Vector3 HorizontalAxis
        {
            get
            {
                return _HorizontalAxis;
            }
            set
            {
                _HorizontalAxis = value;
            }
        }

        [Category("Particle Key")]
        [Description("Direction and half height from the upper edge toward the lower edge.")]
        public Vector3 VerticalAxis
        {
            get
            {
                return _VerticalAxis;
            }
            set
            {
                _VerticalAxis = value;
            }
        }

        [Category("Particle Key")]
        [Description("Red, green, and blue multipliers from zero to one.")]
        public Vector3 Tint
        {
            get
            {
                return _Tint;
            }
            set
            {
                _Tint = value;
            }
        }

        [Category("Particle Key")]
        [Description("Opacity from zero to one.")]
        public float Opacity
        {
            get
            {
                return _Opacity;
            }
            set
            {
                _Opacity = value;
            }
        }

        [Category("Particle Key")]
        [Description("UV offset from the base texture coordinates.")]
        public Vector2 TextureOffset
        {
            get
            {
                return _TextureOffset;
            }
            set
            {
                _TextureOffset = value;
            }
        }

        [Category("Particle Key")]
        [Description("Texture used from this frame onward until the next key. An empty path uses the particle's default texture.")]
        [DefaultValue("")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = value;
            }
        }

        #endregion
    }

    public sealed class ParticleMotion
    {
        private string _Name = "Particle";
        private string _TexturePath = "";
        private bool _Additive;
        private bool _FacesCamera;
        private bool _DoubleSided;
        private Vector4 _TextureBounds;
        private Matrix BillboardBasis = Matrix.Identity;
        private Matrix InverseBillboardBasis = Matrix.Identity;
        private List<ParticleMotionKey> _ListKey;

        public ParticleMotion()
        {
            _ListKey = new List<ParticleMotionKey>();
            _TextureBounds = new Vector4(0, 0, 1, 1);
        }

        internal ParticleMotion(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _TexturePath = BR.ReadString();
            _Additive = BR.ReadBoolean();
            _FacesCamera = BR.ReadBoolean();
            _DoubleSided = BR.ReadBoolean();
            BillboardBasis = new Matrix(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), 0, BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), 0,
                BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), 0, 0, 0, 0, 1);
            InverseBillboardBasis = Matrix.Invert(BillboardBasis);
            _TextureBounds = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            int KeyCount = BR.ReadInt32();
            _ListKey = new List<ParticleMotionKey>(KeyCount);
            for (int K = 0; K < KeyCount; K++)
            {
                _ListKey.Add(new ParticleMotionKey(BR));
            }
        }

        internal void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_TexturePath);
            BW.Write(_Additive);
            BW.Write(_FacesCamera);
            BW.Write(_DoubleSided);
            BW.Write(BillboardBasis.M11);
            BW.Write(BillboardBasis.M12);
            BW.Write(BillboardBasis.M13);
            BW.Write(BillboardBasis.M21);
            BW.Write(BillboardBasis.M22);
            BW.Write(BillboardBasis.M23);
            BW.Write(BillboardBasis.M31);
            BW.Write(BillboardBasis.M32);
            BW.Write(BillboardBasis.M33);
            BW.Write(_TextureBounds.X);
            BW.Write(_TextureBounds.Y);
            BW.Write(_TextureBounds.Z);
            BW.Write(_TextureBounds.W);
            BW.Write(_ListKey.Count);
            foreach (ParticleMotionKey Key in _ListKey)
            {
                Key.Save(BW);
            }
        }

        internal bool Sample(int Frame, Matrix Facing, Matrix View, ParticleQuad Quad)
        {
            ParticleMotionKey Earlier = null;
            ParticleMotionKey Later = null;
            foreach (ParticleMotionKey Key in _ListKey)
            {
                if (Key.Frame <= Frame && (Earlier == null || Key.Frame > Earlier.Frame))
                {
                    Earlier = Key;
                }
                else if (Key.Frame > Frame && (Later == null || Key.Frame < Later.Frame))
                {
                    Later = Key;
                }
            }

            if (Earlier == null || (Later == null && Frame != Earlier.Frame))
            {
                return false;
            }

            float Progress = 0;
            if (Later == null)
            {
                Later = Earlier;
            }
            else
            {
                Progress = Convert.ToSingle(Frame - Earlier.Frame) / (Later.Frame - Earlier.Frame);
            }

            float Opacity = MathHelper.Clamp(MathHelper.Lerp(Earlier.Opacity, Later.Opacity, Progress), 0, 1);
            if (Opacity <= 0)
            {
                return false;
            }

            Vector3 Position = Vector3.Lerp(Earlier.Position, Later.Position, Progress);
            Vector3 Offset = Vector3.Lerp(Earlier.CenterOffset, Later.CenterOffset, Progress);
            Vector3 Right = Vector3.Lerp(Earlier.HorizontalAxis, Later.HorizontalAxis, Progress);
            Vector3 Down = Vector3.Lerp(Earlier.VerticalAxis, Later.VerticalAxis, Progress);
            if (_FacesCamera)
            {
                Matrix Rotate = InverseBillboardBasis * Facing * BillboardBasis;
                Offset = Vector3.TransformNormal(Offset, Rotate);
                Right = Vector3.TransformNormal(Right, Rotate);
                Down = Vector3.TransformNormal(Down, Rotate);
            }

            Vector3 Center = Position + Offset;
            Vector3 Tint = Vector3.Lerp(Earlier.Tint, Later.Tint, Progress);
            Color Color = new Color(Tint.X * Opacity, Tint.Y * Opacity, Tint.Z * Opacity, Opacity);
            Vector2 TextureOffset = Vector2.Lerp(Earlier.TextureOffset, Later.TextureOffset, Progress);
            Quad.TopLeft = new VertexPositionColorTexture(Center - Right - Down, Color, new Vector2(_TextureBounds.X, _TextureBounds.Y) + TextureOffset);
            Quad.BottomLeft = new VertexPositionColorTexture(Center - Right + Down, Color, new Vector2(_TextureBounds.X, _TextureBounds.W) + TextureOffset);
            Quad.TopRight = new VertexPositionColorTexture(Center + Right - Down, Color, new Vector2(_TextureBounds.Z, _TextureBounds.Y) + TextureOffset);
            Quad.BottomRight = new VertexPositionColorTexture(Center + Right + Down, Color, new Vector2(_TextureBounds.Z, _TextureBounds.W) + TextureOffset);
            Quad.TexturePath = Earlier.TexturePath;
            if (string.IsNullOrEmpty(Quad.TexturePath))
            {
                Quad.TexturePath = _TexturePath;
            }
            Quad.Additive = _Additive;
            Quad.DoubleSided = _DoubleSided;
            Quad.Depth = Vector3.Transform(Center, View).Z;
            return true;
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [Category("Particle Motion")]
        [Description("Name displayed in the motion list.")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Texture asset under Content, without extension.")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Add light to the pixels behind this particle.")]
        public bool Additive
        {
            get
            {
                return _Additive;
            }
            set
            {
                _Additive = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Rotate the particle toward the active camera.")]
        public bool FacesCamera
        {
            get
            {
                return _FacesCamera;
            }
            set
            {
                _FacesCamera = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Show the sprite from both sides.")]
        [DefaultValue(false)]
        public bool DoubleSided
        {
            get
            {
                return _DoubleSided;
            }
            set
            {
                _DoubleSided = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Image UV coordinates in left, top, right, bottom order.")]
        public Vector4 TextureBounds
        {
            get
            {
                return _TextureBounds;
            }
            set
            {
                _TextureBounds = value;
            }
        }

        [Category("Particle Motion")]
        [Description("Position, size, and opacity keys for this particle.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ParticleMotionKey> Keys
        {
            get
            {
                return _ListKey;
            }
            set
            {
                _ListKey = value;
            }
        }

        #endregion
    }

    internal sealed class ParticleQuad : IComparable<ParticleQuad>
    {
        public VertexPositionColorTexture TopLeft;
        public VertexPositionColorTexture BottomLeft;
        public VertexPositionColorTexture TopRight;
        public VertexPositionColorTexture BottomRight;
        public string TexturePath;
        public bool Additive;
        public bool DoubleSided;
        public float Depth;
        public int Order;

        public int CompareTo(ParticleQuad Other)
        {
            int Comparison = Depth.CompareTo(Other.Depth);
            if (Comparison == 0)
            {
                Comparison = Order.CompareTo(Other.Order);
            }
            return Comparison;
        }
    }

    public sealed class KeyframedParticlesTimeline : CoreTimeline
    {
        private const string TimelineType = "Keyframed Particles";
        private readonly List<ParticleQuad> ListQuad;
        private readonly List<ParticleQuad> ListAlphaQuad;
        private ContentManager Content;
        private VertexPositionColorTexture[] ArrayVertex;
        private AlphaTestEffect Shader;
        private BlendState AdditiveBlend;
        private int SampledFrame;
        private float _CanvasScale = 1;
        private bool _MirrorDepth;
        private float _CameraDistance;
        private List<ParticleMotion> _ListMotion;

        public KeyframedParticlesTimeline()
            : base(TimelineType, "New Keyframed Particles", true)
        {
            ListQuad = new List<ParticleQuad>();
            ListAlphaQuad = new List<ParticleQuad>();
            ArrayVertex = new VertexPositionColorTexture[6];
            _ListMotion = new List<ParticleMotion>();
        }

        private KeyframedParticlesTimeline(BinaryReader BR)
            : base(BR, TimelineType, true)
        {
            ListQuad = new List<ParticleQuad>();
            ListAlphaQuad = new List<ParticleQuad>();
            ArrayVertex = new VertexPositionColorTexture[6];
            _CanvasScale = BR.ReadSingle();
            _MirrorDepth = BR.ReadBoolean();
            _CameraDistance = BR.ReadSingle();
            int MotionCount = BR.ReadInt32();
            _ListMotion = new List<ParticleMotion>(MotionCount);
            for (int M = 0; M < MotionCount; M++)
            {
                _ListMotion.Add(new ParticleMotion(BR));
            }

            int KeyCount = BR.ReadInt32();
            for (int K = 0; K < KeyCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new SpatialAnimationKeyFrame(BR));
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            KeyframedParticlesTimeline LoadedParticles = new KeyframedParticlesTimeline(BR);
            LoadedParticles.Content = Content;
            return LoadedParticles;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CanvasScale);
            BW.Write(_MirrorDepth);
            BW.Write(_CameraDistance);
            BW.Write(_ListMotion.Count);
            foreach (ParticleMotion Motion in _ListMotion)
            {
                Motion.Save(BW);
            }
            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Entry in DicAnimationKeyFrame)
            {
                BW.Write(Entry.Key);
                Entry.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            using MemoryStream Buffer = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(Buffer, System.Text.Encoding.UTF8, true);
            BW.Write(Name);
            BW.Write(GroupIndex);
            BW.Write(SpawnFrame);
            BW.Write(DeathFrame);
            DoSave(BW);
            BW.Flush();
            Buffer.Position = 0;
            using BinaryReader BR = new BinaryReader(Buffer);
            KeyframedParticlesTimeline CopiedParticles = new KeyframedParticlesTimeline(BR);
            CopiedParticles.Content = Content;
            return CopiedParticles;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            KeyframedParticlesTimeline Particles = new KeyframedParticlesTimeline();
            Particles.Content = ActiveAnimation.Content;
            Particles.Position = new Vector2(MousePosition.X, MousePosition.Y);
            Particles.SpawnFrame = KeyFrame;
            Particles.DeathFrame = KeyFrame + 60;
            Particles.DicAnimationKeyFrame.Add(KeyFrame, new SpatialAnimationKeyFrame(Particles.Position, true, -1));
            Particles._ListMotion.Add(new ParticleMotion());
            Particles.IsUsed = true;
            return new List<VisibleTimeline> { Particles };
        }
#endif

        public override void CreateKeyFrame(AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            GetSurroundingKeyFrames(KeyFrame, out int PreviousFrame, out int NextFrame);
            if (PreviousFrame >= 0)
            {
                DicAnimationKeyFrame[PreviousFrame].NextKeyFrame = KeyFrame;
            }
            DicAnimationKeyFrame.Add(KeyFrame, new SpatialAnimationKeyFrame(Position, true, NextFrame));
            NextEventKeyFrame = KeyFrame;
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            SampledFrame = KeyFrame;
            if (DicAnimationKeyFrame.TryGetValue(KeyFrame, out VisibleAnimationObjectKeyFrame Anchor))
            {
                Position = Anchor.Position;
                return;
            }
            GetSurroundingKeyFrames(KeyFrame, out int PreviousFrame, out int NextFrame);
            if (PreviousFrame >= 0)
            {
                Position = DicAnimationKeyFrame[PreviousFrame].Position;
                if (NextFrame >= 0 && DicAnimationKeyFrame[NextFrame].IsProgressive)
                {
                    float Progress = Convert.ToSingle(KeyFrame - PreviousFrame) / (NextFrame - PreviousFrame);
                    Position = Vector2.Lerp(Position, DicAnimationKeyFrame[NextFrame].Position, Progress);
                }
            }
        }

        public override void BeginDraw(CustomSpriteBatch Batch)
        {
        }

        public override void Draw(CustomSpriteBatch Batch, bool IsInEditMode)
        {
        }

        public override void Draw3D(CustomSpriteBatch Batch, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            GraphicsDevice Graphics = Batch.GraphicsDevice;
            if (_CameraDistance > 0)
            {
                DrawParticles(Graphics, Matrix.Identity, CanvasCamera.GetView(_CameraDistance), CanvasCamera.GetProjection(_CanvasScale, _CameraDistance, Position, Transform, Graphics.Viewport));
                return;
            }

            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Graphics.Viewport.Width, Graphics.Viewport.Height, 0, -10000, 10000);
            Matrix World = Matrix.CreateScale(_CanvasScale, -_CanvasScale, _CanvasScale) * Matrix.CreateTranslation(Position.X, Position.Y, 0) * Transform;
            DrawParticles(Graphics, World, Matrix.Identity, Projection);
        }

        public override void DrawWorld(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, float WorldOpacity)
        {
            UpdateAnimationObject(Frame);
            Matrix Placement = Matrix.CreateTranslation(Position.X - Origin.X, Origin.Y - Position.Y, 0);
            if (_MirrorDepth)
            {
                Placement = Matrix.CreateScale(1, 1, -1) * Placement;
            }
            DrawParticles(Graphics, Placement * World, View, Projection, WorldOpacity);
        }

        private void DrawParticles(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection, float WorldOpacity = 1)
        {
            if (SampledFrame < SpawnFrame || SampledFrame >= DeathFrame)
            {
                return;
            }

            Matrix ModelView = World * View;
            ModelView.Decompose(out _, out Quaternion CameraOrientation, out _);
            Matrix Facing = Matrix.CreateFromQuaternion(Quaternion.Conjugate(CameraOrientation));
            ListAlphaQuad.Clear();
            int VisibleCount = 0;
            for (int M = 0; M < _ListMotion.Count; M++)
            {
                if (VisibleCount == ListQuad.Count)
                {
                    ListQuad.Add(new ParticleQuad());
                }
                ParticleQuad Quad = ListQuad[VisibleCount];
                if (!_ListMotion[M].Sample(SampledFrame - SpawnFrame, Facing, ModelView, Quad))
                {
                    continue;
                }
                Quad.Order = M;
                VisibleCount++;
                if (!Quad.Additive)
                {
                    ListAlphaQuad.Add(Quad);
                }
            }
            if (VisibleCount == 0)
            {
                return;
            }

            if (Shader == null || Shader.GraphicsDevice != Graphics)
            {
                ReleaseResources();
                Shader = new AlphaTestEffect(Graphics) { VertexColorEnabled = true, ReferenceAlpha = 255 };
                AdditiveBlend = new BlendState
                {
                    ColorSourceBlend = Blend.One,
                    ColorDestinationBlend = Blend.One,
                    AlphaSourceBlend = Blend.Zero,
                    AlphaDestinationBlend = Blend.One
                };
            }

            BlendState PreviousBlend = Graphics.BlendState;
            DepthStencilState PreviousDepth = Graphics.DepthStencilState;
            RasterizerState PreviousRaster = Graphics.RasterizerState;
            SamplerState PreviousSampler = Graphics.SamplerStates[0];
            Texture PreviousTexture = Graphics.Textures[0];
            try
            {
                Shader.World = World;
                Shader.View = View;
                Shader.Projection = Projection;
                Shader.Alpha = WorldOpacity;
                Graphics.SamplerStates[0] = SamplerState.LinearWrap;
                Graphics.BlendState = BlendState.AlphaBlend;
                RasterizerState CullBackFace = RasterizerState.CullClockwise;
                if ((ModelView * Projection).Determinant() > 0)
                {
                    CullBackFace = RasterizerState.CullCounterClockwise;
                }
                Graphics.DepthStencilState = DepthStencilState.Default;
                Shader.AlphaFunction = CompareFunction.Equal;
                DrawQuads(Graphics, ListQuad, VisibleCount, false, CullBackFace);
                Graphics.DepthStencilState = DepthStencilState.DepthRead;
                Shader.AlphaFunction = CompareFunction.Less;
                ListAlphaQuad.Sort();
                DrawQuads(Graphics, ListAlphaQuad, ListAlphaQuad.Count, false, CullBackFace);
                Graphics.BlendState = AdditiveBlend;
                Shader.AlphaFunction = CompareFunction.Always;
                DrawQuads(Graphics, ListQuad, VisibleCount, true, RasterizerState.CullNone);
            }
            finally
            {
                Graphics.BlendState = PreviousBlend;
                Graphics.DepthStencilState = PreviousDepth;
                Graphics.RasterizerState = PreviousRaster;
                Graphics.SamplerStates[0] = PreviousSampler;
                Graphics.Textures[0] = PreviousTexture;
            }
        }

        private void DrawQuads(GraphicsDevice Graphics, List<ParticleQuad> ListBatch, int Count, bool Additive, RasterizerState CullBackFace)
        {
            int VertexCount = 0;
            string TexturePath = null;
            RasterizerState CullMode = CullBackFace;
            for (int Q = 0; Q < Count; Q++)
            {
                ParticleQuad Quad = ListBatch[Q];
                if (Quad.Additive != Additive || string.IsNullOrEmpty(Quad.TexturePath))
                {
                    continue;
                }
                RasterizerState NextCullMode = CullBackFace;
                if (Quad.DoubleSided)
                {
                    NextCullMode = RasterizerState.CullNone;
                }
                if (VertexCount > 0 && (TexturePath != Quad.TexturePath || CullMode != NextCullMode))
                {
                    Graphics.RasterizerState = CullMode;
                    DrawBatch(Graphics, TexturePath, VertexCount);
                    VertexCount = 0;
                }
                TexturePath = Quad.TexturePath;
                CullMode = NextCullMode;
                if (VertexCount + 6 > ArrayVertex.Length)
                {
                    Array.Resize(ref ArrayVertex, ArrayVertex.Length * 2);
                }
                ArrayVertex[VertexCount++] = Quad.TopLeft;
                ArrayVertex[VertexCount++] = Quad.BottomLeft;
                ArrayVertex[VertexCount++] = Quad.TopRight;
                ArrayVertex[VertexCount++] = Quad.BottomRight;
                ArrayVertex[VertexCount++] = Quad.TopRight;
                ArrayVertex[VertexCount++] = Quad.BottomLeft;
            }
            if (VertexCount > 0)
            {
                Graphics.RasterizerState = CullMode;
                DrawBatch(Graphics, TexturePath, VertexCount);
            }
        }

        private void DrawBatch(GraphicsDevice Graphics, string TexturePath, int VertexCount)
        {
            Shader.Texture = Content.Load<Texture2D>(TexturePath);
            foreach (EffectPass Pass in Shader.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Graphics.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCount / 3);
            }
        }

        public override void ReleaseResources()
        {
            if (Shader != null)
            {
                Shader.Dispose();
                Shader = null;
                AdditiveBlend.Dispose();
                AdditiveBlend = null;
            }
        }

        public override int Width
        {
            get
            {
                return 64;
            }
        }

        public override int Height
        {
            get
            {
                return 64;
            }
        }

        #region Properties

        [Category("Keyframed Particles")]
        [Description("Scale when previewing or playing the particles on an animation canvas.")]
        public float CanvasScale
        {
            get
            {
                return _CanvasScale;
            }
            set
            {
                _CanvasScale = value;
            }
        }

        [Category("Keyframed Particles")]
        [Description("Distance between the camera and the scene origin on an animation canvas; zero draws the particles without perspective.")]
        [DefaultValue(0f)]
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

        [Category("Keyframed Particles")]
        [Description("Reverse local Z when placing the animation in a 3D world.")]
        public bool MirrorDepth
        {
            get
            {
                return _MirrorDepth;
            }
            set
            {
                _MirrorDepth = value;
            }
        }

        [Category("Keyframed Particles")]
        [Description("Individual moving sprites and their editable keyframes.")]
#if !WINDOWS_UAP
        [Editor("System.ComponentModel.Design.CollectionEditor, System.Windows.Forms.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<ParticleMotion> Motions
        {
            get
            {
                return _ListMotion;
            }
            set
            {
                _ListMotion = value;
            }
        }

        #endregion
    }
}

