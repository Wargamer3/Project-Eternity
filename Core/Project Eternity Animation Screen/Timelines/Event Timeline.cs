using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    /// <summary>
    /// Names a moment of the animation. The game playing the animation decides what the event does.
    /// </summary>
    public class EventTimeline : CoreTimeline
    {
        private const string TimelineType = "Event";

        private string _EventName;

        public EventTimeline()
            : base(TimelineType, "New Event")
        {
            _EventName = string.Empty;
        }

        public EventTimeline(BinaryReader BR)
            : base(BR, TimelineType)
        {
            _EventName = BR.ReadString();

            int KeyFrameCount = BR.ReadInt32();
            for (int K = 0; K < KeyFrameCount; K++)
            {
                int Key = BR.ReadInt32();
                DicAnimationKeyFrame.Add(Key, new VisibleAnimationObjectKeyFrame(BR));
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new EventTimeline(BR);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_EventName);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> KeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(KeyFrame.Key);
                KeyFrame.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            EventTimeline NewEvent = new EventTimeline();
            NewEvent._EventName = _EventName;
            NewEvent.UpdateFrom(this, ActiveLayer);

            return NewEvent;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewEvent = new List<VisibleTimeline>();

            EventTimeline NewEvent = new EventTimeline();
            NewEvent.Position = new Vector2(MousePosition.X, MousePosition.Y);
            NewEvent.SpawnFrame = KeyFrame;
            NewEvent.DeathFrame = KeyFrame + 1;
            NewEvent.IsUsed = true;//Disable the spawner as the editor spawns the event manually.
            NewEvent.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(NewEvent.Position, true, -1));

            ListNewEvent.Add(NewEvent);

            return ListNewEvent;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            ActiveAnimation.OnEventTimelineSpawn(ActiveLayer, this);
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

        [Category("Event")]
        [Description("Name of the event raised when the animation reaches this timeline's spawn frame. The game playing the animation decides what it does.")]
        [DefaultValue("")]
        public string EventName
        {
            get
            {
                return _EventName;
            }
            set
            {
                _EventName = value;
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
