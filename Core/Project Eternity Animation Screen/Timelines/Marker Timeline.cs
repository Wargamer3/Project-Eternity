using System.IO;
#if !WINDOWS_UAP
using System.Drawing.Design;
using System.Windows.Forms;
#endif
using System;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public class MarkerTimeline : CoreTimeline
    {
        private const string TimelineType = "Marker";

        public Texture2D Sprite;
        public string BitmapName;
        private string _MarkerType;
        public AnimationClass AnimationMarker;//Draw the marker from an AnimationClass.
#if !WINDOWS_UAP
        private string _PreviewImage = string.Empty;
        private Texture2D PreviewArtwork;
#endif

        public MarkerTimeline()
            : base(TimelineType, "New Marker")
        {
            BitmapName = string.Empty;
            _MarkerType = string.Empty;
        }

        public MarkerTimeline(string Name, string BitmapName, Texture2D Sprite)
            : this()
        {
            this.Name = Name;
            this.BitmapName = BitmapName;
            this.Sprite = Sprite;
            _MarkerType = "Enemy Stand";

            Origin = new Point(Width / 2, Height / 2);
        }

        public MarkerTimeline(BinaryReader BR, ContentManager Content)
            : base(BR, TimelineType)
        {
            BitmapName = BR.ReadString();
            _MarkerType = BR.ReadString();

            if (!string.IsNullOrEmpty(BitmapName) && Content != null)
            {
                Sprite = Content.Load<Texture2D>("Animations/Sprites/" + BitmapName);
            }

            Origin = new Point(Width / 2, Height / 2);

            int DicAnimationSpriteKeyFrameCount = BR.ReadInt32();
            for (int E = 0; E < DicAnimationSpriteKeyFrameCount; E++)
            {
                int Key = BR.ReadInt32();

                VisibleAnimationObjectKeyFrame NewAnimatedBitmapKeyFrame = new VisibleAnimationObjectKeyFrame(BR);

                DicAnimationKeyFrame.Add(Key, NewAnimatedBitmapKeyFrame);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new MarkerTimeline(BR, Content);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(BitmapName);
            BW.Write(_MarkerType);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> KeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(KeyFrame.Key);
                KeyFrame.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            MarkerTimeline NewSetMarkerEvent = new MarkerTimeline();

            if (AnimationMarker != null)
            {
                NewSetMarkerEvent.AnimationMarker = AnimationMarker.Copy();
            }


            NewSetMarkerEvent.BitmapName = BitmapName;
            NewSetMarkerEvent._MarkerType = _MarkerType;
            NewSetMarkerEvent.Sprite = Sprite;

            NewSetMarkerEvent.UpdateFrom(this, ActiveLayer);

            return NewSetMarkerEvent;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListReturnValue = new List<VisibleTimeline>();

            MarkerHelper NewSpawner = new MarkerHelper();
            if (NewSpawner.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                MarkerTimeline NewSetMarkerEvent = NewSpawner.MarkerViewer.ActiveMarker;

                NewSetMarkerEvent.Position = new Vector2(535, 170);
                NewSetMarkerEvent.SpawnFrame = KeyFrame;
                NewSetMarkerEvent.DeathFrame = KeyFrame + 10;
                NewSetMarkerEvent.IsUsed = true;//Disable the spawner as we spawn the Marker manually.
                NewSetMarkerEvent.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(new Vector2(NewSpawner.MarkerViewer.ActiveMarker.Position.X, NewSpawner.MarkerViewer.ActiveMarker.Position.Y), true, -1));

                ListReturnValue.Add(NewSetMarkerEvent);
            }

            return ListReturnValue;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            ActiveAnimation.OnMarkerTimelineSpawn(ActiveLayer, this);
        }

        public override void OnDeathFrame(AnimationClass ActiveAnimation)
        {
            ActiveAnimation.OnMarkerTimelineDeath(this);
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            //An Event is being executed.
            if (NextEvent != null)
            {
                UpdateAnimationSprite(KeyFrame);
            }


            VisibleAnimationObjectKeyFrame ActiveKeyFrame;

            if (DicAnimationKeyFrame.TryGetValue(KeyFrame, out ActiveKeyFrame))
            {
                //If that animation has already been used, skip it.
                if (ActiveKeyFrame.IsUsed)
                {
                    return;
                }


                int NextKeyFrame = ActiveKeyFrame.NextKeyFrame;

                OnNewKeyFrameAnimationSprite(ActiveKeyFrame);

                if (DicAnimationKeyFrame.TryGetValue(NextKeyFrame, out ActiveKeyFrame))
                {
                    if (ActiveKeyFrame.IsProgressive)
                    {
                        OnProgressiveNextKeyFrameAnimationSprite(ActiveKeyFrame, KeyFrame, NextKeyFrame);
                    }
                    else
                    {
                        NextEvent = null;
                    }
                }
            }


            if (AnimationMarker != null)
            {
                AnimationMarker.UpdateKeyFrame(AnimationMarker.ActiveKeyFrame);
                AnimationMarker.ActiveKeyFrame++;

                if (AnimationMarker.LoopEnd > 0 && AnimationMarker.ActiveKeyFrame >= AnimationMarker.LoopEnd)
                {
                    AnimationMarker.ActiveKeyFrame = AnimationMarker.LoopStart;
                    AnimationMarker.CurrentQuote = "";
                    AnimationMarker.ListActiveSFX.Clear();

                    for (int L = 0; L < AnimationMarker.ListAnimationLayer.Count; L++)
                    {
                        AnimationMarker.ListAnimationLayer[L].ResetAnimationLayer();
                    }


                    AnimationMarker.UpdateKeyFrame(0);
                    if (AnimationMarker.ActiveKeyFrame > 0)
                    {
                        AnimationMarker.UpdateKeyFrame(AnimationMarker.ActiveKeyFrame);
                    }
                }
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
        }

        private void DrawArtwork(CustomSpriteBatch Graphics, Texture2D Artwork)
        {
            SpriteEffects Flip = SpriteEffects.None;
            if (ScaleFactor.X < 0)
            {
                Flip |= SpriteEffects.FlipHorizontally;
            }
            if (ScaleFactor.Y < 0)
            {
                Flip |= SpriteEffects.FlipVertically;
            }
            Graphics.Draw(Artwork, Position, null, Color.White * (Alpha / 255f), Angle, new Vector2(Artwork.Width / 2f, Artwork.Height / 2f),
                new Vector2(Math.Abs(ScaleFactor.X), Math.Abs(ScaleFactor.Y)), Flip, DrawingDepth);
        }

#if !WINDOWS_UAP
        internal bool DrawPreviewArtwork(CustomSpriteBatch Graphics, ContentManager Content)
        {
            if (string.IsNullOrEmpty(_PreviewImage))
            {
                return false;
            }
            if (PreviewArtwork == null)
            {
                PreviewArtwork = Content.Load<Texture2D>(_PreviewImage);
            }

            DrawArtwork(Graphics, PreviewArtwork);
            return true;
        }

        public override void ReleaseResources()
        {
            PreviewArtwork = null;
        }

        public sealed class PreviewImagePicker : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext Context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext Context, IServiceProvider Provider, object Value)
            {
                using OpenFileDialog Picker = new OpenFileDialog();
                Picker.Title = "Choose temporary marker artwork";
                string ContentRoot = Path.GetFullPath(ContentPaths.GetReadPath("Content"));
                Picker.Filter = "Compiled textures (*.xnb)|*.xnb";
                Picker.InitialDirectory = ContentRoot;
                if (Picker.ShowDialog() == DialogResult.OK)
                {
                    string RelativePath = Path.GetRelativePath(ContentRoot, Picker.FileName);
                    if (!RelativePath.StartsWith("..", StringComparison.Ordinal))
                    {
                        return Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
                    }
                }
                return Value;
            }
        }
