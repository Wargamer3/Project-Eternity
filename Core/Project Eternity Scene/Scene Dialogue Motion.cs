using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The timeline of one dialogue page as a scene file stores it, on the frame of its dialogue and after it. Loading it gives it back to the page.
    /// </summary>
    public sealed class SceneDialogueMotion : SceneEvent
    {
        private int _Frame;
        // The dialogue's place among those of its frame.
        private int DialogueIndex;
        private int PageIndex;
        private CinematicScene Motion;

        public SceneDialogueMotion()
            : base("DialogueMotion")
        {
            Motion = new CinematicScene();
        }

        public SceneDialogueMotion(int Frame, int DialogueIndex, int PageIndex, CinematicScene Motion)
            : base("DialogueMotion")
        {
            _Frame = Frame;
            this.DialogueIndex = DialogueIndex;
            this.PageIndex = PageIndex;
            this.Motion = Motion;
        }

        public override void Load(BinaryReader BR)
        {
            DialogueIndex = BR.ReadInt32();
            PageIndex = BR.ReadInt32();
            Motion.ReadTimeline(BR, CreateMotionEventTypes());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(DialogueIndex);
            BW.Write(PageIndex);
            List<SceneEvent> ListMotionEvent = Motion.GetMotionEvents();
            ListMotionEvent.AddRange(Motion.GetCameraDissolves());
            ListMotionEvent.AddRange(Motion.GetKeySettings());
            ListMotionEvent.AddRange(Motion.GetClipTimings());
            ListMotionEvent.AddRange(Motion.GetFaceLooks());
            ListMotionEvent.AddRange(Motion.GetColorGradeTables());
            Motion.WriteTimeline(BW, ListMotionEvent);
        }

        /// <summary>
        /// Whether a page's timeline can hold that kind of event.
        /// </summary>
        public static bool CanHold(string SceneEventType)
        {
            return CreateMotionEventTypes().ContainsKey(SceneEventType);
        }

        private static Dictionary<string, SceneEvent> CreateMotionEventTypes()
        {
            SceneEvent[] ArrayMotionEvent = new SceneEvent[]
            {
                new SceneCameraCut(), new SceneCameraDissolve(), new SceneCameraPositionKey(), new SceneCameraTargetKey(), new SceneCameraLens(), new SceneCameraRoll(), new SceneCameraFollow(),
                new SceneCameraFocus(), new SceneColorGrade(), new SceneFilmLook(), new SceneAttachment(), new SceneFace(), new SceneSpeech(),
                new ScenePositionKey(), new SceneScaleKey(), new SceneRotation(), new SceneModelClip(), new SceneGesture(), new SceneAudio(), new SceneTexture(), new SceneMouthKey(),
                new SceneKeyEasing(), new SceneKeySpeed(), new SceneClipTiming(), new SceneFaceLook(), new SceneColorGradeTable()
            };
            Dictionary<string, SceneEvent> DicMotionEventByType = new Dictionary<string, SceneEvent>();
            foreach (SceneEvent MotionEvent in ArrayMotionEvent)
            {
                DicMotionEventByType.Add(MotionEvent.SceneEventType, MotionEvent);
            }

            return DicMotionEventByType;
        }

        public override SceneEvent Copy()
        {
            return new SceneDialogueMotion();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.GetDialogueOnFrame(_Frame, DialogueIndex).ListPage[PageIndex].Motion = Motion;
        }

        #region Properties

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

        #endregion
    }
}
