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
#if !WINDOWS_UAP
using System.Windows.Forms;
#endif

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class TexturedPlaneTimeline : CoreTimeline
    {
        public enum BlendModes { Alpha, Additive }

        private const string TimelineType = "Textured Plane";
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private ContentManager Content;
        private Texture2D Texture;
        private AlphaTestEffect Effect;
        private BlendState AdditiveBlend;
        private string _TexturePath = "";
        private BlendModes _BlendMode;
        private Vector2 _PlaneSize;
        private Vector2 _PlaneOffset;
        private Vector2 _PositionOffset;
        private Vector4 _TextureBounds;
        private float _Pitch;
        private float _Yaw;
        private float Depth;
        private int SampledFrame = -1;
        private float Opacity;

        public TexturedPlaneTimeline()
            : base(TimelineType, "New Textured Plane", true)
        {
            ArrayVertex = new VertexPositionColorTexture[6];
            _PlaneSize = new Vector2(64, 64);
            _TextureBounds = new Vector4(0, 0, 1, 1);
        }

        private TexturedPlaneTimeline(BinaryReader BR)
            : base(BR, TimelineType, true)
        {
            ArrayVertex = new VertexPositionColorTexture[6];
            _TexturePath = BR.ReadString();
            if (BR.ReadBoolean())
            {
                _BlendMode = BlendModes.Additive;
            }
            _PlaneSize = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _PlaneOffset = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _TextureBounds = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _Pitch = BR.ReadSingle();
            _Yaw = BR.ReadSingle();
            _PositionOffset = new Vector2(BR.ReadSingle(), BR.ReadSingle());

            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new SpatialAnimationKeyFrame(BR));
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            TexturedPlaneTimeline LoadedPlane = new TexturedPlaneTimeline(BR);
            LoadedPlane.Content = Content;
            return LoadedPlane;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TexturePath);
            BW.Write(_BlendMode == BlendModes.Additive);
            BW.Write(_PlaneSize.X);
            BW.Write(_PlaneSize.Y);
            BW.Write(_PlaneOffset.X);
            BW.Write(_PlaneOffset.Y);
            BW.Write(_TextureBounds.X);
            BW.Write(_TextureBounds.Y);
            BW.Write(_TextureBounds.Z);
            BW.Write(_TextureBounds.W);
            BW.Write(_Pitch);
            BW.Write(_Yaw);
            BW.Write(_PositionOffset.X);
            BW.Write(_PositionOffset.Y);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Key in DicAnimationKeyFrame)
            {
                BW.Write(Key.Key);
                Key.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            TexturedPlaneTimeline CopiedPlane = new TexturedPlaneTimeline();
            CopiedPlane.UpdateFrom(this, ActiveLayer);
            CopiedPlane.Content = Content;
            CopiedPlane._TexturePath = _TexturePath;
            CopiedPlane._BlendMode = _BlendMode;
            CopiedPlane._PlaneSize = _PlaneSize;
            CopiedPlane._PlaneOffset = _PlaneOffset;
            CopiedPlane._PositionOffset = _PositionOffset;
            CopiedPlane._TextureBounds = _TextureBounds;
            CopiedPlane._Pitch = _Pitch;
            CopiedPlane._Yaw = _Yaw;
            CopiedPlane.Depth = Depth;
            CopiedPlane.Opacity = Opacity;
            CopiedPlane.SampledFrame = SampledFrame;
            return CopiedPlane;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewTimeline = new List<VisibleTimeline>();
            string ContentRoot = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
            using OpenFileDialog Picker = new OpenFileDialog();
            Picker.Title = "Select a plane texture inside Content";
            Picker.Filter = "Compiled textures (*.xnb)|*.xnb";
            Picker.InitialDirectory = ContentRoot;
            if (Picker.ShowDialog() != DialogResult.OK)
            {
                return ListNewTimeline;
            }

            string RelativePath = Path.GetRelativePath(ContentRoot, Picker.FileName);
            if (RelativePath.StartsWith("..", StringComparison.Ordinal))
            {
                return ListNewTimeline;
            }

            TexturedPlaneTimeline NewPlane = new TexturedPlaneTimeline();
            NewPlane.Content = ActiveAnimation.Content;
            NewPlane.TexturePath = Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
            NewPlane.Name = Path.GetFileNameWithoutExtension(RelativePath);
            NewPlane.SpawnFrame = KeyFrame;
            NewPlane.DeathFrame = KeyFrame + 60;
            NewPlane.DicAnimationKeyFrame.Add(KeyFrame, new SpatialAnimationKeyFrame(new Vector2(MousePosition.X, MousePosition.Y), true, -1));
            NewPlane.UpdateAnimationObject(KeyFrame);
            NewPlane.IsUsed = true;
            ListNewTimeline.Add(NewPlane);
            return ListNewTimeline;
        }
