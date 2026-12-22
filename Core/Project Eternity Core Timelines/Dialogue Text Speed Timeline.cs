using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    /// <summary>
    /// On the animation of a dialogue box, sets how fast the letters appear from its spawn frame on. The speed stays until another of these tracks replaces it.
    /// </summary>
    public class DialogueTextSpeedTimeline : CoreTimeline
    {
        private const string TimelineType = "Dialogue Text Speed";
        private const float DefaultLettersPerFrame = 0.5f;

        private readonly CinematicPlayback Owner;
        private float _LettersPerFrame = DefaultLettersPerFrame;
        private bool _ShowsSpacesAtOnce;

        public DialogueTextSpeedTimeline()
            : base(TimelineType, "Dialogue Text Speed")
        {
        }

        public DialogueTextSpeedTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private DialogueTextSpeedTimeline(BinaryReader BR, CinematicPlayback Owner)
            : base(BR, TimelineType)
        {
            this.Owner = Owner;
            _LettersPerFrame = BR.ReadSingle();
            _ShowsSpacesAtOnce = BR.ReadBoolean();

            int DicAnimationKeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < DicAnimationKeyFrameCount; K++)
            {
                DicAnimationKeyFrame.Add(BR.ReadInt32(), new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_LettersPerFrame);
            BW.Write(_ShowsSpacesAtOnce);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> ActiveKeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(ActiveKeyFrame.Key);
                ActiveKeyFrame.Value.Save(BW);
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new DialogueTextSpeedTimeline(BR, Owner);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            DialogueTextSpeedTimeline NewTextSpeed = new DialogueTextSpeedTimeline(Owner);
            NewTextSpeed._LettersPerFrame = _LettersPerFrame;
            NewTextSpeed._ShowsSpacesAtOnce = _ShowsSpacesAtOnce;
            NewTextSpeed.UpdateFrom(this, ActiveLayer);

            return NewTextSpeed;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewTextSpeed = new List<VisibleTimeline>();

            DialogueTextSpeedTimeline NewTextSpeed = new DialogueTextSpeedTimeline();
            NewTextSpeed.Position = new Vector2(MousePosition.X, MousePosition.Y);
            NewTextSpeed.SpawnFrame = KeyFrame;
            NewTextSpeed.DeathFrame = KeyFrame + 1;
            NewTextSpeed.IsUsed = true;//Disable the spawner as the editor spawns the track manually.
            NewTextSpeed.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(NewTextSpeed.Position, true, -1));

            ListNewTextSpeed.Add(NewTextSpeed);

            return ListNewTextSpeed;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            // The animation editor plays a box without a scene.
            if (Owner != null)
            {
                Owner.SetBoxTextSpeed(_LettersPerFrame, _ShowsSpacesAtOnce);
            }
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
        }

        #region Properties

        [Category("Dialogue")]
        [Description("Letters that appear on each frame, from the spawn frame of this track. 0.5 shows a letter every 2 frames; 0 shows none until the next track.")]
        [DefaultValue(DefaultLettersPerFrame)]
        public float LettersPerFrame
        {
            get
            {
                return _LettersPerFrame;
            }
            set
            {
                _LettersPerFrame = Math.Max(0, value);
            }
        }

        [Category("Dialogue")]
        [Description("Spaces and line ends appear with the letter before them, without taking time.")]
        [DefaultValue(false)]
        public bool ShowsSpacesAtOnce
        {
            get
            {
                return _ShowsSpacesAtOnce;
            }
            set
            {
                _ShowsSpacesAtOnce = value;
            }
        }

        public override int Width
        {
            get
            {
                return 32;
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
