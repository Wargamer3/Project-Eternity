using System;
using System.Collections.Generic;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Something the player has a limited time to do while the scene goes on: press a button, hold it, turn the stick or push it at once. Once the time is over, the scene goes on
    /// with what the success shows, or the failure. Several of them can be judged together, on the last one.
    /// Only one is asked at a time: one that starts during another is left out. The end of the scene ends it sooner, and an answer that shows something before its end takes it away.
    /// </summary>
    public sealed class SceneButtonPrompt : SceneEvent
    {
        public enum Actions { Press, Hold, Rotate, Swipe }

        public enum Buttons { Up, Down, Left, Right, Confirm, Cancel, LButton, RButton }

        public enum TurnDirections { Either, Clockwise, CounterClockwise }

        public enum SwipeDirections { Any, Up, Down, Left, Right }

        public enum Results { Pending, Success, Failure }

        public const string EventType = "ButtonPrompt";

        private const int SuccessIndex = 0;
        private const int FailureIndex = 1;

        // What the success and the failure show can hold any other kind of event, those a game adds included.
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        // Where the scene goes from there: with a success, then with a failure.
        public readonly List<SceneAnswer> ListAnswer;
        private int _Frame;
        private int _Duration = 120;
        private Actions _Action = Actions.Press;
        private Buttons _Button = Buttons.Confirm;
        private bool _UsesSecondButton;
        private Buttons _SecondButton = Buttons.Cancel;
        private int _PressCount = 1;
        private int _HoldFrames = 60;
        private int _Turns = 2;
        private TurnDirections _TurnDirection = TurnDirections.Either;
        private SwipeDirections _SwipeDirection = SwipeDirections.Any;
        private bool _GoesOnAtOnce;
        private string _Group = "";
        private int _MissesAllowed;
        private int _CenterX = 640;
        private int _CenterY = 440;
        private string _PressSoundPath = "";
        private float _PressSoundVolume = 1f;

        public SceneButtonPrompt()
            : this(new Dictionary<string, SceneEvent>())
        {
        }

        public SceneButtonPrompt(Dictionary<string, SceneEvent> DicSceneEventByType)
            : base(EventType)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            ListAnswer = new List<SceneAnswer>();
            ListAnswer.Add(new SceneAnswer());
            ListAnswer.Add(new SceneAnswer());
        }

        private SceneButtonPrompt(Dictionary<string, SceneEvent> DicSceneEventByType, List<SceneAnswer> ListAnswer)
            : base(EventType)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            this.ListAnswer = ListAnswer;
        }

        /// <summary>
        /// What the scene goes on with once the player missed that many QTEs, this one and those before it in its group.
        /// </summary>
        public SceneAnswer GetGivenAnswer(int MissCount)
        {
            if (MissCount == 0 || (_Group.Length > 0 && MissCount <= _MissesAllowed))
            {
                return ListAnswer[SuccessIndex];
            }

            return ListAnswer[FailureIndex];
        }

        /// <summary>
        /// The way the stick or the mouse has to go for a swipe: X to the right, Y down. Any way when there is none.
        /// </summary>
        public Vector2 GetSwipeVector()
        {
            switch (_SwipeDirection)
            {
                case SwipeDirections.Up:
                    return -Vector2.UnitY;

                case SwipeDirections.Down:
                    return Vector2.UnitY;

                case SwipeDirections.Left:
                    return -Vector2.UnitX;

                case SwipeDirections.Right:
                    return Vector2.UnitX;

                default:
                    return Vector2.Zero;
            }
        }

        /// <summary>
        /// The same prompt on another frame and for another time, with the same answers.
        /// </summary>
        public SceneButtonPrompt CopyTo(int CopyFrame, int CopyDuration)
        {
            SceneButtonPrompt CopiedPrompt = new SceneButtonPrompt(DicSceneEventByType, ListAnswer);
            CopiedPrompt.Frame = CopyFrame;
            CopiedPrompt.Duration = CopyDuration;
            CopiedPrompt.Action = Action;
            CopiedPrompt.Button = Button;
            CopiedPrompt.UsesSecondButton = UsesSecondButton;
            CopiedPrompt.SecondButton = SecondButton;
            CopiedPrompt.PressCount = PressCount;
            CopiedPrompt.HoldFrames = HoldFrames;
            CopiedPrompt.Turns = Turns;
            CopiedPrompt.TurnDirection = TurnDirection;
            CopiedPrompt.SwipeDirection = SwipeDirection;
            CopiedPrompt.GoesOnAtOnce = GoesOnAtOnce;
            CopiedPrompt.Group = Group;
            CopiedPrompt.MissesAllowed = MissesAllowed;
            CopiedPrompt.CenterX = CenterX;
            CopiedPrompt.CenterY = CenterY;
            CopiedPrompt.PressSoundPath = PressSoundPath;
            CopiedPrompt.PressSoundVolume = PressSoundVolume;
            return CopiedPrompt;
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            Action = Enum.Parse<Actions>(BR.ReadString());
            Button = Enum.Parse<Buttons>(BR.ReadString());
            UsesSecondButton = BR.ReadBoolean();
            SecondButton = Enum.Parse<Buttons>(BR.ReadString());
            PressCount = BR.ReadInt32();
            HoldFrames = BR.ReadInt32();
            Turns = BR.ReadInt32();
            TurnDirection = Enum.Parse<TurnDirections>(BR.ReadString());
            SwipeDirection = Enum.Parse<SwipeDirections>(BR.ReadString());
            GoesOnAtOnce = BR.ReadBoolean();
            Group = BR.ReadString();
            MissesAllowed = BR.ReadInt32();
            CenterX = BR.ReadInt32();
            CenterY = BR.ReadInt32();
            PressSoundPath = BR.ReadString();
            PressSoundVolume = BR.ReadSingle();
            foreach (SceneAnswer PromptAnswer in ListAnswer)
            {
                PromptAnswer.Load(BR, DicSceneEventByType);
            }
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(Action.ToString());
            BW.Write(Button.ToString());
            BW.Write(UsesSecondButton);
            BW.Write(SecondButton.ToString());
            BW.Write(PressCount);
            BW.Write(HoldFrames);
            BW.Write(Turns);
            BW.Write(TurnDirection.ToString());
            BW.Write(SwipeDirection.ToString());
            BW.Write(GoesOnAtOnce);
            BW.Write(Group);
            BW.Write(MissesAllowed);
            BW.Write(CenterX);
            BW.Write(CenterY);
            BW.Write(PressSoundPath);
            BW.Write(PressSoundVolume);
            foreach (SceneAnswer PromptAnswer in ListAnswer)
            {
                PromptAnswer.Save(BW);
            }
        }

        public override SceneEvent Copy()
        {
            return new SceneButtonPrompt(DicSceneEventByType);
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListButtonPrompt.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame on which the player starts being asked.")]
        [DefaultValue(0)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Action")]
        [Description("What the player has to do: press a button, once or several times, hold it, turn the stick or make circles with the mouse, or push the stick or the mouse at once.")]
        [DefaultValue(Actions.Press)]
        public Actions Action
        {
            get
            {
                return _Action;
            }
            set
            {
                _Action = value;
            }
        }

        [Category("Action")]
        [Description("Frames the player has to do it. The scene goes on during that time.")]
        [DefaultValue(120)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Press or Hold")]
        [Description("Button of the game the player has to press or to hold.")]
        [DefaultValue(Buttons.Confirm)]
        public Buttons Button
        {
            get
            {
                return _Button;
            }
            set
            {
                _Button = value;
            }
        }

        [Category("Press or Hold")]
        [Description("Whether a second button has to be down at the same time.")]
        [DefaultValue(false)]
        public bool UsesSecondButton
        {
            get
            {
                return _UsesSecondButton;
            }
            set
            {
                _UsesSecondButton = value;
            }
        }

        [Category("Press or Hold")]
        [Description("The second button, when there is one.")]
        [DefaultValue(Buttons.Cancel)]
        public Buttons SecondButton
        {
            get
            {
                return _SecondButton;
            }
            set
            {
                _SecondButton = value;
            }
        }

        [Category("Press or Hold")]
        [Description("How many times the player has to press the button in that time.")]
        [DefaultValue(1)]
        public int PressCount
        {
            get
            {
                return _PressCount;
            }
            set
            {
                _PressCount = Math.Max(1, value);
            }
        }

        [Category("Press or Hold")]
        [Description("Frames the button has to be held without letting go. Leave the player some time before and after.")]
        [DefaultValue(60)]
        public int HoldFrames
        {
            get
            {
                return _HoldFrames;
            }
            set
            {
                _HoldFrames = Math.Max(1, value);
            }
        }

        [Category("Rotate")]
        [Description("How many turns of the stick, or circles of the mouse, the player has to make in that time.")]
        [DefaultValue(2)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = Math.Max(1, value);
            }
        }

        [Category("Rotate")]
        [Description("The way to turn.")]
        [DefaultValue(TurnDirections.Either)]
        public TurnDirections TurnDirection
        {
            get
            {
                return _TurnDirection;
            }
            set
            {
                _TurnDirection = value;
            }
        }

        [Category("Swipe")]
        [Description("The way to push the stick or the mouse.")]
        [DefaultValue(SwipeDirections.Any)]
        public SwipeDirections SwipeDirection
        {
            get
            {
                return _SwipeDirection;
            }
            set
            {
                _SwipeDirection = value;
            }
        }

        [Category("Group")]
        [Description("QTEs with the same group are judged together: only the last one shows a success or a failure. Leave it empty for one that counts alone.")]
        [DefaultValue("")]
        public string Group
        {
            get
            {
                return _Group;
            }
            set
            {
                _Group = string.Empty;
                if (value != null)
                {
                    _Group = value;
                }
            }
        }

        [Category("Group")]
        [Description("How many QTEs of the group the player can miss and still succeed. Only read on the last one.")]
        [DefaultValue(0)]
        public int MissesAllowed
        {
            get
            {
                return _MissesAllowed;
            }
            set
            {
                _MissesAllowed = Math.Max(0, value);
            }
        }

        [Category("Action")]
        [Description("The success starts as soon as the player has done it: what the box has for the rest of the time isn't played. Otherwise it starts at the end of the time.")]
        [DefaultValue(false)]
        public bool GoesOnAtOnce
        {
            get
            {
                return _GoesOnAtOnce;
            }
            set
            {
                _GoesOnAtOnce = value;
            }
        }

        [Category("Display")]
        [Description("Horizontal center on the 1280 × 720 reference canvas, measured from the left.")]
        [DisplayName("Center X")]
        [DefaultValue(640)]
        public int CenterX
        {
            get
            {
                return _CenterX;
            }
            set
            {
                _CenterX = value;
            }
        }

        [Category("Display")]
        [Description("Vertical center on the 1280 × 720 reference canvas, measured from the top.")]
        [DisplayName("Center Y")]
        [DefaultValue(440)]
        public int CenterY
        {
            get
            {
                return _CenterY;
            }
            set
            {
                _CenterY = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(Selectors.SFXSelector), typeof(UITypeEditor))]
#endif
        [Category("Sound")]
        [Description("Sound played each time the player presses the right button.")]
        [DefaultValue("")]
        public string PressSoundPath
        {
            get
            {
                return _PressSoundPath;
            }
            set
            {
                _PressSoundPath = string.Empty;
                if (value != null)
                {
                    _PressSoundPath = value;
                }
            }
        }

        [Category("Sound")]
        [Description("Volume of the sound, from 0 to 1.")]
        [DefaultValue(1f)]
        public float PressSoundVolume
        {
            get
            {
                return _PressSoundVolume;
            }
            set
            {
                _PressSoundVolume = Math.Clamp(value, 0f, 1f);
            }
        }

        #endregion
    }
}
