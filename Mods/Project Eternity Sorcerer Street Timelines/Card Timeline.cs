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
using ProjectEternity.GameScreens.AnimationScreen;
#if !WINDOWS_UAP
using System.Windows.Forms;
#endif

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A card standing in 3D with a front and a back. Each face shows its preview artwork, or one of the battle's own cards while a battle plays it.</summary>
    public class SorcererStreetCardTimeline : VisibleTimeline
    {
        public enum ArtworkSources { Preview, CreatureCard, PresentedItem }

        private const string TimelineType = "Sorcerer Street Card";
        private AnimationScreen Owner;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly Vector3[] ArrayCornerOffset;
        private AnimationClass Animation;
        private AlphaTestEffect Material;
        private Texture2D PreviewTexture;
        private Texture2D BackPreviewTexture;
        // The battle's own cards for this playback, shown in place of the preview artwork. Never saved.
        private Texture2D FrontArtwork;
        private Texture2D BackArtwork;
        private Quaternion Orientation = Quaternion.Identity;
        private float Depth;
        private float DepthScale = 1;
        private float Opacity;
        private int SampledFrame = -1;
        private string _PreviewTexturePath = "";
        private string _BackPreviewTexturePath = "";
        private bool _ShowBothFaces;
        private float _CameraDistance = 125;
        private float _FieldOfView = MathHelper.PiOver4;
        private Vector2 _Size;
        private Vector4 _TextureBounds;
        private ArtworkSources _FrontArtworkSource;
        private ArtworkSources _BackArtworkSource;

        public SorcererStreetCardTimeline()
            : base(TimelineType, "New Card", true)
        {
            ArrayVertex = new VertexPositionColorTexture[6];
            ArrayCornerOffset = new Vector3[8];
            _Size = new Vector2(40, 50);
            _TextureBounds = new Vector4(0, 0, 1, 1);
        }

        public SorcererStreetCardTimeline(AnimationScreen Owner, ContentManager Content)
            : this()
        {
            this.Owner = Owner;
        }

        private SorcererStreetCardTimeline(BinaryReader BR)
            : base(BR, TimelineType, true)
        {
            ArrayVertex = new VertexPositionColorTexture[6];
            ArrayCornerOffset = new Vector3[8];
            _PreviewTexturePath = BR.ReadString();
            _BackPreviewTexturePath = BR.ReadString();
            _ShowBothFaces = BR.ReadBoolean();
            _CameraDistance = BR.ReadSingle();
            _FieldOfView = BR.ReadSingle();
            _Size = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _TextureBounds = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());

            for (int C = 0; C < ArrayCornerOffset.Length; C++)
            {
                ArrayCornerOffset[C] = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            }
            int KeyCount = BR.ReadInt32();
            for (int K = 0; K < KeyCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new SorcererStreetCardKeyFrame(BR));
            }

            _FrontArtworkSource = (ArtworkSources)BR.ReadByte();
            _BackArtworkSource = (ArtworkSources)BR.ReadByte();
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetCardTimeline LoadedCard = new SorcererStreetCardTimeline(BR);
            LoadedCard.Owner = Owner;
            return LoadedCard;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_PreviewTexturePath);
            BW.Write(_BackPreviewTexturePath);
            BW.Write(_ShowBothFaces);
            BW.Write(_CameraDistance);
            BW.Write(_FieldOfView);
            BW.Write(_Size.X);
            BW.Write(_Size.Y);
            BW.Write(_TextureBounds.X);
            BW.Write(_TextureBounds.Y);
            BW.Write(_TextureBounds.Z);
            BW.Write(_TextureBounds.W);
            foreach (Vector3 CornerOffset in ArrayCornerOffset)
            {
                BW.Write(CornerOffset.X);
                BW.Write(CornerOffset.Y);
                BW.Write(CornerOffset.Z);
            }
            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Key in DicAnimationKeyFrame)
            {
                BW.Write(Key.Key);
                Key.Value.Save(BW);
            }

            BW.Write((byte)_FrontArtworkSource);
            BW.Write((byte)_BackArtworkSource);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetCardTimeline CopiedPlane = new SorcererStreetCardTimeline();

            CopiedPlane.UpdateFrom(this, ActiveLayer);
            CopiedPlane.Owner = Owner;
            CopiedPlane.Animation = Animation;
            CopiedPlane._PreviewTexturePath = _PreviewTexturePath;
            CopiedPlane._BackPreviewTexturePath = _BackPreviewTexturePath;
            CopiedPlane._ShowBothFaces = _ShowBothFaces;
            CopiedPlane._CameraDistance = _CameraDistance;
            CopiedPlane._FieldOfView = _FieldOfView;
            CopiedPlane._Size = _Size;
            Array.Copy(ArrayCornerOffset, CopiedPlane.ArrayCornerOffset, ArrayCornerOffset.Length);
            CopiedPlane._TextureBounds = _TextureBounds;
            CopiedPlane._FrontArtworkSource = _FrontArtworkSource;
            CopiedPlane._BackArtworkSource = _BackArtworkSource;

            return CopiedPlane;
        }

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            Animation = ActiveAnimation;
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);

            // Without an owner the card is open in the editor and keeps its preview artwork.
            if (Owner != null)
            {
                FrontArtwork = GetBattleCardArtwork(_FrontArtworkSource);
                BackArtwork = GetBattleCardArtwork(_BackArtworkSource);
            }
        }

        // Null keeps the preview artwork on that face.
        private Texture2D GetBattleCardArtwork(ArtworkSources ArtworkSource)
        {
            switch (ArtworkSource)
            {
                case ArtworkSources.CreatureCard:
                    return Owner.AnimatedCreature.Creature.sprCard;

                case ArtworkSources.PresentedItem:
                    if (Owner.AnimationItem != null)
                    {
                        return Owner.AnimationItem.ItemSprite;
                    }

                    return null;

                default:
                    return null;
            }
        }

