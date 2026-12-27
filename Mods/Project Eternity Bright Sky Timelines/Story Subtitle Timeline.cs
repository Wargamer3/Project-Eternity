using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What is said in the scenes of Dark Cloud 2 (StoryEventMessage's subtitle) as the dialogue box of a scene: the letters alone at the bottom of the screen,
    /// written at the game's pace, with the button once the line is spoken when the dialogue waits for it. The game's other windows are the letters alone in the
    /// middle, the balloon of a talk, the plain window and the one of its notices. The animation is 640 by 480.
    /// </summary>
    public class StorySubtitleTimeline : VisibleTimeline
    {
        public enum Windows { Subtitle, Letters, Balloon, Box, Notice }

        /// <summary>
        /// _SET_MES_POS, in its order.
        /// </summary>
        public enum Places { Automatic, TopLeft, TopCenter, TopRight, MiddleLeft, Center, MiddleRight, BottomLeft, BottomCenter, BottomRight }

        private const string TimelineType = "Bright Sky 2 Subtitle";
        private const string TimelineName = "Subtitle";
        private const string SampleText = "The words of a dialogue,\non two lines.";
        private const int AnimationWidth = 640;
        private const int AnimationHeight = 480;

        /// <summary>
        /// The picture of the words is drawn this much larger than the animation, to stay sharp on a large screen.
        /// </summary>
        private const int PictureScale = 2;

        /// <summary>
        /// The frames of a scene in a tick of the game.
        /// </summary>
        private const int FramesPerTick = 2;
        private const float WholePageLetters = 10000f;
        private const float DefaultSpeakerHeight = 17f;
        private const int PlainWindowMode = 4;

        private readonly CinematicPlayback Owner;
        private readonly ContentManager Content;
        private Windows _Window;
        private Places _Place;
        private float _SpeakerHeight;
        private StoryEventMessage Message;
        private CustomSpriteBatch WordBatch;
        private RenderTarget2D WordPicture;

        /// <summary>
        /// The words on screen and the frames they have been there.
        /// </summary>
        private string ShownText;
        private int ShownFrames;

        /// <summary>
        /// The animation goes over its first frame as it loads, before the scene has a dialogue; it starts again each time a dialogue shows it.
        /// </summary>
        private bool IsPlayed;

        public StorySubtitleTimeline()
            : base(TimelineType, TimelineName)
        {
            Owner = null;
            Content = null;
            _Window = Windows.Subtitle;
            _Place = Places.Automatic;
            _SpeakerHeight = DefaultSpeakerHeight;
            ShownText = string.Empty;
            IsPlayed = false;
        }

        public StorySubtitleTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private StorySubtitleTimeline(CinematicPlayback Owner, ContentManager Content)
            : this(Owner)
        {
            this.Content = Content;
        }

        private StorySubtitleTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
            : base(BR, TimelineType)
        {
            this.Owner = Owner;
            this.Content = Content;
            ShownText = string.Empty;
            IsPlayed = false;
            _Window = (Windows)BR.ReadByte();
            _Place = (Places)BR.ReadByte();
            _SpeakerHeight = BR.ReadSingle();
            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; ++K)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        public override int Width
        {
            get
            {
                return AnimationWidth;
            }
        }

        public override int Height
        {
            get
            {
                return AnimationHeight;
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Window);
            BW.Write((byte)_Place);
            BW.Write(_SpeakerHeight);
            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> ActiveKeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(ActiveKeyFrame.Key);
                ActiveKeyFrame.Value.Save(BW);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new StorySubtitleTimeline(BR, Owner, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            StorySubtitleTimeline NewSubtitle = new StorySubtitleTimeline(Owner, Content);
            NewSubtitle._Window = _Window;
            NewSubtitle._Place = _Place;
            NewSubtitle._SpeakerHeight = _SpeakerHeight;
            NewSubtitle.UpdateFrom(this, ActiveLayer);
            return NewSubtitle;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame,
            System.Drawing.Point MousePosition)
        {
            StorySubtitleTimeline NewSubtitle = new StorySubtitleTimeline(null, ActiveAnimation.Content);
            NewSubtitle.SpawnFrame = KeyFrame;
            NewSubtitle.DeathFrame = Math.Max(KeyFrame + 1, ActiveAnimation.LoopEnd);
            NewSubtitle.IsUsed = true;
            NewSubtitle.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            return new List<VisibleTimeline> { NewSubtitle };
        }
#endif

        /// <summary>
        /// One frame of the box: new words open the line, then they are written. When the player asks for all of them at once the scene has them first.
        /// </summary>
        public override void UpdateAnimationObject(int KeyFrame)
        {
            if (Owner == null)
            {
                return;
            }

            if (!IsPlayed)
            {
                IsPlayed = true;
                return;
            }

            string Text = Owner.GetDialogueText();
            if (Text.Length == 0)
            {
                ShownText = string.Empty;
                return;
            }

            if (Message == null)
            {
                LoadMessage();
            }

            if (Text != ShownText)
            {
                OpenMessage(Text, IsButtonShown());
                if (IsLineContinued(Text))
                {
                    Message.ShowWhole();
                    Owner.SetBoxTextSpeed(WholePageLetters, false);
                }
                else
                {
                    Owner.SetBoxTextSpeed(0f, false);
                }

                RenderWords(true);
                return;
            }

            ++ShownFrames;
            Message.HasButton = IsButtonShown();
            PointBalloon();
            if (Owner.GetVisibleDialogueCharacterCount() >= Text.Length)
            {
                Message.ShowWhole();
            }

            if (ShownFrames % FramesPerTick == 0)
            {
                Message.Step();
            }

            if (Message.GetStatus() == StoryEventMessage.StatusShown)
            {
                Owner.SetBoxTextSpeed(WholePageLetters, false);
            }

            RenderWords(Owner.GetVoiceMouthShape() != VoiceMouthMovement.MouthShapes.AtRest);
        }

        private void OpenMessage(string Text, bool HasButton)
        {
            ShownText = Text;
            ShownFrames = 0;
            Message.Clear();
            Message.SetWindowMode(GetWindowMode());
            Message.Place = (int)_Place;
            Message.HasButton = HasButton;
            PointBalloon();
            Message.SetText(Text.Replace("\r", string.Empty));
            if (_Window == Windows.Box)
            {
                Message.DrawSpeed = StoryEventMessage.WholeTextSpeed;
            }

            Message.Step();
        }

        private int GetWindowMode()
        {
            switch (_Window)
            {
                case Windows.Letters:
                    return StoryEventMessage.ModeBare;

                case Windows.Balloon:
                    return StoryEventMessage.ModeBubble;

                case Windows.Box:
                    return PlainWindowMode;

                case Windows.Notice:
                    return StoryEventMessage.ModeNotice;

                default:
                    return StoryEventMessage.ModeSubtitle;
            }
        }

        /// <summary>
        /// A balloon's tail goes to the head of the one the page names as its speaker, or to the middle of the screen without one.
        /// </summary>
        private void PointBalloon()
        {
            if (_Window != Windows.Balloon)
            {
                return;
            }

            Point Middle = new Point(AnimationWidth / 2, AnimationHeight / 2);
            Point SpeakerSpot = Middle;
            Vector3 SpeakerPosition;
            Matrix HolderWorld;
            Matrix View;
            Matrix Projection;
            if (Owner != null && Owner.GetDialogueSpeakerName().Length > 0 && Owner.GetObjectPlacement(Owner.GetDialogueSpeakerName(), out SpeakerPosition, out HolderWorld)
                && Owner.GetCurrentCameraMatrices(new Rectangle(0, 0, AnimationWidth, AnimationHeight), out View, out Projection))
            {
                SpeakerPosition.Y += _SpeakerHeight;
                Vector4 Projected = Vector4.Transform(Vector4.Transform(new Vector4(SpeakerPosition, 1f), View), Projection);
                if (Projected.W > 0f)
                {
                    SpeakerSpot = new Point((int)((Projected.X / Projected.W + 1f) * AnimationWidth / 2f), (int)((1f - Projected.Y / Projected.W) * AnimationHeight / 2f));
                }
            }

            Message.Balloon.SetSpots(SpeakerSpot, Middle);
        }

        /// <summary>
        /// Whether the words were already on screen, before the scene waits for the button.
        /// </summary>
        private bool IsLineContinued(string Text)
        {
            foreach (SceneDialogue ActiveDialogue in Owner.PlayingRoute.ListDialogue)
            {
                if (ActiveDialogue.Frame == Owner.Frame && ActiveDialogue.ListPage.Count > 0 && ActiveDialogue.ListPage[0].Text == Text)
                {
                    return EditedScenePages.IsContinued(Owner.PlayingRoute, ActiveDialogue);
                }
            }

            return false;
        }

        /// <summary>
        /// A line that waits for the player shows the button.
        /// </summary>
        private bool IsButtonShown()
        {
            return Owner.WaitingPage != null;
        }

        private GraphicsDevice GetDevice()
        {
            IGraphicsDeviceService DeviceService = (IGraphicsDeviceService)Content.ServiceProvider.GetService(typeof(IGraphicsDeviceService));
            return DeviceService.GraphicsDevice;
        }

        private void LoadMessage()
        {
            GraphicsDevice Device = GetDevice();
            Message = StorySubtitlePictures.CreateMessage(Device);
            WordBatch = new CustomSpriteBatch(new SpriteBatch(Device));
            WordPicture = new RenderTarget2D(Device, AnimationWidth * PictureScale, AnimationHeight * PictureScale);
        }

        private void RenderWords(bool IsVoicePlaying)
        {
            GraphicsDevice Device = GetDevice();
            RenderTargetBinding[] ArrayOldTarget = Device.GetRenderTargets();
            Viewport OldView = Device.Viewport;
            Device.SetRenderTarget(WordPicture);
            Device.Clear(Color.Transparent);
            Message.Draw(WordBatch, IsVoicePlaying, Matrix.Identity, Matrix.Identity);
            Device.SetRenderTargets(ArrayOldTarget);
            Device.Viewport = OldView;
        }

        /// <summary>
        /// The animation editor has no dialogue: a sample stands whole.
        /// </summary>
        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (Owner == null && Content != null && Message == null)
            {
                LoadMessage();
                OpenMessage(SampleText, false);
                Message.ShowWhole();
                RenderWords(true);
            }
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
            if (WordPicture != null && ShownText.Length > 0)
            {
                g.Draw(WordPicture, new Rectangle(0, 0, AnimationWidth, AnimationHeight), Color.White);
            }
        }

        #region Properties

        [Category("Subtitle")]
        [Description("What stands behind the words: nothing at the bottom of the screen for a subtitle, nothing for letters alone, the balloon of a talk, the plain window or a notice's.")]
        [DefaultValue(Windows.Subtitle)]
        public Windows Window
        {
            get
            {
                return _Window;
            }
            set
            {
                _Window = value;
            }
        }

        [Category("Subtitle")]
        [Description("Where the window stands on the screen. A subtitle is always at the bottom.")]
        [DefaultValue(Places.Automatic)]
        public Places Place
        {
            get
            {
                return _Place;
            }
            set
            {
                _Place = value;
            }
        }

        [Category("Subtitle")]
        [DisplayName("Speaker height")]
        [Description("The height of the speaker's head in the scene's units, for the tail of a balloon.")]
        [DefaultValue(DefaultSpeakerHeight)]
        public float SpeakerHeight
        {
            get
            {
                return _SpeakerHeight;
            }
            set
            {
                _SpeakerHeight = value;
            }
        }

        #endregion
    }
}
