using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetBattleMessageTimeline : VisibleTimeline
    {
        private const string TimelineType = "Sorcerer Street Battle Message";
        private const string MessageFontPath = "Fonts/Arial30";

        private AnimationScreen Owner;
        private AnimationClass Animation;
        private readonly BattleMessageBanner Banner;
        private SpriteFont MessageFont;
        private float Opacity = 1;
        private string _Message = "New Message";

        public SorcererStreetBattleMessageTimeline()
            : base(TimelineType, "New Battle Message")
        {
            Banner = new BattleMessageBanner();
        }

        public SorcererStreetBattleMessageTimeline(AnimationScreen Owner, ContentManager Content)
            : this()
        {
            this.Owner = Owner;
        }

        private SorcererStreetBattleMessageTimeline(BinaryReader BR)
            : base(BR, TimelineType)
        {
            Banner = new BattleMessageBanner();
            _Message = BR.ReadString();

            int KeyCount = BR.ReadInt32();
            for (int K = 0; K < KeyCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetBattleMessageTimeline LoadedMessage = new SorcererStreetBattleMessageTimeline(BR);
            LoadedMessage.Owner = Owner;
            return LoadedMessage;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Message);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Key in DicAnimationKeyFrame)
            {
                BW.Write(Key.Key);
                Key.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetBattleMessageTimeline CopiedMessage = new SorcererStreetBattleMessageTimeline();

            CopiedMessage.UpdateFrom(this, ActiveLayer);
            CopiedMessage.Owner = Owner;
            CopiedMessage.Animation = Animation;
            CopiedMessage._Message = _Message;

            return CopiedMessage;
        }

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            Animation = ActiveAnimation;
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);
        }

        public override void OnAnimationEditorLoad(AnimationClass ActiveAnimation)
        {
            Animation = ActiveAnimation;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewMessage = new List<VisibleTimeline>();
            SorcererStreetBattleMessageTimeline NewMessage = new SorcererStreetBattleMessageTimeline();
            NewMessage.Animation = ActiveAnimation;
            NewMessage.Position = new Vector2(MousePosition.X, MousePosition.Y);
            NewMessage.SpawnFrame = KeyFrame;
            NewMessage.DeathFrame = KeyFrame + BattleDrawMessage.Duration;
            NewMessage.IsUsed = true;
            NewMessage.DicAnimationKeyFrame.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(NewMessage.Position, true, -1));
            NewMessage.UpdateAnimationObject(KeyFrame);
            ListNewMessage.Add(NewMessage);

            return ListNewMessage;
        }
#endif

        public override void UpdateAnimationObject(int KeyFrame)
        {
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

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
            if (!Banner.IsLoaded)
            {
                MessageFont = Animation.Content.Load<SpriteFont>(MessageFontPath);
                Banner.Load(Animation.Content);
            }

            bool Mirrored = false;
            if (Owner != null)
            {
                Mirrored = Owner.HorizontalMirror;
            }

            Vector2 CanvasScale = new Vector2(Animation.ScreenWidth / 1280f, Animation.ScreenHeight / 720f);
            Banner.Draw(g, MessageFont, _Message, Position, CanvasScale, Mirrored, Color.White * Opacity, DrawingDepth);
        }

        #region Properties

        [Category("Battle Message")]
        [Description("Text shown in the battle message banner, centered on this timeline's position.")]
        [DefaultValue("New Message")]
        public string Message
        {
            get
            {
                return _Message;
            }
            set
            {
                _Message = value;
            }
        }

        public override int Width
        {
            get
            {
                return 160;
            }
        }

        public override int Height
        {
            get
            {
                return 32;
            }
        }

        #endregion
    }
}