#if !WINDOWS_UAP
        public override void OnAnimationEditorLoad(AnimationClass ActiveAnimation)
        {
            Animation = ActiveAnimation;
        }

        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListTrack = new List<VisibleTimeline>();
            SorcererStreetCardTimeline Plane = new SorcererStreetCardTimeline();
            Plane.Owner = Owner;
            if (Plane.PickEditorPreviewArtwork(ActiveAnimation, KeyFrame, MousePosition))
            {
                ListTrack.Add(Plane);
            }

            return ListTrack;
        }

        /// <summary>Asks for the preview artwork and places this new card in the editor. False when the dialog is cancelled or the file is outside Content.</summary>
        private bool PickEditorPreviewArtwork(AnimationClass ActiveAnimation, int KeyFrame, System.Drawing.Point MousePosition)
        {
            string ContentRoot = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
            using OpenFileDialog Picker = new OpenFileDialog();
            Picker.Title = "Select front preview artwork inside Content";
            Picker.Filter = "PNG textures (*.png)|*.png";
            Picker.InitialDirectory = ContentRoot;
            if (Picker.ShowDialog() != DialogResult.OK)
            {
                return false;
            }

            string TexturePath = Path.GetRelativePath(ContentRoot, Picker.FileName);
            if (TexturePath.StartsWith("..", StringComparison.Ordinal))
            {
                return false;
            }

            Animation = ActiveAnimation;
            PreviewTexturePath = TexturePath.Replace('\\', '/');
            Name = Path.GetFileNameWithoutExtension(TexturePath);
            SpawnFrame = KeyFrame;
            DeathFrame = KeyFrame + 60;
            IsUsed = true;
            Vector2 NewPosition = new Vector2(MousePosition.X - ActiveAnimation.ScreenWidth / 2f, MousePosition.Y - ActiveAnimation.ScreenHeight / 2f);
            DicAnimationKeyFrame.Add(KeyFrame, new SorcererStreetCardKeyFrame(NewPosition, true, -1, Quaternion.Identity));
            UpdateAnimationObject(KeyFrame);
            return true;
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
            SorcererStreetCardKeyFrame PlaneKey = new SorcererStreetCardKeyFrame(Position, true, NextFrame, Orientation);
            PlaneKey.ScaleFactor = ScaleFactor;
            PlaneKey.Z = Depth;
            PlaneKey.DepthScale = DepthScale;
            PlaneKey.AngleInRad = Angle;
            PlaneKey.Alpha = Alpha;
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
            Orientation = Quaternion.Slerp(PreviousKey.Orientation3D, NextKey.Orientation3D, Progress);
            Depth = MathHelper.Lerp(PreviousKey.WorldZ, NextKey.WorldZ, Progress);
            DepthScale = MathHelper.Lerp(PreviousKey.WorldDepthScale, NextKey.WorldDepthScale, Progress);
            Angle = MathHelper.Lerp(PreviousKey.AngleInRad, NextKey.AngleInRad, Progress);
            Opacity = MathHelper.Lerp(PreviousKey.Alpha, NextKey.Alpha, Progress) / 255f;
            Alpha = Convert.ToInt32(Opacity * 255);
        }

        public override void BeginDraw(CustomSpriteBatch Batch)
        {
        }

        public override void Draw(CustomSpriteBatch Batch, bool IsInEditMode)
        {
        }

        private Matrix GetPlaneWorld()
        {
            return Matrix.CreateScale(ScaleFactor.X, ScaleFactor.Y, DepthScale) * Matrix.CreateFromQuaternion(Orientation)
                * Matrix.CreateRotationZ(Angle) * Matrix.CreateTranslation(Position.X, -Position.Y, Depth);
        }

        private Matrix GetPlaneView()
        {
            return Matrix.CreateLookAt(new Vector3(0, 0, _CameraDistance), Vector3.Zero, Vector3.Up);
        }

        private Matrix GetPlanePerspective()
        {
            return Matrix.CreatePerspectiveFieldOfView(_FieldOfView, Animation.ScreenWidth / Convert.ToSingle(Animation.ScreenHeight), 1, 12000);
        }

        public override void Draw3D(CustomSpriteBatch Batch, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            if (SampledFrame < SpawnFrame || SampledFrame >= DeathFrame || Opacity <= 0)
            {
                return;
            }
            GraphicsDevice Graphics = Batch.GraphicsDevice;
            Vector2 Center = new Vector2(Animation.ScreenWidth / 2f, Animation.ScreenHeight / 2f);
            Matrix Orthographic = Matrix.CreateOrthographicOffCenter(0, Graphics.Viewport.Width, Graphics.Viewport.Height, 0, -10000, 10000);
            Matrix Canvas = Matrix.CreateScale(Center.X, -Center.Y, 1) * Matrix.CreateTranslation(Center.X, Center.Y, 0) * Transform;
            DrawPlane(Graphics, GetPlaneWorld(), GetPlaneView(), GetPlanePerspective() * Canvas * Orthographic);
        }

        public override void GetMinMax(out int MinX, out int MinY, out int MaxX, out int MaxY)
        {
            Vector2 Center = new Vector2(Animation.ScreenWidth / 2f, Animation.ScreenHeight / 2f);
            Matrix Projection = GetPlaneWorld() * GetPlaneView() * GetPlanePerspective();
            Vector2 HalfSize = _Size / 2;
            Vector2 Minimum = Position + Center;
            Vector2 Maximum = Position + Center;
            bool ProjectedCorner = false;
            for (int C = 0; C < 4; C++)
            {
                float X = HalfSize.X * (C % 2 * 2 - 1);
                float Y = HalfSize.Y * (C / 2 * 2 - 1);
                Vector4 Corner = Vector4.Transform(new Vector3(X, Y, 0), Projection);
                if (Corner.W <= 0)
                {
                    continue;
                }
                Vector2 Position2D = new Vector2(Corner.X, -Corner.Y) * Center / Corner.W + Center;
                if (ProjectedCorner)
                {
                    Minimum = Vector2.Min(Minimum, Position2D);
                    Maximum = Vector2.Max(Maximum, Position2D);
                }
                else
                {
                    Minimum = Maximum = Position2D;
                    ProjectedCorner = true;
                }
            }
            MinX = Convert.ToInt32(Math.Floor(Minimum.X));
            MinY = Convert.ToInt32(Math.Floor(Minimum.Y));
            MaxX = Convert.ToInt32(Math.Ceiling(Maximum.X));
            MaxY = Convert.ToInt32(Math.Ceiling(Maximum.Y));
        }

        private void DrawPlane(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection)
        {
            if (Material == null || Material.GraphicsDevice != Graphics)
            {
                ReleaseResources();
                Material = new AlphaTestEffect(Graphics) { VertexColorEnabled = true, ReferenceAlpha = 255 };
            }
            bool HasSeparateBackPreview = !string.IsNullOrEmpty(_BackPreviewTexturePath) && _BackPreviewTexturePath != _PreviewTexturePath;
            if (PreviewTexture == null && (FrontArtwork == null || (BackArtwork == null && !HasSeparateBackPreview)))
            {
                PreviewTexture = LoadPreview(Graphics, _PreviewTexturePath);
            }
            if (BackPreviewTexture == null && BackArtwork == null && HasSeparateBackPreview)
            {
                BackPreviewTexture = LoadPreview(Graphics, _BackPreviewTexturePath);
            }

            Texture2D Front = FrontArtwork;
            if (Front == null)
            {
                Front = PreviewTexture;
            }
            Texture2D Back = BackArtwork;
            if (Back == null)
            {
                Back = PreviewTexture;
                if (HasSeparateBackPreview)
                {
                    Back = BackPreviewTexture;
                }
            }
            BlendState PreviousBlend = Graphics.BlendState;
            DepthStencilState PreviousDepth = Graphics.DepthStencilState;
            RasterizerState PreviousRasterizer = Graphics.RasterizerState;
            SamplerState PreviousSampler = Graphics.SamplerStates[0];
            Texture PreviousTexture = Graphics.Textures[0];
            Material.World = Matrix.Identity;
            Material.View = View;
            Material.Projection = Projection;
            try
            {
                Graphics.BlendState = BlendState.AlphaBlend;
                Graphics.SamplerStates[0] = SamplerState.LinearWrap;
                Graphics.RasterizerState = RasterizerState.CullClockwise;
                if (_ShowBothFaces)
                {
                    Graphics.RasterizerState = RasterizerState.CullNone;
                }
                Graphics.DepthStencilState = DepthStencilState.Default;
                Material.AlphaFunction = CompareFunction.Equal;
                DrawFace(Graphics, Front, World, 0, 1);
                DrawFace(Graphics, Back, World, 4, -1);
                Graphics.DepthStencilState = DepthStencilState.DepthRead;
                Material.AlphaFunction = CompareFunction.Less;
                DrawFace(Graphics, Front, World, 0, 1);
                DrawFace(Graphics, Back, World, 4, -1);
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

        private static Texture2D LoadPreview(GraphicsDevice Graphics, string TexturePath)
        {
            using FileStream Image = File.OpenRead(ContentPaths.GetReadPath(Path.Combine("Content", TexturePath)));
            return Texture2D.FromStream(Graphics, Image, DefaultColorProcessors.PremultiplyAlpha);
        }

        private void DrawFace(GraphicsDevice Graphics, Texture2D Artwork, Matrix World, int FirstCorner, float HorizontalSign)
        {
            Vector2 HalfSize = _Size / 2;
            Color Tint = new Color(Opacity, Opacity, Opacity, Opacity);
            float Left = -HalfSize.X * HorizontalSign;
            float Right = HalfSize.X * HorizontalSign;
            VertexPositionColorTexture BottomLeft = new VertexPositionColorTexture(Vector3.Transform(new Vector3(Left, -HalfSize.Y, 0) + ArrayCornerOffset[FirstCorner + 0], World), Tint, new Vector2(_TextureBounds.X, _TextureBounds.W));
            VertexPositionColorTexture BottomRight = new VertexPositionColorTexture(Vector3.Transform(new Vector3(Right, -HalfSize.Y, 0) + ArrayCornerOffset[FirstCorner + 1], World), Tint, new Vector2(_TextureBounds.Z, _TextureBounds.W));
            VertexPositionColorTexture TopRight = new VertexPositionColorTexture(Vector3.Transform(new Vector3(Right, HalfSize.Y, 0) + ArrayCornerOffset[FirstCorner + 2], World), Tint, new Vector2(_TextureBounds.Z, _TextureBounds.Y));
            VertexPositionColorTexture TopLeft = new VertexPositionColorTexture(Vector3.Transform(new Vector3(Left, HalfSize.Y, 0) + ArrayCornerOffset[FirstCorner + 3], World), Tint, new Vector2(_TextureBounds.X, _TextureBounds.Y));
            ArrayVertex[0] = BottomLeft;
            ArrayVertex[1] = BottomRight;
            ArrayVertex[2] = TopRight;
            ArrayVertex[3] = TopRight;
            ArrayVertex[4] = TopLeft;
            ArrayVertex[5] = BottomLeft;
            Material.Texture = Artwork;
            foreach (EffectPass Pass in Material.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Graphics.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, 2);
            }
        }

        public override void OnDeathFrame(AnimationClass ActiveAnimation)
        {
            ReleaseResources();
            base.OnDeathFrame(ActiveAnimation);
        }

        public override void ReleaseResources()
        {
            if (Material != null)
            {
                Material.Dispose();
                Material = null;
            }
            if (PreviewTexture != null)
            {
                PreviewTexture.Dispose();
                PreviewTexture = null;
            }
            if (BackPreviewTexture != null)
            {
                BackPreviewTexture.Dispose();
                BackPreviewTexture = null;
            }
        }

        public override int Width
        {
            get
            {
                return Convert.ToInt32(_Size.X);
            }
        }

        public override int Height
        {
            get
            {
                return Convert.ToInt32(_Size.Y);
            }
        }

        #region Properties
        [Category("Battle Cards")]
        [Description("What the front face shows during a battle: the preview artwork, the animated creature's card or the item presented by the animation.")]
        [DefaultValue(ArtworkSources.Preview)]
        public ArtworkSources FrontArtworkSource
        {
            get
            {
                return _FrontArtworkSource;
            }
            set
            {
                _FrontArtworkSource = value;
            }
        }

        [Category("Battle Cards")]
        [Description("What the back face shows during a battle: the preview artwork, the animated creature's card or the item presented by the animation.")]
        [DefaultValue(ArtworkSources.Preview)]
        public ArtworkSources BackArtworkSource
        {
            get
            {
                return _BackArtworkSource;
            }
            set
            {
                _BackArtworkSource = value;
            }
        }

        [Category("Card")]
        [Description("PNG artwork under Content shown in the editor and on any face set to Preview.")]
        [DefaultValue("")]
        public string PreviewTexturePath
        {
            get
            {
                return _PreviewTexturePath;
            }
            set
            {
                ReleaseResources();
                _PreviewTexturePath = value;
            }
        }

        [Category("Card")]
        [Description("Optional PNG for the back. An empty path uses the front preview artwork.")]
        [DefaultValue("")]
        public string BackPreviewTexturePath
        {
            get
            {
                return _BackPreviewTexturePath;
            }
            set
            {
                ReleaseResources();
                _BackPreviewTexturePath = value;
            }
        }

        [Category("Card")]
        [Description("Draw both artwork surfaces in order, even when they face away from the camera.")]
        [DefaultValue(false)]
        public bool ShowBothFaces
        {
            get
            {
                return _ShowBothFaces;
            }
            set
            {
                _ShowBothFaces = value;
            }
        }

        [Category("Card")]
        [Description("Distance from the perspective camera to the plane origin.")]
        [DefaultValue(125f)]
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

        [Category("Card")]
        [Description("Vertical field of view of the preview camera in radians.")]
        [DefaultValue(MathHelper.PiOver4)]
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

        [Category("Card")]
        [Description("Width and height before keyframe scaling.")]
        public Vector2 Size
        {
            get
            {
                return _Size;
            }
            set
            {
                _Size = value;
            }
        }

        [Category("Card")]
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

        #endregion
    }
}

