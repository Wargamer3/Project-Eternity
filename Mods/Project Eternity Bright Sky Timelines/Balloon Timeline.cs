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
    /// The game's talk balloon (MessageBubble) as the dialogue box of a scene: sized for the whole dialogue, put in one of the nine places of the
    /// screen, its tail toward a point or toward the character the page names as its speaker. It grows in ten frames, then types the letters at the
    /// speed of the game's options. The game's other windows have no paper and show at once: the dark box of its notices, the letters alone of its
    /// legends, and the window of an item received. The animation is 640 by 480, the game's screen.
    /// </summary>
    public class BalloonTimeline : VisibleTimeline
    {
        public enum Places { Automatic, TopLeft, TopCenter, TopRight, MiddleLeft, Center, MiddleRight, BottomLeft, BottomCenter, BottomRight }

        public enum Papers { Balloon, DarkBox, WhiteLetters, BrownLetters, ItemWindow }

        private const string TimelineType = "Bright Sky Balloon";
        private const string TimelineName = "Balloon";
        private const string SampleText = "The balloon\nof a dialogue";
        private const int DefaultSpeakerX = 320;
        private const int DefaultSpeakerY = 224;
        private const int DefaultLetterWidth = 12;
        private const float DefaultTextRate = 0f;
        private const float DefaultSpeakerHeight = 17f;

        /// <summary>
        /// The tail aims at this share of the speaker's height, from the feet (GetScrPosFromChar).
        /// </summary>
        private const float SpeakerPointShare = 0.85f;
        private const float WholePageLetters = 10000f;

        /// <summary>
        /// The balloon has grown this many times when the box reaches its second frame.
        /// </summary>
        private const int StartGrowth = 2;
        private const int NarrowColumns = 4;
        private const int MirrorCount = 4;
        private const int PageArrowSize = 0x10;
        private const int PageArrowBlinkShift = 4;

        /// <summary>
        /// The item window (Bright Sky Screen's DrawMessageWindow): its width, its corner at the bottom right and its text's margins.
        /// </summary>
        private const int ItemWindowWidth = 300;
        private const int ItemWindowRight = 0x270;
        private const int ItemWindowBottom = 0x1B0;
        private const int ItemWindowTextX = 0x10;
        private const int ItemWindowTextY = 0xE;
        private const int ItemWindowExtraWidth = 0x20;
        private const int ItemWindowExtraHeight = 0x1C;
        private const int ItemWindowAlpha = 100;
        private const int FourRows = 4;
        private const float WindowDepth = 0.1f;

        /// <summary>
        /// The dark box in one of the nine places (DungeonMessageWindowSetting).
        /// </summary>
        private const int BoxMarginX = 0x10;
        private const int BoxMarginY = 0xE;
        private const int BoxAreaX = 0x10;
        private const int BoxAreaY = 0x10;
        private const int BoxAreaWidth = 0x260;
        private const int BoxAreaHeight = 0x1A0;
        private const int PlacesAcross = 3;

        private readonly CinematicPlayback Owner;
        private readonly ContentManager Content;
        private readonly MessageBubble Bubble;
        private Places _Place;
        private int _SpeakerX;
        private int _SpeakerY;
        private int _LetterWidth;
        private bool _FollowsSpeaker;
        private bool _HasTail;
        private float _TextRate;
        private float _SpeakerHeight;
        private Papers _Paper;

        /// <summary>
        /// The dialogue the balloon is sized for, the frame it opened on, the frame the box is on, and the frames the page has waited for OK.
        /// </summary>
        private SceneDialogue ShownDialogue;
        private int OpenFrame;
        private int ActiveFrame;
        private int BlinkTicks;
        private bool HasBubblePicture;

        /// <summary>
        /// The dark window drawn once with its dialogue, and the rows of its text.
        /// </summary>
        private RenderTarget2D WindowPicture;
        private int WindowRows;

        /// <summary>
        /// The animation goes over its first frame as it loads, before the scene has a dialogue; it starts again each time a dialogue shows it.
        /// </summary>
        private bool IsPlayed;

        public BalloonTimeline()
            : base(TimelineType, TimelineName)
        {
            Owner = null;
            Content = null;
            Bubble = new MessageBubble(new Random());
            _Place = Places.Automatic;
            _SpeakerX = DefaultSpeakerX;
            _SpeakerY = DefaultSpeakerY;
            _LetterWidth = DefaultLetterWidth;
            _FollowsSpeaker = false;
            _HasTail = true;
            _TextRate = DefaultTextRate;
            _SpeakerHeight = DefaultSpeakerHeight;
            _Paper = Papers.Balloon;
            ShownDialogue = null;
            HasBubblePicture = false;
            IsPlayed = false;
        }

        public BalloonTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private BalloonTimeline(CinematicPlayback Owner, ContentManager Content)
            : this(Owner)
        {
            this.Content = Content;
        }

        private BalloonTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
            : base(BR, TimelineType)
        {
            this.Owner = Owner;
            this.Content = Content;
            Bubble = new MessageBubble(new Random());
            _Place = (Places)BR.ReadByte();
            _SpeakerX = BR.ReadInt32();
            _SpeakerY = BR.ReadInt32();
            _LetterWidth = BR.ReadInt32();
            _FollowsSpeaker = BR.ReadBoolean();
            _HasTail = BR.ReadBoolean();
            _TextRate = BR.ReadSingle();
            _SpeakerHeight = BR.ReadSingle();
            _Paper = (Papers)BR.ReadByte();
            ShownDialogue = null;
            HasBubblePicture = false;
            IsPlayed = false;

            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; ++K)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Place);
            BW.Write(_SpeakerX);
            BW.Write(_SpeakerY);
            BW.Write(_LetterWidth);
            BW.Write(_FollowsSpeaker);
            BW.Write(_HasTail);
            BW.Write(_TextRate);
            BW.Write(_SpeakerHeight);
            BW.Write((byte)_Paper);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> ActiveKeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(ActiveKeyFrame.Key);
                ActiveKeyFrame.Value.Save(BW);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new BalloonTimeline(BR, Owner, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            BalloonTimeline NewBalloon = new BalloonTimeline(Owner, Content);
            NewBalloon._Place = _Place;
            NewBalloon._SpeakerX = _SpeakerX;
            NewBalloon._SpeakerY = _SpeakerY;
            NewBalloon._LetterWidth = _LetterWidth;
            NewBalloon._FollowsSpeaker = _FollowsSpeaker;
            NewBalloon._HasTail = _HasTail;
            NewBalloon._TextRate = _TextRate;
            NewBalloon._SpeakerHeight = _SpeakerHeight;
            NewBalloon._Paper = _Paper;
            NewBalloon.UpdateFrom(this, ActiveLayer);

            return NewBalloon;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame,
            System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewBalloon = new List<VisibleTimeline>();
            BalloonTimeline NewBalloon = new BalloonTimeline(null, ActiveAnimation.Content);
            NewBalloon.SpawnFrame = KeyFrame;
            NewBalloon.DeathFrame = Math.Max(KeyFrame + 1, ActiveAnimation.LoopEnd);
            NewBalloon.IsUsed = true;
            NewBalloon.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            ListNewBalloon.Add(NewBalloon);

            return ListNewBalloon;
        }
