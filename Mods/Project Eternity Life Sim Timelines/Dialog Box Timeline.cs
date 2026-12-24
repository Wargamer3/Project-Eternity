using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimDialogBoxTimeline : VisibleTimeline
    {
        private const string TimelineType = "Life Sim Dialog Box";
        private const string SampleSpeakerName = "Speaker";
        private const string SampleText = "The text of a dialogue";

        private readonly CinematicPlayback Owner;
        private DialogBox DialogBackground;

        private float Opacity = 1;

        public LifeSimDialogBoxTimeline()
            : base(TimelineType, "Dialog Box")
        {
        }

        public LifeSimDialogBoxTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private LifeSimDialogBoxTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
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
            return new LifeSimDialogBoxTimeline(BR, Owner, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            LifeSimDialogBoxTimeline Copy = new LifeSimDialogBoxTimeline(Owner);

            Copy.UpdateFrom(this, ActiveLayer);
            Copy.DialogBackground = DialogBackground;

            return Copy;
        }

        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewBox = new List<VisibleTimeline>();
            LifeSimDialogBoxTimeline NewDialogBox = new LifeSimDialogBoxTimeline();
            NewDialogBox.DialogBackground = new DialogBox(ActiveAnimation.Content);
            NewDialogBox.SpawnFrame = KeyFrame;
            NewDialogBox.DeathFrame = KeyFrame + 2;
            NewDialogBox.IsUsed = true;
            NewDialogBox.DicAnimationKeyFrame.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            NewDialogBox.UpdateAnimationObject(KeyFrame);
            ListNewBox.Add(NewDialogBox);

            return ListNewBox;
        }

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
            if (Owner == null)
            {
                DialogBackground.Draw(g, Position, SampleSpeakerName, SampleText, SampleText.Length, Opacity, DrawingDepth);
                return;
            }

            string DialogueText = Owner.GetDialogueText();
            int VisibleCharacterCount = Owner.GetVisibleDialogueCharacterCount();
            DialogBackground.Draw(g, Position, Owner.GetDialogueSpeakerName(), DialogueText, VisibleCharacterCount, Opacity, DrawingDepth);
            if (Owner.WaitingForConfirm && !Owner.ChoosingAnswer && VisibleCharacterCount >= DialogueText.Length)
            {
                DialogBackground.DrawConfirmArrow(g, Position, Owner.GetDialogueCursorFrames(), Opacity, DrawingDepth);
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
