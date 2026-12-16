using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The story dialogue window: its frame, the speaker's name, the revealed text and the advance hand, laid out on a 1280x720 screen.
    /// It shows the page its animation's ShownDialogue holds.
    /// </summary>
    public class SorcererStreetDialogueWindowTimeline : VisibleTimeline
    {
        private const string TimelineType = "Sorcerer Street Dialogue Window";
        private const string ImageFolder = "Sorcerer Street/Dialogue Window/";

        // The name and the message are both white, the message 720 wide.
        private static readonly Vector2 NamePosition = new Vector2(375, 495);
        private static readonly Vector2 TextPosition = new Vector2(400, 534);
        private const float TextWidth = 720;
        private const float TextHeight = 32;

        // The advance hand cycles images 3, 4, 5, 4 of its texture over 38 frames at (42, -28) in 10-pixel units from the screen center.
        private static readonly Vector2 HandCenter = new Vector2(1060, 640);
        private const int HandRaisedFrames = 18;
        private const int HandLoweredFrames = 3;
        private const int HandPressingFrames = 12;
        private const int HandCycleFrames = 38;

        private AnimationClass Animation;
        private SpriteFont TextFont;
        private Texture2D WindowLeft;
        private Texture2D WindowMiddle;
        private Texture2D WindowRight;
        private Texture2D HandRaised;
        private Texture2D HandLowered;
        private Texture2D HandPressing;
        private float Opacity = 1;

        public SorcererStreetDialogueWindowTimeline()
            : base(TimelineType, "Dialogue Window")
        {
        }

        private SorcererStreetDialogueWindowTimeline(BinaryReader BR)
            : base(BR, TimelineType)
        {
            int KeyCount = BR.ReadInt32();
            for (int K = 0; K < KeyCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new SorcererStreetDialogueWindowTimeline(BR);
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

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetDialogueWindowTimeline CopiedWindow = new SorcererStreetDialogueWindowTimeline();

            CopiedWindow.UpdateFrom(this, ActiveLayer);
            CopiedWindow.Animation = Animation;

            return CopiedWindow;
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
            List<VisibleTimeline> ListNewWindow = new List<VisibleTimeline>();
            SorcererStreetDialogueWindowTimeline NewWindow = new SorcererStreetDialogueWindowTimeline();
            NewWindow.Animation = ActiveAnimation;
            NewWindow.SpawnFrame = KeyFrame;
            NewWindow.DeathFrame = KeyFrame + 2;
            NewWindow.IsUsed = true;
            NewWindow.DicAnimationKeyFrame.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(Vector2.Zero, true, -1));
            NewWindow.UpdateAnimationObject(KeyFrame);
            ListNewWindow.Add(NewWindow);

            return ListNewWindow;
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
            if (WindowLeft == null)
            {
                LoadWindowImages(g.GraphicsDevice);
            }

            Color Tint = Color.White * Opacity;
            float TextDepth = Math.Max(0, DrawingDepth - 0.001f);

            // The window places three images of one texture: the portrait side, a 2-pixel strip stretched under the text, then the end cap.
            DrawWindowPiece(g, WindowLeft, new Vector2(231, 555), new Vector2(462, 332), Tint);
            DrawWindowPiece(g, WindowMiddle, new Vector2(741.781f, 555), new Vector2(562, 332), Tint);
            DrawWindowPiece(g, WindowRight, new Vector2(1112.2f, 555), new Vector2(183, 332), Tint);

            ShownDialoguePage ShownPage = Animation.ShownDialogue;
            float FontScale = TextHeight / TextFont.LineSpacing;
            g.DrawString(TextFont, ShownPage.SpeakerName, Position + NamePosition, Tint, 0, Vector2.Zero, FontScale, SpriteEffects.None, TextDepth);

            int VisibleCharacters = ShownPage.VisibleCharacterCount;
            Vector2 LinePosition = Position + TextPosition;
            foreach (string TextLine in TextHelper.FitToWidth(TextFont, ShownPage.Text, Convert.ToInt32(TextWidth / FontScale)))
            {
                int VisibleLineLength = Math.Min(VisibleCharacters, TextLine.Length);
                if (VisibleLineLength > 0)
                {
                    g.DrawString(TextFont, TextLine.Substring(0, VisibleLineLength), LinePosition, Tint, 0, Vector2.Zero, FontScale, SpriteEffects.None, TextDepth);
                    VisibleCharacters -= VisibleLineLength;
                }
                LinePosition.Y += TextHeight;
            }

            if (ShownPage.IsWaitingForConfirm)
            {
                Texture2D HandImage = GetHandImage(ShownPage.ConfirmWaitFrames);
                Vector2 HandOrigin = new Vector2(HandImage.Width / 2f, HandImage.Height / 2f);
                g.Draw(HandImage, Position + HandCenter, null, Tint, 0, HandOrigin, 1, SpriteEffects.None, TextDepth);
            }
        }

        private void DrawWindowPiece(CustomSpriteBatch g, Texture2D PieceImage, Vector2 Center, Vector2 Size, Color Tint)
        {
            Vector2 PieceScale = Size / new Vector2(PieceImage.Width, PieceImage.Height);
            g.Draw(PieceImage, Position + Center - Size / 2f, null, Tint, 0, Vector2.Zero, PieceScale, SpriteEffects.None, DrawingDepth);
        }

        private Texture2D GetHandImage(double ConfirmWaitFrames)
        {
            int CycleFrame = Convert.ToInt32(Math.Floor(ConfirmWaitFrames)) % HandCycleFrames;
            if (CycleFrame < HandRaisedFrames)
            {
                return HandRaised;
            }
            if (CycleFrame < HandRaisedFrames + HandLoweredFrames)
            {
                return HandLowered;
            }
            if (CycleFrame < HandRaisedFrames + HandLoweredFrames + HandPressingFrames)
            {
                return HandPressing;
            }

            return HandLowered;
        }

        private void LoadWindowImages(GraphicsDevice Graphics)
        {
            TextFont = Animation.Content.Load<SpriteFont>("Fonts/Arial30");
            WindowLeft = LoadWindowImage(Graphics, "Left");
            WindowMiddle = LoadWindowImage(Graphics, "Middle");
            WindowRight = LoadWindowImage(Graphics, "Right");
            HandRaised = LoadWindowImage(Graphics, "Hand Raised");
            HandLowered = LoadWindowImage(Graphics, "Hand Lowered");
            HandPressing = LoadWindowImage(Graphics, "Hand Pressing");
        }

        private static Texture2D LoadWindowImage(GraphicsDevice Graphics, string ImageName)
        {
            using FileStream Image = File.OpenRead(ContentPaths.GetReadPath(Path.Combine("Content", ImageFolder + ImageName + ".png")));
            return Texture2D.FromStream(Graphics, Image, DefaultColorProcessors.PremultiplyAlpha);
        }

        public override void ReleaseResources()
        {
            if (WindowLeft == null)
            {
                return;
            }

            WindowLeft.Dispose();
            WindowMiddle.Dispose();
            WindowRight.Dispose();
            HandRaised.Dispose();
            HandLowered.Dispose();
            HandPressing.Dispose();
            WindowLeft = null;
        }

        public override void OnDeathFrame(AnimationClass ActiveAnimation)
        {
            ReleaseResources();
            base.OnDeathFrame(ActiveAnimation);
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