#endif

        /// <summary>
        /// One frame of the box: a new dialogue opens the balloon, then it grows. The scene can still turn the page or show letters after this.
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

            SceneDialogue ActiveDialogue = FindDialogue();
            if (ActiveDialogue == null)
            {
                ShownDialogue = null;
                return;
            }

            ActiveFrame = KeyFrame;
            if (KeyFrame == SpawnFrame || ActiveDialogue != ShownDialogue)
            {
                ShownDialogue = ActiveDialogue;
                OpenFrame = KeyFrame;
                BlinkTicks = 0;
                List<string> ListText = new List<string>();
                foreach (SceneDialoguePage ActivePage in ActiveDialogue.ListPage)
                {
                    ListText.Add(ActivePage.Text);
                }

                if (_Paper == Papers.Balloon && !IsPageContinued())
                {
                    Owner.SetBoxTextSpeed(0f, false);
                }
                else
                {
                    Owner.SetBoxTextSpeed(GetShownTextRate(), false);
                }

                OpenBubble(ListText, Owner.PlayingRoute.ListDialogue.IndexOf(ActiveDialogue));
                // An editor that jumps into the dialogue shows its first frame alone, the balloon whole.
                Bubble.Fade = 1f;
                RenderBubble();
                return;
            }

            if (_Paper == Papers.Balloon && !IsPageContinued() && (!Bubble.IsGrown || KeyFrame == OpenFrame + 1))
            {
                Bubble.Fade = Math.Min((KeyFrame - OpenFrame + StartGrowth) * MessageBubble.FadeSpeed, 1f);
                RenderBubble();
                if (Bubble.IsGrown)
                {
                    Owner.SetBoxTextSpeed(GetShownTextRate(), false);
                }

                return;
            }

            // Each page has its own count of line ends.
            Owner.SetBoxTextSpeed(GetShownTextRate(), false);
            if (IsPageShown())
            {
                ++BlinkTicks;
            }
            else
            {
                BlinkTicks = 0;
            }
        }

        /// <summary>
        /// The animation editor has no dialogue: the balloon stands whole around a sample.
        /// </summary>
        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (Owner == null && Content != null)
            {
                List<string> ListText = new List<string>();
                ListText.Add(SampleText);
                OpenBubble(ListText, 0);
                Bubble.Fade = 1f;
                RenderBubble();
            }
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
            if (!HasBubblePicture)
            {
                return;
            }

            if (Owner == null)
            {
                DrawPaper(g);
                DrawText(g, SampleText, SampleText.Length);
                return;
            }

            if (ShownDialogue == null)
            {
                return;
            }

            // On its first frame the balloon has no size yet, unless the page already stands whole, as an editor shows it.
            string Text = Owner.GetDialogueText();
            if (_Paper == Papers.Balloon && ActiveFrame == OpenFrame && !IsPageShown())
            {
                return;
            }

            DrawPaper(g);
            if (_Paper == Papers.Balloon && !Bubble.IsGrown)
            {
                return;
            }

            DrawText(g, Text, GetShownLetterCount());
            if (_Paper != Papers.DarkBox && _Paper != Papers.ItemWindow && IsPageShown() && ((BlinkTicks >> PageArrowBlinkShift) & 1) != 0)
            {
                int ArrowX = GetTextX() + (Bubble.LetterWidth * Bubble.TextColumns >> 1) - PageArrowSize / 2;
                int ArrowY = GetTextY() + Bubble.LetterHeight * Bubble.TextRows;
                g.Draw(BalloonPictures.GetPictures(g.GraphicsDevice).PageArrowSheet, new Rectangle(ArrowX, ArrowY, PageArrowSize, PageArrowSize),
                    new Rectangle(0, 0, PageArrowSize, PageArrowSize), Color.White);
            }
        }

        /// <summary>
        /// The dialogue on screen: the last one reached that has the shown text.
        /// </summary>
        private SceneDialogue FindDialogue()
        {
            string Text = Owner.GetDialogueText();
            SceneDialogue FoundDialogue = null;
            foreach (SceneDialogue ActiveDialogue in Owner.PlayingRoute.ListDialogue)
            {
                if (ActiveDialogue.Frame > Owner.Frame || (FoundDialogue != null && ActiveDialogue.Frame < FoundDialogue.Frame))
                {
                    continue;
                }

                foreach (SceneDialoguePage ActivePage in ActiveDialogue.ListPage)
                {
                    if (ActivePage.Text == Text)
                    {
                        FoundDialogue = ActiveDialogue;
                        break;
                    }
                }
            }

            return FoundDialogue;
        }

        /// <summary>
        /// The letters a frame the page types: the track's own, or those of the game's options. A page shown at once has them all. The game does
        /// not count the line ends, the scene does, with the tags of the highlighted lines.
        /// </summary>
        private float GetShownTextRate()
        {
            float ShownTextRate = _TextRate;
            if (ShownTextRate <= 0f)
            {
                ShownTextRate = DungeonEventWindow.TextRate;
            }

            if (ShownTextRate <= 0f || IsPageContinued())
            {
                return WholePageLetters;
            }

            string Text = Owner.GetDialogueText();
            int LetterCount = 0;
            foreach (string Line in GetLines(Text))
            {
                LetterCount += HighlightedLine.GetLetters(Line).Length;
            }

            if (LetterCount == 0)
            {
                return ShownTextRate;
            }

            return ShownTextRate * Text.Length / LetterCount;
        }

        /// <summary>
        /// The point of the screen the tail aims at: the head of the character the page names, when the balloon follows it and the scene shows it.
        /// A speaker behind the camera gives the game's own point, on the far side.
        /// </summary>
        private Point GetSpeakerPoint()
        {
            Point TrackPoint = new Point(_SpeakerX, _SpeakerY);
            if (!_FollowsSpeaker || Owner == null)
            {
                return TrackPoint;
            }

            string SpeakerName = Owner.GetDialogueSpeakerName();
            Vector3 SpeakerPosition;
            Matrix HolderWorld;
            Matrix View;
            Matrix Projection;
            Rectangle Screen = new Rectangle(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
            if (string.IsNullOrEmpty(SpeakerName) || !Owner.GetObjectPlacement(SpeakerName, out SpeakerPosition, out HolderWorld)
                || !Owner.GetCurrentCameraMatrices(Screen, out View, out Projection))
            {
                return TrackPoint;
            }

            SpeakerPosition.Y += _SpeakerHeight * SpeakerPointShare;
            Vector4 Projected = Vector4.Transform(Vector4.Transform(new Vector4(SpeakerPosition, 1f), View), Projection);
            if (Projected.W == 0f)
            {
                return TrackPoint;
            }

            return new Point((int)((Projected.X / Projected.W + 1f) * BrightSkyInterface.ScreenWidth / 2f),
                (int)((1f - Projected.Y / Projected.W) * BrightSkyInterface.ScreenHeight / 2f));
        }

        private bool IsPageShown()
        {
            string Text = Owner.GetDialogueText();
            return Text.Length > 0 && GetShownLetterCount() >= Text.Length;
        }

        private int GetShownLetterCount()
        {
            if (IsPageContinued())
            {
                return Owner.GetDialogueText().Length;
            }

            return Owner.GetVisibleDialogueCharacterCount();
        }

        /// <summary>
        /// Whether the shown page was already up in the dialogue before: the balloon does not open again and the text stays whole.
        /// </summary>
        private bool IsPageContinued()
        {
            SceneDialogue ActiveDialogue = FindDialogue();
            if (ActiveDialogue == null || ActiveDialogue.ListPage[0].Text != Owner.GetDialogueText())
            {
                return false;
            }

            return EditedScenePages.IsContinued(Owner.PlayingRoute, ActiveDialogue);
        }

        /// <summary>
        /// The balloon for the widest line and the longest page of a dialogue. Its paper is turned by the dialogue's number, at random in the game.
        /// </summary>
        private void OpenBubble(List<string> ListText, int DialogueNumber)
        {
            int Columns = 0;
            int Rows = 0;
            foreach (string Text in ListText)
            {
                string[] ArrayLine = GetLines(Text);
                if (_Paper == Papers.ItemWindow)
                {
                    ArrayLine = GetItemLines(Text).ToArray();
                }

                Rows = Math.Max(Rows, ArrayLine.Length);
                foreach (string Line in ArrayLine)
                {
                    Columns = Math.Max(Columns, HighlightedLine.GetLetters(Line).Length);
                }
            }

            WindowRows = Rows;
            Bubble.LetterWidth = _LetterWidth;
            Bubble.LetterHeight = MessageBubble.CharHeight;
            Bubble.AutoPlace = (int)_Place;
            Bubble.Open(Columns, Rows);
            Bubble.Mirror = Math.Max(0, DialogueNumber) % MirrorCount;
            Bubble.IsTailOn = _HasTail && _Paper == Papers.Balloon;
            Point SpeakerPoint = GetSpeakerPoint();
            Bubble.AutoSet(SpeakerPoint.X, SpeakerPoint.Y, SpeakerPoint.X, SpeakerPoint.Y);
            Bubble.PointTail();
        }

        private void RenderBubble()
        {
            IGraphicsDeviceService DeviceService = (IGraphicsDeviceService)Content.ServiceProvider.GetService(typeof(IGraphicsDeviceService));
            GraphicsDevice Device = DeviceService.GraphicsDevice;
            BalloonPictures Pictures = BalloonPictures.GetPictures(Device);
            if (!Pictures.IsLoaded)
            {
                HasBubblePicture = false;
                return;
            }

            if (!Bubble.HasContent)
            {
                Bubble.LoadContent(Device);
            }

            if (_Paper == Papers.Balloon)
            {
                Bubble.Render(Device, Pictures.PaperSheet);
            }
            else if (_Paper == Papers.DarkBox || _Paper == Papers.ItemWindow)
            {
                RenderWindow(Device, Pictures);
            }

            HasBubblePicture = true;
        }

        private void RenderWindow(GraphicsDevice Device, BalloonPictures Pictures)
        {
            if (WindowPicture == null)
            {
                WindowPicture = new RenderTarget2D(Device, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
            }

            RenderTargetBinding[] ArrayOldTarget = Device.GetRenderTargets();
            CustomSpriteBatch WindowBatch = Pictures.GetWindowBatch();
            Device.SetRenderTarget(WindowPicture);
            Device.Clear(Color.Transparent);
            WindowBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            if (_Paper == Papers.DarkBox)
            {
                DungeonMessageWindowSetting BoxSetting = DungeonMessageWindowSetting.CreateTownWindows()[DungeonMessageWindowSetting.SystemWindow];
                BoxSetting.AutoPlace = (int)_Place;
                BoxSetting.Draw(WindowBatch, Pictures.GetInterface(), new DungeonEventWindow(), Bubble);
            }
            else
            {
                int WindowHeight = WindowRows * GaijiFont.MessageStyle.CharHeight + ItemWindowExtraHeight;
                Pictures.GetInterface().DrawWindow(WindowBatch, ItemWindowRight - ItemWindowWidth, ItemWindowBottom - WindowHeight, ItemWindowWidth, WindowHeight, ItemWindowAlpha);
            }

            WindowBatch.End();
            Device.SetRenderTargets(ArrayOldTarget);
        }

        /// <summary>
        /// A text narrower than four letters stands in the middle of the smallest balloon.
        /// </summary>
        private int GetTextX()
        {
            if (_Paper == Papers.ItemWindow)
            {
                return ItemWindowRight - ItemWindowWidth + ItemWindowTextX;
            }

            if (_Paper == Papers.DarkBox && _Place != Places.Automatic)
            {
                int BoxWidth = Bubble.LetterWidth * Bubble.TextColumns + BoxMarginX * 2;
                return FishingMessages.GetPlace(BoxAreaX, BoxAreaWidth, BoxWidth, ((int)_Place - 1) % PlacesAcross) + BoxMarginX;
            }

            if (_Paper == Papers.Balloon && Bubble.TextColumns < NarrowColumns)
            {
                return Bubble.TextX + ((NarrowColumns - Bubble.TextColumns) * Bubble.LetterWidth >> 1);
            }

            return Bubble.TextX;
        }

        /// <summary>
        /// Letters without a paper stand in the middle of four rows, but the towns' notices at the top of theirs.
        /// </summary>
        private int GetTextY()
        {
            if (_Paper == Papers.WhiteLetters || _Paper == Papers.BrownLetters)
            {
                return Bubble.TextY + (Bubble.LetterHeight * (FourRows - Bubble.TextRows) >> 1);
            }

            if (_Paper == Papers.DarkBox && _Place != Places.Automatic)
            {
                int BoxHeight = Bubble.LetterHeight * Bubble.TextRows + BoxMarginY * 2;
                return FishingMessages.GetPlace(BoxAreaY, BoxAreaHeight, BoxHeight, ((int)_Place - 1) / PlacesAcross) + BoxMarginY;
            }

            return Bubble.TextY;
        }

        private GaijiTextStyle GetTextStyle()
        {
            switch (_Paper)
            {
                case Papers.DarkBox:
                case Papers.WhiteLetters:
                    return new GaijiTextStyle(Bubble.LetterWidth, Bubble.LetterHeight, false, false, GaijiTextStyle.Edges.Table, GaijiFont.White);

                case Papers.BrownLetters:
                    return new GaijiTextStyle(Bubble.LetterWidth, Bubble.LetterHeight, false, false, GaijiTextStyle.Edges.Black, GaijiFont.Brown);

                case Papers.ItemWindow:
                    return GaijiFont.MessageStyle;

                default:
                    return DungeonMessageWindowSetting.CreateBubbleStyle(Bubble.LetterWidth, Bubble.LetterHeight);
            }
        }

        private List<string> GetItemLines(string Text)
        {
            IGraphicsDeviceService DeviceService = (IGraphicsDeviceService)Content.ServiceProvider.GetService(typeof(IGraphicsDeviceService));
            return BalloonPictures.GetPictures(DeviceService.GraphicsDevice).Font.FitToWidth(Text, ItemWindowWidth - ItemWindowExtraWidth, GaijiFont.MessageStyle);
        }

        private void DrawPaper(CustomSpriteBatch g)
        {
            switch (_Paper)
            {
                case Papers.Balloon:
                    Bubble.Draw(g);
                    break;

                case Papers.DarkBox:
                case Papers.ItemWindow:
                    g.Draw(WindowPicture, Vector2.Zero, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, WindowDepth);
                    break;
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, int LetterCount)
        {
            BalloonPictures Pictures = BalloonPictures.GetPictures(g.GraphicsDevice);
            GaijiTextStyle Style = GetTextStyle();
            if (_Paper == Papers.ItemWindow)
            {
                List<string> ListLine = GetItemLines(Text);
                int TextY = ItemWindowBottom - WindowRows * Style.CharHeight - ItemWindowExtraHeight + ItemWindowTextY;
                for (int L = 0; L < ListLine.Count; ++L)
                {
                    Pictures.Font.DrawText(g, Pictures.LetterSheet, ListLine[L], GetTextX(), TextY + L * Style.CharHeight, Style, BrightSkyInterface.FullIntensity);
                }

                return;
            }

            string[] ArrayLine = GetLines(Text);
            int PlainLength = ArrayLine.Length - 1;
            foreach (string Line in ArrayLine)
            {
                PlainLength += HighlightedLine.GetLetters(Line).Length;
            }

            // The tags of the highlighted lines are typed by the scene but not shown: the letters come at an even pace all the same.
            int LettersLeft = PlainLength;
            if (LetterCount < Text.Length)
            {
                LettersLeft = LetterCount * PlainLength / Text.Length;
            }

            for (int L = 0; L < ArrayLine.Length && LettersLeft > 0; ++L)
            {
                string Letters = HighlightedLine.GetLetters(ArrayLine[L]);
                int TextColor = Style.DefaultColor;
                if (HighlightedLine.IsHighlighted(ArrayLine[L]))
                {
                    TextColor = GaijiFont.Gold;
                }

                Pictures.Font.DrawText(g, Pictures.LetterSheet, Letters.Substring(0, Math.Min(LettersLeft, Letters.Length)), GetTextX(),
                    GetTextY() + L * Bubble.LetterHeight, Style, TextColor, BrightSkyInterface.FullIntensity);
                LettersLeft -= Letters.Length + 1;
            }
        }

        private static string[] GetLines(string Text)
        {
            return Text.Replace("\r", string.Empty).Split('\n');
        }

        #region Properties

        [Category("Balloon")]
        [Description("What stands behind the letters: the talk balloon, the dark box of a notice, nothing for white or brown letters, or the window of an item received at the bottom right.")]
        [DefaultValue(Papers.Balloon)]
        public Papers Paper
        {
            get
            {
                return _Paper;
            }
            set
            {
                _Paper = value;
            }
        }

        [Category("Balloon")]
        [Description("Where the balloon stands on the screen. Automatic takes the place farthest from the speaker.")]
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

        [Category("Balloon")]
        [DisplayName("Speaker X")]
        [Description("The point of the screen the balloon's tail aims at, from 0 on the left to 640 on the right.")]
        [DefaultValue(DefaultSpeakerX)]
        public int SpeakerX
        {
            get
            {
                return _SpeakerX;
            }
            set
            {
                _SpeakerX = value;
            }
        }

        [Category("Balloon")]
        [DisplayName("Speaker Y")]
        [Description("The point of the screen the balloon's tail aims at, from 0 at the top to 480 at the bottom.")]
        [DefaultValue(DefaultSpeakerY)]
        public int SpeakerY
        {
            get
            {
                return _SpeakerY;
            }
            set
            {
                _SpeakerY = value;
            }
        }

        [Category("Balloon")]
        [DisplayName("Letter width")]
        [Description("The width of a letter, which the balloon's size follows: 12 in the dungeons, 11 in the towns.")]
        [DefaultValue(DefaultLetterWidth)]
        public int LetterWidth
        {
            get
            {
                return _LetterWidth;
            }
            set
            {
                _LetterWidth = Math.Max(1, value);
            }
        }

        [Category("Balloon")]
        [DisplayName("Follows speaker")]
        [Description("The tail aims at the character the page names as its speaker, when the scene has it. Without one it aims at the point above.")]
        [DefaultValue(false)]
        public bool FollowsSpeaker
        {
            get
            {
                return _FollowsSpeaker;
            }
            set
            {
                _FollowsSpeaker = value;
            }
        }

        [Category("Balloon")]
        [DisplayName("Speaker height")]
        [Description("The height of the speaker's body in the scene's units, for a tail that follows it: 17 for most of the game's grown-ups.")]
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

        [Category("Balloon")]
        [DisplayName("Tail")]
        [Description("Whether the balloon has a tail.")]
        [DefaultValue(true)]
        public bool HasTail
        {
            get
            {
                return _HasTail;
            }
            set
            {
                _HasTail = value;
            }
        }

        [Category("Balloon")]
        [DisplayName("Text rate")]
        [Description("Letters that appear on each frame. 0 takes the text speed of the game's options.")]
        [DefaultValue(DefaultTextRate)]
        public float TextRate
        {
            get
            {
                return _TextRate;
            }
            set
            {
                _TextRate = Math.Max(0f, value);
            }
        }

        [Browsable(false)]
        public override int Width
        {
            get
            {
                return BrightSkyInterface.ScreenWidth;
            }
        }

        [Browsable(false)]
        public override int Height
        {
            get
            {
                return BrightSkyInterface.ScreenHeight;
            }
        }

        #endregion
    }
}
