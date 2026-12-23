using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One answer of a dialogue as a scene file stores it, on the frame of its dialogue and after it. Loading it gives it back to the dialogue.
    /// </summary>
    public sealed class SceneDialogueAnswer : SceneEvent
    {
        public const string EventType = "DialogueAnswer";

        // An answer can hold any other kind of event, those a game adds included.
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly SceneAnswer Answer;
        private int _Frame;
        // The dialogue's place among those of its frame.
        private int DialogueIndex;

        public SceneDialogueAnswer()
            : this(new Dictionary<string, SceneEvent>())
        {
        }

        public SceneDialogueAnswer(Dictionary<string, SceneEvent> DicSceneEventByType)
            : base(EventType)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            Answer = new SceneAnswer();
        }

        public SceneDialogueAnswer(int Frame, int DialogueIndex, SceneAnswer Answer)
            : base(EventType)
        {
            DicSceneEventByType = new Dictionary<string, SceneEvent>();
            _Frame = Frame;
            this.DialogueIndex = DialogueIndex;
            this.Answer = Answer;
        }

        public override void Load(BinaryReader BR)
        {
            DialogueIndex = BR.ReadInt32();
            Answer.Text = BR.ReadString();
            Answer.Name = BR.ReadString();
            Answer.Destination = Enum.Parse<SceneAnswer.Destinations>(BR.ReadString());
            Answer.NextScenePath = BR.ReadString();
            Answer.Condition = Enum.Parse<SceneAnswer.Conditions>(BR.ReadString());
            Answer.ConditionAnswer = BR.ReadString();
            Answer.Automatic = BR.ReadBoolean();
            Answer.Timeline.ReadTimeline(BR, DicSceneEventByType);
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(DialogueIndex);
            BW.Write(Answer.Text);
            BW.Write(Answer.Name);
            BW.Write(Answer.Destination.ToString());
            BW.Write(Answer.NextScenePath);
            BW.Write(Answer.Condition.ToString());
            BW.Write(Answer.ConditionAnswer);
            BW.Write(Answer.Automatic);
            Answer.Timeline.WriteTimeline(BW, Answer.Timeline.GetHeldEvents());
        }

        /// <summary>
        /// Whether the timeline of an answer or of a box can hold that kind of event: all but those that set the stage of the whole scene.
        /// </summary>
        public static bool CanHold(string SceneEventType)
        {
            switch (SceneEventType)
            {
                case "Fog":
                case "Model":
                case "WorldModel":
                case "MouthTexture":
                case "NextScene":
                case "Section":
                    return false;

                default:
                    return true;
            }
        }

        public override SceneEvent Copy()
        {
            return new SceneDialogueAnswer(DicSceneEventByType);
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.GetDialogueOnFrame(_Frame, DialogueIndex).ListAnswer.Add(Answer);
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
