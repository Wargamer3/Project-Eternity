using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One answer the player can give to a dialogue: its text, what it shows, and where the scene goes from there.
    /// </summary>
    public sealed class SceneAnswer
    {
        public enum Destinations { ContinueScene, AnotherScene, EndScene }

        public enum Conditions { Always, AnswerGiven, AnswerNotGiven, GameSaysYes, GameSaysNo }

        public enum Moments { BeforeSceneGoesOn, WhileSceneGoesOn }

        private string _Text = "";
        private string _Name = "";
        private Destinations _Destination = Destinations.ContinueScene;
        private string _NextScenePath = "";
        private Moments _Moment = Moments.BeforeSceneGoesOn;
        private int _ReturnFrames;
        private Conditions _Condition = Conditions.Always;
        private string _ConditionAnswer = "";
        private string _ConditionScene = "";
        private bool _Automatic;
        // What plays once the answer is chosen, counted from the frame after the question. Its dialogues can ask something too.
        public CinematicScene Timeline;

        public SceneAnswer()
        {
            Timeline = new CinematicScene();
            Timeline.FrameCount = 120;
        }

        /// <summary>
        /// Whether the scene goes on under what the answer shows. An answer that leaves the scene has nothing to play over.
        /// </summary>
        public bool PlaysWithScene()
        {
            return _Moment == Moments.WhileSceneGoesOn && _Destination == Destinations.ContinueScene;
        }

        /// <summary>
        /// The frames the answer lasts; none while it shows nothing.
        /// </summary>
        public int GetLength()
        {
            if (Timeline.IsEmpty())
            {
                return 0;
            }

            return Timeline.GetLength();
        }

        /// <summary>
        /// Whether the condition asks the game, and not for an answer.
        /// </summary>
        public bool AsksGame()
        {
            return _Condition == Conditions.GameSaysYes || _Condition == Conditions.GameSaysNo;
        }

        /// <summary>
        /// Whether the answers given so far, those remembered from the scenes played before, and what the game says let this one be given.
        /// </summary>
        public bool IsOffered(List<SceneGivenAnswer> ListGivenAnswer, SceneStory Story)
        {
            if (_Condition == Conditions.Always)
            {
                return true;
            }

            if (AsksGame())
            {
                return Story.IsTrue(_ConditionAnswer) == (_Condition == Conditions.GameSaysYes);
            }

            // An answer remembered from an earlier time in this very scene doesn't count: its questions are asked again.
            bool ConditionGiven = _ConditionScene.Length > 0 && Story.HasAnswer(_ConditionAnswer);
            foreach (SceneGivenAnswer GivenAnswer in ListGivenAnswer)
            {
                // An answer without a name is never asked for.
                ConditionGiven |= GivenAnswer.Answer.Name.Length > 0 && GivenAnswer.Answer.Name == _ConditionAnswer;
            }

            return ConditionGiven == (_Condition == Conditions.AnswerGiven);
        }

        public void Load(BinaryReader BR, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            Text = BR.ReadString();
            Name = BR.ReadString();
            Destination = Enum.Parse<Destinations>(BR.ReadString());
            NextScenePath = BR.ReadString();
            Condition = Enum.Parse<Conditions>(BR.ReadString());
            ConditionAnswer = BR.ReadString();
            Automatic = BR.ReadBoolean();
            Timeline.ReadTimeline(BR, DicSceneEventByType);
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Text);
            BW.Write(Name);
            BW.Write(Destination.ToString());
            BW.Write(NextScenePath);
            BW.Write(Condition.ToString());
            BW.Write(ConditionAnswer);
            BW.Write(Automatic);
            Timeline.WriteTimeline(BW, Timeline.GetHeldEvents());
        }

        #region Properties

        [Category("Answer")]
        [Description("What the player reads in the list of answers. An answer the scene takes by itself only shows it in the editor.")]
        [DefaultValue("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = string.Empty;
                if (value != null)
                {
                    _Text = value;
                }
            }
        }

        [Category("Answer")]
        [Description("Name the game receives when this answer is given, and the one the conditions of later answers ask for, in this scene or another one. Leave it empty when nothing has to remember it.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Answer")]
        [Description("Where the scene goes once the answer has played: on from the dialogue, to another scene, or nowhere.")]
        [DefaultValue(Destinations.ContinueScene)]
        public Destinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        [Category("Answer")]
        [Description("Content-relative path of the scene the answer goes to when its destination is Another Scene.")]
        [DefaultValue("")]
        public string NextScenePath
        {
            get
            {
                return _NextScenePath;
            }
            set
            {
                _NextScenePath = string.Empty;
                if (value != null)
                {
                    _NextScenePath = value;
                }
            }
        }

        [Category("Answer")]
        [Description("Whether the scene waits for what the answer shows, or goes on under it. What goes on can't last longer than the scene, and only changes what the boxes of the answer hold.")]
        [DefaultValue(Moments.BeforeSceneGoesOn)]
        public Moments Moment
        {
            get
            {
                return _Moment;
            }
            set
            {
                _Moment = value;
            }
        }

        [Category("Answer")]
        [Description("Frames taken at the end of what plays while the scene goes on to bring everything back to where the scene has it. At 0 it goes back at once.")]
        [DefaultValue(0)]
        public int ReturnFrames
        {
            get
            {
                return _ReturnFrames;
            }
            set
            {
                _ReturnFrames = Math.Max(0, value);
            }
        }

        [Category("Condition")]
        [Description("When the answer is offered: always, only if an earlier answer was given or wasn't, or only if the game says yes or no.")]
        [DefaultValue(Conditions.Always)]
        public Conditions Condition
        {
            get
            {
                return _Condition;
            }
            set
            {
                _Condition = value;
            }
        }

        [Category("Condition")]
        [Description("Name of the earlier answer the condition asks for, or of what the game is asked.")]
        [DefaultValue("")]
        public string ConditionAnswer
        {
            get
            {
                return _ConditionAnswer;
            }
            set
            {
                _ConditionAnswer = string.Empty;
                if (value != null)
                {
                    _ConditionAnswer = value;
                }
            }
        }

        [Category("Condition")]
        [Description("Content-relative path of the scene the earlier answer belongs to. Empty when this scene asks for it.")]
        [DefaultValue("")]
        public string ConditionScene
        {
            get
            {
                return _ConditionScene;
            }
            set
            {
                _ConditionScene = string.Empty;
                if (value != null)
                {
                    _ConditionScene = value;
                }
            }
        }

        [Category("Condition")]
        [Description("The scene takes the answer by itself as soon as its condition allows it, and asks the player nothing.")]
        [DefaultValue(false)]
        public bool Automatic
        {
            get
            {
                return _Automatic;
            }
            set
            {
                _Automatic = value;
            }
        }

        #endregion
    }
}
