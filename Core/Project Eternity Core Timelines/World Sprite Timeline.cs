using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
#if !WINDOWS_UAP
using System.Windows.Forms;
using ProjectEternity.Core;
#endif

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public abstract class WorldSpriteTimeline : CoreTimeline
    {
        private readonly WorldSpriteBatch SpriteBatch;
        private Texture2D Sprite;
        private string SpritePath;
        private int SampledFrame;
        private float Z;

        protected WorldSpriteTimeline(string TimelineType, string Name)
            : base(TimelineType, Name)
        {
            SpriteBatch = new WorldSpriteBatch();
        }

        protected WorldSpriteTimeline(BinaryReader BR, ContentManager Content, string TimelineType)
            : base(BR, TimelineType)
        {
            SpriteBatch = new WorldSpriteBatch();

            SpritePath = BR.ReadString();
            Sprite = Content.Load<Texture2D>(SpritePath);
            Origin = new Point(Width / 2, Height / 2);
            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; K++)
            {
                int Frame = BR.ReadInt32();
                DicAnimationKeyFrame.Add(Frame, new SpatialAnimationKeyFrame(BR));
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(SpritePath);
            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> KeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(KeyFrame.Key);
                KeyFrame.Value.Save(BW);
            }
        }

        protected void CopyWorldSprite(WorldSpriteTimeline Source, AnimationClass.AnimationLayer ActiveLayer)
        {
            UpdateFrom(Source, ActiveLayer);
            SpritePath = Source.SpritePath;
            Sprite = Source.Sprite;
            SampledFrame = Source.SampledFrame;
            Z = Source.Z;
        }

#if !WINDOWS_UAP
        protected List<VisibleTimeline> CreateWorldSprite(WorldSpriteTimeline NewTrack, AnimationClass Animation, int Frame, System.Drawing.Point MousePosition, int Duration)
        {
            List<VisibleTimeline> ListNewTimeline = new List<VisibleTimeline>();
            string ContentRoot = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
            using OpenFileDialog Picker = new OpenFileDialog();
            Picker.Title = "Select a world sprite";
            Picker.Filter = "Compiled textures (*.xnb)|*.xnb";
            Picker.InitialDirectory = Path.Combine(ContentRoot, "Animations", "Sprites");
            if (Picker.ShowDialog() != DialogResult.OK)
            {
                return ListNewTimeline;
            }

            string TexturePath = Path.GetRelativePath(ContentRoot, Picker.FileName);
            if (TexturePath.StartsWith("..", StringComparison.Ordinal))
            {
                return ListNewTimeline;
            }

            NewTrack.SpritePath = Path.ChangeExtension(TexturePath, null).Replace('\\', '/');
            NewTrack.Sprite = Animation.Content.Load<Texture2D>(NewTrack.SpritePath);
            NewTrack.Origin = new Point(NewTrack.Width / 2, NewTrack.Height / 2);
            NewTrack.Name = Path.GetFileNameWithoutExtension(Picker.FileName);
            NewTrack.SpawnFrame = Frame;
            NewTrack.DeathFrame = Frame + Duration;
            NewTrack.Add(Frame, new SpatialAnimationKeyFrame(new Vector2(MousePosition.X, MousePosition.Y), true, -1));
            NewTrack.UpdateAnimationObject(Frame);
            NewTrack.IsUsed = true;
            ListNewTimeline.Add(NewTrack);
            return ListNewTimeline;
        }