#endif

        #region Properties

#if !WINDOWS_UAP
        [Category("Preview")]
        [DisplayName("Preview Image")]
        [Description("Temporary art for this marker in the Animation Editor. It is never saved.")]
        [DefaultValue("")]
        [Editor(typeof(PreviewImagePicker), typeof(UITypeEditor))]
        public string PreviewImage
        {
            get
            {
                return _PreviewImage;
            }
            set
            {
                ReleaseResources();
                _PreviewImage = value;
            }
        }
#endif

#if !WINDOWS_UAP
        [Editor(typeof(MarkerSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute("Spawner Attributes"),
        DescriptionAttribute(".")]
        public MarkerTimeline PlaceHolder
        {
            get
            {
                return this;
            }
            set
            {
                Sprite = value.Sprite;
                BitmapName = value.BitmapName;
            }
        }

        [CategoryAttribute("Animated Bitmap Attributes"),
        DescriptionAttribute(".")]
        public string MarkerType
        {
            get
            {
                return _MarkerType;
            }

            set
            {
                _MarkerType = value;
            }
        }

        public override int Width
        {
            get
            {
                if (Sprite == null)
                {
                    return 32;
                }
                else
                {
                    return Sprite.Width;
                }
            }
        }

        public override int Height
        {
            get
            {
                if (Sprite == null)
                {
                    return 32;
                }
                else
                {
                    return Sprite.Height;
                }
            }
        }

        #endregion
    }
}
