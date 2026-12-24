using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The dialogue of a scene as subtitles. The animation is 1280 by 720; the keys move the subtitles from the bottom of the screen and fade them.
    /// </summary>
    public class SubtitleTimeline : VisibleTimeline
    {
        private const string TimelineType = "Initial Reality XIII Subtitle";
        private const string TimelineName = "Subtitle";
        private const string SampleSpeakerName = "Speaker";
        private const string SampleText = "The text of a dialogue,\non two lines.";
        private const float WholePageLetters = 10000f;

        private readonly CinematicPlayback Owner;
        private Subtitle ShownSubtitle;
        private float Opacity = 1;
        private bool _ShowsSpeaker = false;
        private bool _TypesLetters = false;

        public SubtitleTimeline()
            : base(TimelineType, TimelineName)
        {
        }

        public SubtitleTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private SubtitleTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
            : base(BR, TimelineType)
        {
            this.Owner = Owner;
            ShownSubtitle = new Subtitle(Content);
            _ShowsSpeaker = BR.ReadBoolean();
            _TypesLetters = BR.ReadBoolean();

            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ShowsSpeaker);
            BW.Write(_TypesLetters);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> ActiveKeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(ActiveKeyFrame.Key);
                ActiveKeyFrame.Value.Save(BW);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new SubtitleTimeline(BR, Owner, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SubtitleTimeline NewSubtitle = new SubtitleTimeline(Owner);
            NewSubtitle.ShownSubtitle = ShownSubtitle;
            NewSubtitle._ShowsSpeaker = _ShowsSpeaker;
            NewSubtitle._TypesLetters = _TypesLetters;
            NewSubtitle.UpdateFrom(this, ActiveLayer);

            return NewSubtitle;
        }

        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewSubtitle = new List<VisibleTimeline>();
            SubtitleTimeline NewSubtitle = new SubtitleTimeline();
            NewSubtitle.ShownSubtitle = new Subtitle(ActiveAnimation.Content);
            NewSubtitle.SpawnFrame = KeyFrame;
            NewSubtitle.DeathFrame = KeyFrame + 2;
            NewSubtitle.IsUsed = true;
            NewSubtitle.DicAnimationKeyFrame.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            NewSubtitle.UpdateAnimationObject(KeyFrame);
            ListNewSubtitle.Add(NewSubtitle);

            return ListNewSubtitle;
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            if (Owner != null && !_TypesLetters)
            {
                Owner.SetBoxTextSpeed(WholePageLetters, false);
            }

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
            DrawingDepth = MathHelper.Lerp(PreviousKey.DrawingDepth, NextKey.DrawingDepth, Progress);
            Opacity = MathHelper.Lerp(PreviousKey.Alpha, NextKey.Alpha, Progress) / 255f;
            Alpha = Convert.ToInt32(Opacity * 255);
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        /// <summary>
        /// The animation editor has no dialogue: a sample stands in its place.
        /// </summary>
        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
            string SpeakerName = SampleSpeakerName;
            string Text = SampleText;
            int VisibleCharacterCount = Text.Length;
            if (Owner != null)
            {
                SpeakerName = Owner.GetDialogueSpeakerName();
                Text = Owner.GetDialogueText();
                VisibleCharacterCount = Text.Length;
                if (_TypesLetters)
                {
                    VisibleCharacterCount = Owner.GetVisibleDialogueCharacterCount();
                }
            }

            if (!_ShowsSpeaker)
            {
                SpeakerName = string.Empty;
            }

            ShownSubtitle.Draw(g, Position, SpeakerName, Text, VisibleCharacterCount, Opacity, DrawingDepth);
            if (Owner != null && Owner.WaitingForConfirm && !Owner.ChoosingAnswer && VisibleCharacterCount >= Text.Length)
            {
                ShownSubtitle.DrawConfirmArrow(g, Position, Owner.GetDialogueCursorFrames(), Opacity, DrawingDepth);
            }
        }

        public override int Width
        {
            get
            {
                return 1280;
            }
        }

        public override int Height
        {
            get
            {
                return 720;
            }
        }

        #region Properties

        [Category("Subtitle")]
        [DisplayName("Shows Speaker")]
        [Description("Shows the name of the speaker above the text.")]
        [DefaultValue(false)]
        public bool ShowsSpeaker
        {
            get
            {
                return _ShowsSpeaker;
            }
            set
            {
                _ShowsSpeaker = value;
            }
        }

        [Category("Subtitle")]
        [DisplayName("Types Letters")]
        [Description("Shows the letters one after the other, at the speed set on each dialogue. Without it the whole text shows at once.")]
        [DefaultValue(false)]
        public bool TypesLetters
        {
            get
            {
                return _TypesLetters;
            }
            set
            {
                _TypesLetters = value;
            }
        }

        #endregion
    }
}
