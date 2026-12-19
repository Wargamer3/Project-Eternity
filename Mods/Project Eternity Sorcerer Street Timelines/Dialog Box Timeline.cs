using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetDialogBoxTimeline : VisibleTimeline
    {
        private const string TimelineType = "Sorcerer Street Dialog Box";

        private readonly CinematicPlayback Owner;
        private DialogBox DialogBackground;

        private float Opacity = 1;

        public SorcererStreetDialogBoxTimeline()
            : base(TimelineType, "Dialog Box")
        {
        }

        public SorcererStreetDialogBoxTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private SorcererStreetDialogBoxTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
            : base(BR, TimelineType)
        {
            this.Owner = Owner;
            DialogBackground = new DialogBox(Content);

            int DicAnimationKeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < DicAnimationKeyFrameCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> Key in DicAnimationKeyFrame)
            {
                BW.Write(Key.Key);
                Key.Value.Save(BW);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new SorcererStreetDialogBoxTimeline(BR, Owner, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetDialogBoxTimeline Copy = new SorcererStreetDialogBoxTimeline(Owner);

            Copy.UpdateFrom(this, ActiveLayer);
            Copy.DialogBackground = DialogBackground;

            return Copy;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewBox = new List<VisibleTimeline>();
            SorcererStreetDialogBoxTimeline NewDialogBox = new SorcererStreetDialogBoxTimeline();
            NewDialogBox.DialogBackground = new DialogBox(ActiveAnimation.Content);
            NewDialogBox.SpawnFrame = KeyFrame;
            NewDialogBox.DeathFrame = KeyFrame + 2;
            NewDialogBox.IsUsed = true;
            NewDialogBox.DicAnimationKeyFrame.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            NewDialogBox.UpdateAnimationObject(KeyFrame);
            ListNewBox.Add(NewDialogBox);

            return ListNewBox;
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
            Color FinalColor = Color.White * Opacity;

            if (Owner == null)
            {
                DialogBackground.Draw(g, Position, Vector2.One, string.Empty, string.Empty, 0, FinalColor, DrawingDepth);
                return;
            }

            DialogBackground.Draw(g, Position, Vector2.One, Owner.GetDialogueSpeakerName(), Owner.GetDialogueText(), Owner.GetVisibleDialogueCharacterCount(), FinalColor, DrawingDepth);
            if (Owner.WaitingForConfirm)
            {
                DialogBackground.DrawConfirmCursor(g, Position, Vector2.One, Owner.GetDialogueCursorFrames(), FinalColor, DrawingDepth);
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
    }
}
