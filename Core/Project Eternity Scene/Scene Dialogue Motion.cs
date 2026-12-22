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
            Motion.FrameCount = BR.ReadInt32();
            Dictionary<string, SceneEvent> DicMotionEventByType = CreateMotionEventTypes();
            int EventCount = BR.ReadInt32();
            for (int E = 0; E < EventCount; E++)
            {
                SceneEvent LoadedEvent = DicMotionEventByType[BR.ReadString()].Copy();
                LoadedEvent.Frame = BR.ReadInt32();
                LoadedEvent.Load(BR);
                LoadedEvent.AddToScene(Motion);
            }

            Motion.GiveKeySettings();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(DialogueIndex);
            BW.Write(PageIndex);
            BW.Write(Motion.FrameCount);
            List<SceneEvent> ListMotionEvent = Motion.GetMotionEvents();
            ListMotionEvent.AddRange(Motion.GetKeySettings());
            ListMotionEvent.AddRange(Motion.GetClipTimings());
            BW.Write(ListMotionEvent.Count);
            foreach (SceneEvent SavedEvent in ListMotionEvent)
            {
                BW.Write(SavedEvent.SceneEventType);
                BW.Write(SavedEvent.Frame);
                SavedEvent.Save(BW);
            }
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
                new SceneCameraCut(), new SceneCameraPositionKey(), new SceneCameraTargetKey(), new SceneCameraLens(), new SceneCameraRoll(), new SceneCameraFollow(),
                new SceneCameraFocus(), new SceneColorGrade(),
                new ScenePositionKey(), new SceneScaleKey(), new SceneRotation(), new SceneModelClip(), new SceneGesture(), new SceneAudio(), new SceneTexture(), new SceneMouthKey(),
                new SceneKeyEasing(), new SceneKeySpeed(), new SceneClipTiming()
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
