using System;
using System.Collections.Generic;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A button the player has a limited time to press while the scene goes on. Once the time is over, the scene goes on with what the success shows, or the failure.
    /// Only one is asked at a time: one that starts during another is left out. The end of the scene ends it sooner, and an answer that shows something before its end takes it away.
    /// </summary>
    public sealed class SceneButtonPrompt : SceneEvent
    {
        public enum Buttons { Up, Down, Left, Right, Confirm, Cancel, LButton, RButton }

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
        private Buttons _Button = Buttons.Confirm;
        private int _PressCount = 1;
        private bool _GoesOnAtOnce;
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
        /// The answer the scene goes on with once the player has pressed the button that many times.
        /// </summary>
        public SceneAnswer GetGivenAnswer(int PressedCount)
        {
            if (PressedCount >= _PressCount)
            {
                return ListAnswer[SuccessIndex];
            }

            return ListAnswer[FailureIndex];
        }

        /// <summary>
        /// The same prompt on another frame and for another time, with the same answers.
        /// </summary>
        public SceneButtonPrompt CopyTo(int CopyFrame, int CopyDuration)
        {
            SceneButtonPrompt CopiedPrompt = new SceneButtonPrompt(DicSceneEventByType, ListAnswer);
            CopiedPrompt.Frame = CopyFrame;
            CopiedPrompt.Duration = CopyDuration;
            CopiedPrompt.Button = Button;
            CopiedPrompt.PressCount = PressCount;
            CopiedPrompt.GoesOnAtOnce = GoesOnAtOnce;
            CopiedPrompt.CenterX = CenterX;
            CopiedPrompt.CenterY = CenterY;
            CopiedPrompt.PressSoundPath = PressSoundPath;
            CopiedPrompt.PressSoundVolume = PressSoundVolume;
            return CopiedPrompt;
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            Button = Enum.Parse<Buttons>(BR.ReadString());
            PressCount = BR.ReadInt32();
            GoesOnAtOnce = BR.ReadBoolean();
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
            BW.Write(Button.ToString());
            BW.Write(PressCount);
            BW.Write(GoesOnAtOnce);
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
        [Description("Frame on which the player starts being asked for the button.")]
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

        [Category("Button")]
        [Description("Frames the player has to press the button. The scene goes on during that time.")]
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

        [Category("Button")]
        [Description("Button of the game the player has to press.")]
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

        [Category("Button")]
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
                _PressCount = value;
            }
        }

        [Category("Button")]
        [Description("The success starts as soon as the button is pressed enough: what the box has for the rest of the time isn't played. Otherwise it starts at the end of the time.")]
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