#endif

        public override void CreateKeyFrame(AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            UpdateAnimationObject(KeyFrame);
            GetSurroundingKeyFrames(KeyFrame, out int PreviousFrame, out int NextFrame);
            if (PreviousFrame >= 0)
            {
                DicAnimationKeyFrame[PreviousFrame].NextKeyFrame = KeyFrame;
            }

            SpatialAnimationKeyFrame PlaneKey = new SpatialAnimationKeyFrame(Position, true, NextFrame)
            {
                ScaleFactor = ScaleFactor,
                AngleInRad = Angle,
                Alpha = Alpha,
                DrawingDepth = DrawingDepth,
                Z = Depth
            };
            DicAnimationKeyFrame.Add(KeyFrame, PlaneKey);
            NextEventKeyFrame = KeyFrame;
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            SampledFrame = KeyFrame;
            GetSurroundingKeyFrames(KeyFrame, out int PreviousFrame, out int NextFrame);
            if (DicAnimationKeyFrame.ContainsKey(KeyFrame))
            {
                PreviousFrame = KeyFrame;
            }
            else if (PreviousFrame < 0)
            {
                PreviousFrame = NextFrame;
            }

            if (PreviousFrame < 0)
            {
                return;
            }

            VisibleAnimationObjectKeyFrame PreviousKey = DicAnimationKeyFrame[PreviousFrame];
            VisibleAnimationObjectKeyFrame NextKey = PreviousKey;
            float Progress = 0;
            if (NextFrame > PreviousFrame && DicAnimationKeyFrame[NextFrame].IsProgressive)
            {
                NextKey = DicAnimationKeyFrame[NextFrame];
                Progress = Convert.ToSingle(KeyFrame - PreviousFrame) / (NextFrame - PreviousFrame);
            }

            Position = Vector2.Lerp(PreviousKey.Position, NextKey.Position, Progress);
            ScaleFactor = Vector2.Lerp(PreviousKey.ScaleFactor, NextKey.ScaleFactor, Progress);
            Angle = MathHelper.Lerp(PreviousKey.AngleInRad, NextKey.AngleInRad, Progress);
            Depth = MathHelper.Lerp(PreviousKey.WorldZ, NextKey.WorldZ, Progress);
            DrawingDepth = MathHelper.Lerp(PreviousKey.DrawingDepth, NextKey.DrawingDepth, Progress);
            Opacity = MathHelper.Lerp(PreviousKey.Alpha, NextKey.Alpha, Progress) / 255f;
            Alpha = Convert.ToInt32(Opacity * 255);
        }

        public override void BeginDraw(CustomSpriteBatch Graphics)
        {
        }

        public override void Draw(CustomSpriteBatch Graphics, bool IsInEditMode)
        {
        }

        public override void Draw3D(CustomSpriteBatch Batch, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            GraphicsDevice Graphics = Batch.GraphicsDevice;
            Viewport Viewport = Graphics.Viewport;
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Viewport.Width, Viewport.Height, 0, -10000, 10000);
            DrawPlane(Graphics, GetCanvasTransform() * Transform, Matrix.Identity, Projection);
        }

        public override void DrawWorld(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, float WorldOpacity)
        {
            UpdateAnimationObject(Frame);
            Matrix PlaneWorld = GetPlaneRotation() * Matrix.CreateRotationZ(-Angle) * Matrix.CreateTranslation(Position.X + _PositionOffset.X - Origin.X, Origin.Y - Position.Y - _PositionOffset.Y, Depth) * World;
            DrawPlane(Graphics, PlaneWorld, View, Projection, WorldOpacity);
        }

        private Matrix GetCanvasTransform()
        {
            return GetPlaneRotation() * Matrix.CreateScale(1, -1, 1) * Matrix.CreateRotationZ(Angle) * Matrix.CreateTranslation(Position.X + _PositionOffset.X, Position.Y + _PositionOffset.Y, Depth);
        }

        public override void GetMinMax(out int MinX, out int MinY, out int MaxX, out int MaxY)
        {
            Matrix Transform = GetCanvasTransform();
            Vector2 HalfSize = _PlaneSize / 2;
            Vector2 TopLeft = Vector2.Transform(_PlaneOffset + new Vector2(-HalfSize.X, HalfSize.Y), Transform);
            Vector2 TopRight = Vector2.Transform(_PlaneOffset + HalfSize, Transform);
            Vector2 BottomLeft = Vector2.Transform(_PlaneOffset - HalfSize, Transform);
            Vector2 BottomRight = Vector2.Transform(_PlaneOffset + new Vector2(HalfSize.X, -HalfSize.Y), Transform);
            Vector2 Minimum = Vector2.Min(Vector2.Min(TopLeft, TopRight), Vector2.Min(BottomLeft, BottomRight));
            Vector2 Maximum = Vector2.Max(Vector2.Max(TopLeft, TopRight), Vector2.Max(BottomLeft, BottomRight));
            MinX = Convert.ToInt32(Math.Floor(Minimum.X));
            MinY = Convert.ToInt32(Math.Floor(Minimum.Y));
            MaxX = Convert.ToInt32(Math.Ceiling(Maximum.X));
            MaxY = Convert.ToInt32(Math.Ceiling(Maximum.Y));
        }

        private Matrix GetPlaneRotation()
        {
            return Matrix.CreateScale(ScaleFactor.X, ScaleFactor.Y, 1) * Matrix.CreateFromYawPitchRoll(MathHelper.ToRadians(_Yaw), MathHelper.ToRadians(_Pitch), 0);
        }

        private void DrawPlane(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection, float WorldOpacity = 1)
        {
            if (SampledFrame < SpawnFrame || SampledFrame >= DeathFrame || Opacity <= 0 || string.IsNullOrEmpty(_TexturePath))
            {
                return;
            }

            if (Texture == null || Texture.GraphicsDevice != Graphics)
            {
                ReleaseResources();
                Texture = Content.Load<Texture2D>(_TexturePath);
                Effect = new AlphaTestEffect(Graphics) { VertexColorEnabled = true, AlphaFunction = CompareFunction.Always };
                AdditiveBlend = new BlendState
                {
                    ColorSourceBlend = Blend.One,
                    ColorDestinationBlend = Blend.One,
                    AlphaSourceBlend = Blend.Zero,
                    AlphaDestinationBlend = Blend.One
                };
            }

            Vector2 HalfSize = _PlaneSize / 2;
            float EffectiveOpacity = Opacity * WorldOpacity;
            Color Tint = new Color(EffectiveOpacity, EffectiveOpacity, EffectiveOpacity, EffectiveOpacity);
            VertexPositionColorTexture TopLeft = new VertexPositionColorTexture(new Vector3(_PlaneOffset.X - HalfSize.X, _PlaneOffset.Y + HalfSize.Y, 0), Tint, new Vector2(_TextureBounds.X, _TextureBounds.Y));
            VertexPositionColorTexture TopRight = new VertexPositionColorTexture(new Vector3(_PlaneOffset.X + HalfSize.X, _PlaneOffset.Y + HalfSize.Y, 0), Tint, new Vector2(_TextureBounds.Z, _TextureBounds.Y));
            VertexPositionColorTexture BottomLeft = new VertexPositionColorTexture(new Vector3(_PlaneOffset.X - HalfSize.X, _PlaneOffset.Y - HalfSize.Y, 0), Tint, new Vector2(_TextureBounds.X, _TextureBounds.W));
            VertexPositionColorTexture BottomRight = new VertexPositionColorTexture(new Vector3(_PlaneOffset.X + HalfSize.X, _PlaneOffset.Y - HalfSize.Y, 0), Tint, new Vector2(_TextureBounds.Z, _TextureBounds.W));
            ArrayVertex[0] = BottomLeft;
            ArrayVertex[1] = BottomRight;
            ArrayVertex[2] = TopRight;
            ArrayVertex[3] = TopRight;
            ArrayVertex[4] = TopLeft;
            ArrayVertex[5] = BottomLeft;

            Effect.Texture = Texture;
            Effect.World = World;
            Effect.View = View;
            Effect.Projection = Projection;
            BlendState PreviousBlend = Graphics.BlendState;
            DepthStencilState PreviousDepth = Graphics.DepthStencilState;
            RasterizerState PreviousRasterizer = Graphics.RasterizerState;
            SamplerState PreviousSampler = Graphics.SamplerStates[0];
            Texture PreviousTexture = Graphics.Textures[0];
            try
            {
                Graphics.BlendState = BlendState.AlphaBlend;
                if (_BlendMode == BlendModes.Additive)
                {
                    Graphics.BlendState = AdditiveBlend;
                }
                Graphics.DepthStencilState = DepthStencilState.DepthRead;
                Graphics.RasterizerState = RasterizerState.CullNone;
                Graphics.SamplerStates[0] = SamplerState.LinearWrap;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Graphics.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 2);
                }
            }
            finally
            {
                Graphics.BlendState = PreviousBlend;
                Graphics.DepthStencilState = PreviousDepth;
                Graphics.RasterizerState = PreviousRasterizer;
                Graphics.SamplerStates[0] = PreviousSampler;
                Graphics.Textures[0] = PreviousTexture;
            }
        }

        public override void OnDeathFrame(AnimationClass ActiveAnimation)
        {
            ReleaseResources();
            base.OnDeathFrame(ActiveAnimation);
        }

        public override void ReleaseResources()
        {
            if (Effect != null)
            {
                Effect.Dispose();
                Effect = null;
            }
            Texture = null;
            if (AdditiveBlend != null)
            {
                AdditiveBlend.Dispose();
                AdditiveBlend = null;
            }
        }

        public override int Width
        {
            get
            {
                return Convert.ToInt32(_PlaneSize.X);
            }
        }

        public override int Height
        {
            get
            {
                return Convert.ToInt32(_PlaneSize.Y);
            }
        }

        #region Properties

        [Category("Plane")]
        [Description("Texture asset under Content, without extension.")]
        [DefaultValue("")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                if (_TexturePath != value)
                {
                    ReleaseResources();
                    _TexturePath = value;
                }
            }
        }

        [Category("Plane")]
        [Description("How the texture blends with the pixels behind it.")]
        [DefaultValue(BlendModes.Alpha)]
        public BlendModes BlendMode
        {
            get
            {
                return _BlendMode;
            }
            set
            {
                _BlendMode = value;
            }
        }

        [Category("Plane")]
        [Description("Width and height before keyframe scaling.")]
        public Vector2 PlaneSize
        {
            get
            {
                return _PlaneSize;
            }
            set
            {
                _PlaneSize = value;
            }
        }

        [Category("Plane")]
        [Description("Offset of the plane center from the keyframe position, before rotation.")]
        public Vector2 PlaneOffset
        {
            get
            {
                return _PlaneOffset;
            }
            set
            {
                _PlaneOffset = value;
            }
        }

        [Category("Plane")]
        [Description("Offset from the keyframe position along the animation canvas, independent of plane scale.")]
        public Vector2 PositionOffset
        {
            get
            {
                return _PositionOffset;
            }
            set
            {
                _PositionOffset = value;
            }
        }

        [Category("Plane")]
        [Description("Texture coordinates in left, top, right, bottom order.")]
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

        [Category("Plane")]
        [Description("Rotation around the local X axis in degrees.")]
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

        [Category("Plane")]
        [Description("Rotation around the local Y axis in degrees.")]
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

        #endregion
    }
}