#endif

        public override void UpdateAnimationObject(int KeyFrame)
        {
            SampledFrame = KeyFrame;
            if (DicAnimationKeyFrame.Count == 0)
            {
                return;
            }

            GetKeysAtFrame(KeyFrame, out VisibleAnimationObjectKeyFrame PreviousKey, out VisibleAnimationObjectKeyFrame NextKey, out float Progress);
            Position = Vector2.Lerp(PreviousKey.Position, NextKey.Position, Progress);
            ScaleFactor = Vector2.Lerp(PreviousKey.ScaleFactor, NextKey.ScaleFactor, Progress);
            Alpha = Convert.ToInt32(MathHelper.Lerp(PreviousKey.Alpha, NextKey.Alpha, Progress));
            Angle = MathHelper.Lerp(PreviousKey.AngleInRad, NextKey.AngleInRad, Progress);
            Z = MathHelper.Lerp(PreviousKey.WorldZ, NextKey.WorldZ, Progress);
        }

        private void GetKeysAtFrame(double KeyFrame, out VisibleAnimationObjectKeyFrame PreviousKey, out VisibleAnimationObjectKeyFrame NextKey, out float Progress)
        {
            int PreviousFrame = int.MinValue;
            int NextFrame = int.MaxValue;
            PreviousKey = null;
            NextKey = null;
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Key in DicAnimationKeyFrame)
            {
                if (Key.Key <= KeyFrame && Key.Key > PreviousFrame)
                {
                    PreviousFrame = Key.Key;
                    PreviousKey = Key.Value;
                }
                else if (Key.Key > KeyFrame && Key.Key < NextFrame)
                {
                    NextFrame = Key.Key;
                    NextKey = Key.Value;
                }
            }

            if (PreviousKey == null)
            {
                PreviousKey = NextKey;
            }

            if (NextKey == null || !NextKey.IsProgressive)
            {
                NextKey = PreviousKey;
            }

            Progress = 0;
            if (PreviousKey != NextKey)
            {
                Progress = Convert.ToSingle((KeyFrame - PreviousFrame) / (NextFrame - PreviousFrame));
            }
        }

        public override void CreateKeyFrame(AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            UpdateAnimationObject(KeyFrame);
            GetSurroundingKeyFrames(KeyFrame, out int PreviousFrame, out int NextFrame);
            if (PreviousFrame >= 0)
            {
                DicAnimationKeyFrame[PreviousFrame].NextKeyFrame = KeyFrame;
            }

            SpatialAnimationKeyFrame NewKeyFrame = new SpatialAnimationKeyFrame(Position, true, NextFrame)
            {
                ScaleFactor = ScaleFactor,
                Alpha = Alpha,
                AngleInRad = Angle,
                Z = Z
            };
            DicAnimationKeyFrame.Add(KeyFrame, NewKeyFrame);
            NextEventKeyFrame = KeyFrame;
        }

        public override void OnUpdatePosition(Vector2 Translation)
        {
            Position += Translation;
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
        }

        public override void Draw3D(CustomSpriteBatch g, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            GraphicsDevice Graphics = g.GraphicsDevice;
            Viewport Viewport = Graphics.Viewport;
            Matrix FlipY = Matrix.CreateScale(1, -1, 1);
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Viewport.Width, -Viewport.Height, 0, -10000, 10000);
            DrawSprites(Graphics, Vector2.Zero, FlipY * Transform * FlipY, Matrix.Identity, Projection);
        }

        public override void DrawWorld(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, int Frame, SceneLighting Lighting, float WorldOpacity)
        {
            UpdateAnimationObject(Frame);
            DrawSprites(Graphics, Origin, World, View, Projection, WorldOpacity);
        }

        private void DrawSprites(GraphicsDevice Graphics, Vector2 Origin, Matrix World, Matrix View, Matrix Projection, float WorldOpacity = 1)
        {
            if (DicAnimationKeyFrame.Count == 0)
            {
                return;
            }

            SpriteBatch.Begin(Sprite, World, View, ScaleFactor, Angle, Alpha, WorldOpacity);
            AddSprites(SpriteBatch, Origin, SampledFrame);
            SpriteBatch.Draw(Graphics, Sprite, View, Projection);
        }

        protected Vector3 GetPositionFromOrigin(Vector2 Origin)
        {
            return new Vector3(Position.X - Origin.X, Origin.Y - Position.Y, Z);
        }

        protected Vector3 GetPositionFromOrigin(Vector2 Origin, double Frame)
        {
            GetKeysAtFrame(Frame, out VisibleAnimationObjectKeyFrame PreviousKey, out VisibleAnimationObjectKeyFrame NextKey, out float Progress);
            Vector2 FramePosition = Vector2.Lerp(PreviousKey.Position, NextKey.Position, Progress);
            return new Vector3(FramePosition.X - Origin.X, Origin.Y - FramePosition.Y, MathHelper.Lerp(PreviousKey.WorldZ, NextKey.WorldZ, Progress));
        }

        private protected abstract void AddSprites(WorldSpriteBatch SpriteBatch, Vector2 Origin, int Frame);

        public override void ReleaseResources()
        {
            SpriteBatch.Dispose();
        }

        public override int Width
        {
            get
            {
                return Sprite.Width;
            }
        }

        public override int Height
        {
            get
            {
                return Sprite.Height;
            }
        }
    }
}
