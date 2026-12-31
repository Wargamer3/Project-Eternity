using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The answers the editor shows a scene through, and the scene played through them: its route. A scene shown through none is its own route.
    /// </summary>
    public sealed class SceneShownPath
    {
        private const string NameSeparator = " - ";
        // What asks for an answer, in its place.
        private const int DialoguePlace = 0;
        private const int ButtonPlace = 1;
        private readonly HashSet<SceneAnswer> SetShownAnswer;
        // The dialogue or the button each answer is one of.
        private readonly Dictionary<SceneAnswer, SceneChoice> DicQuestionByAnswer;
        // The timeline that asks for each answer, that of each dialogue, and the answer each timeline belongs to. Those of the scene belong to none.
        private readonly Dictionary<SceneAnswer, CinematicScene> DicAskingTimelineByAnswer;
        private readonly Dictionary<SceneDialogue, CinematicScene> DicTimelineByDialogue;
        private readonly Dictionary<CinematicScene, SceneAnswer> DicAnswerByTimeline;
        // The timeline whose boxes hold that of a box, and the frame of it the box starts on.
        private readonly Dictionary<CinematicScene, CinematicScene> DicHolderByTimeline;
        private readonly Dictionary<CinematicScene, int> DicStartByTimeline;
        // The answers the route goes through: those shown, and those the scene takes by itself.
        private readonly List<SceneGivenAnswer> ListGivenAnswer;
        // The names of the answers of other scenes the player is supposed to have given before this one.
        private readonly List<string> ListStoryAnswer;
        // What the game is supposed to say yes to.
        private readonly List<string> ListTrueFact;
        private readonly SceneStory Story;
        // Those the change of path under way already gave or left out: two answers that need the opposite don't change them in turn.
        private readonly HashSet<string> SetDecidedAnswer;
        private readonly HashSet<string> SetDecidedFact;
        // What the names given to its answers start with.
        public string SceneName;
        private CinematicScene _Scene;
        private CinematicScene _JoinedScene;
        private CinematicScene _Route;
        private SceneAnswer _OpenAnswer;

        public CinematicScene Scene
        {
            get
            {
                return _Scene;
            }
        }

        // The scene with its boxes one after the other, without any answer.
        public CinematicScene JoinedScene
        {
            get
            {
                return _JoinedScene;
            }
        }

        public CinematicScene Route
        {
            get
            {
                return _Route;
            }
        }

        // The answer whose box is open; null for none.
        public SceneAnswer OpenAnswer
        {
            get
            {
                return _OpenAnswer;
            }
        }

        public SceneShownPath(CinematicScene Scene)
        {
            SetShownAnswer = new HashSet<SceneAnswer>();
            DicQuestionByAnswer = new Dictionary<SceneAnswer, SceneChoice>();
            DicAskingTimelineByAnswer = new Dictionary<SceneAnswer, CinematicScene>();
            DicTimelineByDialogue = new Dictionary<SceneDialogue, CinematicScene>();
            DicAnswerByTimeline = new Dictionary<CinematicScene, SceneAnswer>();
            DicHolderByTimeline = new Dictionary<CinematicScene, CinematicScene>();
            DicStartByTimeline = new Dictionary<CinematicScene, int>();
            ListGivenAnswer = new List<SceneGivenAnswer>();
            ListStoryAnswer = new List<string>();
            ListTrueFact = new List<string>();
            Story = CreateStory();
            SetDecidedAnswer = new HashSet<string>();
            SetDecidedFact = new HashSet<string>();
            SceneName = string.Empty;
            Read(Scene);
        }

        /// <summary>
        /// The same path through the scene as it is now, to follow another one from there.
        /// </summary>
        private SceneShownPath(SceneShownPath SamePath)
        {
            SetShownAnswer = new HashSet<SceneAnswer>(SamePath.SetShownAnswer);
            DicQuestionByAnswer = SamePath.DicQuestionByAnswer;
            DicAskingTimelineByAnswer = SamePath.DicAskingTimelineByAnswer;
            DicTimelineByDialogue = SamePath.DicTimelineByDialogue;
            DicAnswerByTimeline = SamePath.DicAnswerByTimeline;
            DicHolderByTimeline = SamePath.DicHolderByTimeline;
            DicStartByTimeline = SamePath.DicStartByTimeline;
            ListGivenAnswer = new List<SceneGivenAnswer>();
            ListStoryAnswer = new List<string>(SamePath.ListStoryAnswer);
            ListTrueFact = new List<string>(SamePath.ListTrueFact);
            Story = CreateStory();
            SetDecidedAnswer = new HashSet<string>();
            SetDecidedFact = new HashSet<string>();
            SceneName = SamePath.SceneName;
            _Scene = SamePath._Scene;
            _JoinedScene = SamePath._JoinedScene;
        }

        private SceneStory CreateStory()
        {
            SceneStory ShownStory = new SceneStory(ListStoryAnswer);
            ShownStory.Facts = new SceneListedFacts(ListTrueFact);
            return ShownStory;
        }

        /// <summary>
        /// Reads the scene again after an edit. The answers it no longer has leave the path.
        /// </summary>
        public void Read(CinematicScene ReadScene)
        {
            _Scene = ReadScene;
            _JoinedScene = SceneRoute.CreateJoinedScene(ReadScene);
            DicQuestionByAnswer.Clear();
            DicAskingTimelineByAnswer.Clear();
            DicTimelineByDialogue.Clear();
            DicAnswerByTimeline.Clear();
            DicHolderByTimeline.Clear();
            DicStartByTimeline.Clear();
            foreach (CinematicScene SceneTimeline in ReadScene.GetAllTimelines())
            {
                ReadBoxes(SceneTimeline);
                foreach (SceneDialogue Dialogue in SceneTimeline.ListDialogue)
                {
                    DicTimelineByDialogue.Add(Dialogue, SceneTimeline);
                    ReadAnswers(new SceneChoice(Dialogue), SceneTimeline);
                }

                foreach (SceneButtonPrompt Prompt in SceneTimeline.ListButtonPrompt)
                {
                    // Its time goes on through the next boxes.
                    int LeftLength = GetHolder(SceneTimeline).GetLength() - GetHolderFrame(SceneTimeline, 0);
                    ReadAnswers(new SceneChoice(Prompt, LeftLength), SceneTimeline);
                }
            }

            SetShownAnswer.IntersectWith(DicQuestionByAnswer.Keys);
            if (_OpenAnswer != null && !DicQuestionByAnswer.ContainsKey(_OpenAnswer))
            {
                _OpenAnswer = null;
            }

            CreateRoute();
        }

        private void ReadAnswers(SceneChoice Question, CinematicScene AskingTimeline)
        {
            foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
            {
                DicQuestionByAnswer.Add(QuestionAnswer, Question);
                DicAskingTimelineByAnswer.Add(QuestionAnswer, AskingTimeline);
                DicAnswerByTimeline.Add(QuestionAnswer.Timeline, QuestionAnswer);
            }
        }

        // What a box holds belongs to the same answer as the box.
        private void ReadBoxes(CinematicScene HoldingTimeline)
        {
            SceneAnswer HoldingAnswer = GetAnswer(HoldingTimeline);
            int BoxStart = 0;
            foreach (SceneBox HeldBox in HoldingTimeline.ListBox)
            {
                DicHolderByTimeline.Add(HeldBox.Timeline, HoldingTimeline);
                DicStartByTimeline.Add(HeldBox.Timeline, BoxStart);
                BoxStart += HeldBox.Timeline.FrameCount;
                if (HoldingAnswer != null)
                {
                    DicAnswerByTimeline.Add(HeldBox.Timeline, HoldingAnswer);
                }
            }
        }

        private void CreateRoute()
        {
            _Route = SceneRoute.CreateShownScene(_JoinedScene, SetShownAnswer, _OpenAnswer, int.MaxValue, ListGivenAnswer, Story);
        }

        /// <summary>
        /// Whether the shown path goes through that answer. One left out further back keeps its place on the path, for when it comes back.
        /// </summary>
        public bool IsOnRoute(SceneAnswer Answer)
        {
            foreach (SceneGivenAnswer GivenAnswer in ListGivenAnswer)
            {
                if (GivenAnswer.Answer == Answer)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether that answer can be given on the shown path. One whose question the path doesn't get to counts as one that can, and nothing keeps a button from being pressed or not.
        /// </summary>
        public bool IsOffered(SceneAnswer Answer)
        {
            SceneDialogue Question = GetQuestion(Answer).Dialogue;
            if (Question == null || !Question.AsksChoice() || !Reaches(Question))
            {
                return true;
            }

            return Question.GetOfferedAnswers(GetAnswersBefore(Question), Story).Contains(Answer);
        }

        /// <summary>
        /// Whether the shown path gets to a question none of whose answers can be given.
        /// </summary>
        public bool OffersNothing(SceneDialogue Question)
        {
            return Question.GetOfferedAnswers(GetAnswersBefore(Question), Story).Count == 0;
        }

        public bool Reaches(SceneDialogue Question)
        {
            return _Route.GetRouteFrame(GetTimeline(Question), Question.Frame) >= 0;
        }

        /// <summary>
        /// The answers the route goes through before a question.
        /// </summary>
        private List<SceneGivenAnswer> GetAnswersBefore(SceneDialogue Question)
        {
            return SceneGivenAnswer.GetAnswersBefore(ListGivenAnswer, _Route.GetRouteFrame(GetTimeline(Question), Question.Frame));
        }

        public bool Holds(SceneAnswer Answer)
        {
            return DicQuestionByAnswer.ContainsKey(Answer);
        }

        public bool Holds(SceneDialogue Dialogue)
        {
            return DicTimelineByDialogue.ContainsKey(Dialogue);
        }

        public bool Holds(SceneBox Box)
        {
            return DicHolderByTimeline.ContainsKey(Box.Timeline);
        }

        public HashSet<SceneAnswer> GetShownAnswers()
        {
            return new HashSet<SceneAnswer>(SetShownAnswer);
        }

        public List<string> GetStoryAnswers()
        {
            return new List<string>(ListStoryAnswer);
        }

        /// <summary>
        /// What the game is supposed to say yes to.
        /// </summary>
        public List<string> GetTrueFacts()
        {
            return new List<string>(ListTrueFact);
        }

        /// <summary>
        /// The conditions of the scene on what isn't in it: the answers of other ones, then what the game says; once for each of those.
        /// </summary>
        public List<SceneAnswer> GetStoryConditions()
        {
            List<SceneAnswer> ListStoryCondition = new List<SceneAnswer>();
            List<SceneAnswer> ListGameCondition = new List<SceneAnswer>();
            HashSet<string> SetStoryName = new HashSet<string>();
            HashSet<string> SetFactName = new HashSet<string>();
            foreach (SceneAnswer KnownAnswer in _Scene.GetAllAnswers())
            {
                if (KnownAnswer.AsksGame())
                {
                    if (KnownAnswer.ConditionAnswer.Length > 0 && SetFactName.Add(KnownAnswer.ConditionAnswer))
                    {
                        ListGameCondition.Add(KnownAnswer);
                    }
                }
                else if (KnownAnswer.ConditionScene.Length > 0 && SetStoryName.Add(KnownAnswer.ConditionAnswer))
                {
                    ListStoryCondition.Add(KnownAnswer);
                }
            }

            ListStoryCondition.AddRange(ListGameCondition);

            return ListStoryCondition;
        }

        /// <summary>
        /// Shows the scene as if the player had given these answers of other scenes before, and the game said yes to these names; and no other one.
        /// </summary>
        public void ShowAfter(List<string> ListAnswerName, List<string> ListFactName)
        {
            ListStoryAnswer.Clear();
            ListStoryAnswer.AddRange(ListAnswerName);
            ListTrueFact.Clear();
            ListTrueFact.AddRange(ListFactName);
            CreateRoute();
            RemoveUnofferedAnswers(new HashSet<SceneAnswer>());
        }

        /// <summary>
        /// Whether a QTE is judged with a later one of its group, which shows the success or the failure for both.
        /// </summary>
        public bool IsJudgedLater(SceneButtonPrompt Prompt)
        {
            bool PassedPrompt = false;
            foreach (SceneButtonPrompt OrderedPrompt in GetButtonPrompts(GetHolder(GetAskingTimeline(Prompt.ListAnswer[0]))))
            {
                if (PassedPrompt && Prompt.Group.Length > 0 && OrderedPrompt.Group == Prompt.Group)
                {
                    return true;
                }

                PassedPrompt |= OrderedPrompt == Prompt;
            }

            return false;
        }

        /// <summary>
        /// The dialogue or the button an answer is one of. Its frames are those of the timeline that asks, and can go past its end.
        /// </summary>
        public SceneChoice GetQuestion(SceneAnswer Answer)
        {
            return DicQuestionByAnswer[Answer];
        }

        public CinematicScene GetAskingTimeline(SceneAnswer Answer)
        {
            return DicAskingTimelineByAnswer[Answer];
        }

        public CinematicScene GetTimeline(SceneDialogue Dialogue)
        {
            return DicTimelineByDialogue[Dialogue];
        }

        /// <summary>
        /// The answer a timeline belongs to; null for the scene's own.
        /// </summary>
        public SceneAnswer GetAnswer(CinematicScene Timeline)
        {
            SceneAnswer TimelineAnswer;
            DicAnswerByTimeline.TryGetValue(Timeline, out TimelineAnswer);
            return TimelineAnswer;
        }

        /// <summary>
        /// The timeline of the scene or of the answer that has a box's among its own; any other timeline stands for itself.
        /// </summary>
        public CinematicScene GetHolder(CinematicScene Timeline)
        {
            CinematicScene Holder;
            if (DicHolderByTimeline.TryGetValue(Timeline, out Holder))
            {
                return Holder;
            }

            return Timeline;
        }

        /// <summary>
        /// The frame of a timeline counted from the start of the scene, or of the answer the timeline belongs to.
        /// </summary>
        public int GetHolderFrame(CinematicScene Timeline, int TimelineFrame)
        {
            int BoxStart;
            DicStartByTimeline.TryGetValue(Timeline, out BoxStart);
            return BoxStart + TimelineFrame;
        }

        /// <summary>
        /// The frame the question of an answer is asked on, counted in the same way.
        /// </summary>
        public int GetAskedFrame(SceneAnswer Answer)
        {
            return GetHolderFrame(GetAskingTimeline(Answer), GetQuestion(Answer).AskedFrame);
        }

        /// <summary>
        /// The frame an answer is given on, counted in the same way: that of its question, or the last one of the time to press a button.
        /// </summary>
        public int GetGivenFrame(SceneAnswer Answer)
        {
            return GetHolderFrame(GetAskingTimeline(Answer), GetQuestion(Answer).Frame);
        }

        /// <summary>
        /// The frame of the route an answer is given on, or the one its question is asked on when the route doesn't go through it; -1 when it doesn't get there either.
        /// </summary>
        public int GetRouteFrame(SceneAnswer Answer)
        {
            foreach (SceneGivenAnswer GivenAnswer in ListGivenAnswer)
            {
                if (GivenAnswer.Answer == Answer)
                {
                    return GivenAnswer.Frame;
                }
            }

            return _Route.GetRouteFrame(GetAskingTimeline(Answer), GetQuestion(Answer).AskedFrame);
        }

        /// <summary>
        /// The answers to give to get to a timeline, its own included.
        /// </summary>
        public HashSet<SceneAnswer> GetAnswersTo(CinematicScene Timeline)
        {
            return new HashSet<SceneAnswer>(GetPath(GetAnswer(Timeline)));
        }

        /// <summary>
        /// An answer, the one that asks its question, and so on up to the scene. Null stands for the scene itself, with none.
        /// </summary>
        private List<SceneAnswer> GetPath(SceneAnswer Answer)
        {
            List<SceneAnswer> ListPathAnswer = new List<SceneAnswer>();
            SceneAnswer PathAnswer = Answer;
            while (PathAnswer != null)
            {
                ListPathAnswer.Add(PathAnswer);
                PathAnswer = GetAnswer(GetAskingTimeline(PathAnswer));
            }

            return ListPathAnswer;
        }

        /// <summary>
        /// Shows the scene through an answer, through those that lead to its question, and through those its condition asks for.
        /// </summary>
        public void ShowAnswer(SceneAnswer Answer)
        {
            SetDecidedAnswer.Clear();
            SetDecidedFact.Clear();
            HashSet<SceneAnswer> SetNeededAnswer = GetAnswersTo(Answer.Timeline);
            bool PathChanged = true;
            while (PathChanged)
            {
                GoThrough(SetNeededAnswer);
                PathChanged = !IsOnRoute(Answer) && RemoveExits(SetNeededAnswer);
                foreach (SceneAnswer NeededAnswer in new List<SceneAnswer>(SetNeededAnswer))
                {
                    if (!IsOffered(NeededAnswer))
                    {
                        PathChanged |= MeetCondition(NeededAnswer, SetNeededAnswer);
                    }
                }
            }

            RemoveUnofferedAnswers(SetNeededAnswer);
        }

        /// <summary>
        /// Shows the scene through an answer and gives back the frame of the route it is given on, or the one its question is asked on when the route can't go through it.
        /// </summary>
        public int ShowGivenFrame(SceneAnswer Answer)
        {
            ShowAnswer(Answer);
            int AskedFrame = ShowFrame(GetAskingTimeline(Answer), GetQuestion(Answer).AskedFrame);
            if (IsOnRoute(Answer))
            {
                return GetRouteFrame(Answer);
            }

            return AskedFrame;
        }

        private void GoThrough(HashSet<SceneAnswer> SetNeededAnswer)
        {
            foreach (SceneAnswer NeededAnswer in SetNeededAnswer)
            {
                SetShownAnswer.ExceptWith(GetQuestion(NeededAnswer).ListAnswer);
            }

            SetShownAnswer.UnionWith(SetNeededAnswer);
            CreateRoute();
        }

        /// <summary>
        /// Changes the path so that an answer can be given on it: its condition is met, and the scene takes no other one by itself instead. False when nothing changes.
        /// </summary>
        private bool MeetCondition(SceneAnswer Answer, HashSet<SceneAnswer> SetNeededAnswer)
        {
            bool PathChanged = ChangeCondition(Answer, true, SetNeededAnswer);
            foreach (SceneAnswer QuestionAnswer in GetQuestion(Answer).ListAnswer)
            {
                if (QuestionAnswer == Answer)
                {
                    if (Answer.Automatic)
                    {
                        // Those after it wait for it.
                        break;
                    }
                }
                else if (QuestionAnswer.Automatic)
                {
                    PathChanged |= ChangeCondition(QuestionAnswer, false, SetNeededAnswer);
                }
            }

            return PathChanged;
        }

        /// <summary>
        /// Gives the earlier answer a condition asks for, or leaves it out, so that the condition is met or not. A given one becomes needed too.
        /// False when nothing changes: the condition is already so, or nothing in the scene can change it.
        /// </summary>
        private bool ChangeCondition(SceneAnswer Answer, bool Met, HashSet<SceneAnswer> SetNeededAnswer)
        {
            if (Answer.Condition == SceneAnswer.Conditions.Always)
            {
                return false;
            }

            if (Answer.AsksGame())
            {
                return Decide(ListTrueFact, SetDecidedFact, Answer.ConditionAnswer, Met == (Answer.Condition == SceneAnswer.Conditions.GameSaysYes));
            }

            if (Answer.ConditionScene.Length > 0)
            {
                return Decide(ListStoryAnswer, SetDecidedAnswer, Answer.ConditionAnswer, Met == (Answer.Condition == SceneAnswer.Conditions.AnswerGiven));
            }

            if (Met == (Answer.Condition == SceneAnswer.Conditions.AnswerGiven))
            {
                foreach (SceneAnswer EarlierAnswer in GetEarlierAnswers(Answer))
                {
                    if (EarlierAnswer.Name.Length > 0 && EarlierAnswer.Name == Answer.ConditionAnswer && FitsWith(EarlierAnswer, SetNeededAnswer))
                    {
                        int NeededCount = SetNeededAnswer.Count;
                        SetNeededAnswer.UnionWith(GetPath(EarlierAnswer));
                        return SetNeededAnswer.Count > NeededCount;
                    }
                }

                return false;
            }

            bool PathChanged = false;
            foreach (SceneGivenAnswer GivenAnswer in GetAnswersBefore(GetQuestion(Answer).Dialogue))
            {
                if (GivenAnswer.Answer.Name == Answer.ConditionAnswer && !SetNeededAnswer.Contains(GivenAnswer.Answer))
                {
                    if (SetShownAnswer.Remove(GivenAnswer.Answer))
                    {
                        PathChanged = true;
                    }
                    else
                    {
                        // The scene took that one by itself.
                        PathChanged |= ChangeCondition(GivenAnswer.Answer, false, SetNeededAnswer);
                    }
                }
            }

            return PathChanged;
        }

        /// <summary>
        /// Supposes that a name belongs to the story before the scene, or doesn't. False when nothing changes: it was already so, or the opposite was decided.
        /// </summary>
        private static bool Decide(List<string> ListStoryName, HashSet<string> SetDecidedName, string StoryName, bool IsThere)
        {
            if (!SetDecidedName.Add(StoryName) || ListStoryName.Contains(StoryName) == IsThere)
            {
                return false;
            }

            if (IsThere)
            {
                ListStoryName.Add(StoryName);
            }
            else
            {
                ListStoryName.Remove(StoryName);
            }

            return true;
        }

        /// <summary>
        /// Whether an answer can be given on a path that goes through all those of a set.
        /// </summary>
        private bool FitsWith(SceneAnswer Answer, HashSet<SceneAnswer> SetNeededAnswer)
        {
            foreach (SceneAnswer PathAnswer in GetPath(Answer))
            {
                foreach (SceneAnswer QuestionAnswer in GetQuestion(PathAnswer).ListAnswer)
                {
                    if (QuestionAnswer != PathAnswer && SetNeededAnswer.Contains(QuestionAnswer))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Leaves out the answers that can't be given on the path any more, except those of a set.
        /// </summary>
        private void RemoveUnofferedAnswers(HashSet<SceneAnswer> SetKeptAnswer)
        {
            bool PathChanged = true;
            while (PathChanged)
            {
                PathChanged = false;
                foreach (SceneGivenAnswer GivenAnswer in ListGivenAnswer)
                {
                    if (!SetKeptAnswer.Contains(GivenAnswer.Answer) && !IsOffered(GivenAnswer.Answer))
                    {
                        SetShownAnswer.Remove(GivenAnswer.Answer);
                        PathChanged = true;
                        break;
                    }
                }

                if (PathChanged)
                {
                    CreateRoute();
                }
            }
        }

        /// <summary>
        /// The answers that can be given before another one.
        /// </summary>
        public List<SceneAnswer> GetEarlierAnswers(SceneAnswer Answer)
        {
            List<SceneAnswer> ListEarlierAnswer = new List<SceneAnswer>();
            foreach (SceneAnswer KnownAnswer in _Scene.GetAllAnswers())
            {
                if (ComesBefore(KnownAnswer, Answer))
                {
                    ListEarlierAnswer.Add(KnownAnswer);
                }
            }

            return ListEarlierAnswer;
        }

        /// <summary>
        /// Whether an answer leads to another one, or answers an earlier question on the way to it.
        /// </summary>
        private bool ComesBefore(SceneAnswer Answer, SceneAnswer LaterAnswer)
        {
            foreach (SceneAnswer PathAnswer in GetPath(Answer))
            {
                foreach (SceneAnswer LaterPathAnswer in GetPath(LaterAnswer))
                {
                    if (PathAnswer == LaterPathAnswer)
                    {
                        return PathAnswer == Answer && Answer != LaterAnswer;
                    }

                    if (GetHolder(GetAskingTimeline(PathAnswer)) == GetHolder(GetAskingTimeline(LaterPathAnswer)))
                    {
                        return IsGivenBefore(PathAnswer, LaterPathAnswer);
                    }
                }
            }

            return false;
        }

        // A button whose time ends on the frame of a question gets its answer after it.
        private bool IsGivenBefore(SceneAnswer Answer, SceneAnswer LaterAnswer)
        {
            int GivenFrame = GetGivenFrame(Answer);
            int LaterFrame = GetGivenFrame(LaterAnswer);
            bool AnswersButtonAfter = GetQuestion(Answer).Prompt == null && GetQuestion(LaterAnswer).Prompt != null;
            return GivenFrame < LaterFrame || (GivenFrame == LaterFrame && AnswersButtonAfter);
        }

        /// <summary>
        /// When an answer is offered, or taken by itself; empty for one always offered.
        /// </summary>
        public string GetConditionText(SceneAnswer Answer)
        {
            string ConditionText = string.Empty;
            if (Answer.Automatic)
            {
                ConditionText = "By itself";
            }

            switch (Answer.Condition)
            {
                case SceneAnswer.Conditions.AnswerGiven:
                    ConditionText += " after " + DescribeCondition(Answer);
                    break;

                case SceneAnswer.Conditions.AnswerNotGiven:
                    ConditionText += " without " + DescribeCondition(Answer);
                    break;

                case SceneAnswer.Conditions.GameSaysYes:
                    ConditionText += " if the game says yes to “" + Answer.ConditionAnswer + "”";
                    break;

                case SceneAnswer.Conditions.GameSaysNo:
                    ConditionText += " if the game says no to “" + Answer.ConditionAnswer + "”";
                    break;
            }

            if (ConditionText.StartsWith(' '))
            {
                ConditionText = "Only" + ConditionText;
            }

            return ConditionText;
        }

        /// <summary>
        /// Whether the shown path goes through another answer to the question of this one, or of one that leads to it.
        /// </summary>
        public bool IsLeftOut(SceneAnswer Answer)
        {
            foreach (SceneAnswer PathAnswer in GetPath(Answer))
            {
                foreach (SceneAnswer QuestionAnswer in GetQuestion(PathAnswer).ListAnswer)
                {
                    if (QuestionAnswer != PathAnswer && IsOnRoute(QuestionAnswer))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Whether two answers belong to the same condition: that of one asks for the other.
        /// </summary>
        public static bool AreLinked(SceneAnswer FirstAnswer, SceneAnswer SecondAnswer)
        {
            return AsksFor(FirstAnswer, SecondAnswer) || AsksFor(SecondAnswer, FirstAnswer);
        }

        private static bool AsksFor(SceneAnswer Answer, SceneAnswer EarlierAnswer)
        {
            bool AsksThisScene = Answer.Condition != SceneAnswer.Conditions.Always && !Answer.AsksGame() && Answer.ConditionScene.Length == 0;
            return AsksThisScene && EarlierAnswer.Name.Length > 0 && Answer.ConditionAnswer == EarlierAnswer.Name;
        }

        /// <summary>
        /// The text of the earlier answer a condition asks for, or its name when no earlier answer has it, or several.
        /// </summary>
        private string DescribeCondition(SceneAnswer Answer)
        {
            if (Answer.ConditionScene.Length > 0)
            {
                return DescribeStoryAnswer(Answer);
            }

            string AnswerText = string.Empty;
            int NamedCount = 0;
            foreach (SceneAnswer EarlierAnswer in GetEarlierAnswers(Answer))
            {
                if (EarlierAnswer.Name.Length > 0 && EarlierAnswer.Name == Answer.ConditionAnswer)
                {
                    AnswerText = EarlierAnswer.Text;
                    NamedCount++;
                }
            }

            if (NamedCount != 1)
            {
                AnswerText = Answer.ConditionAnswer;
            }

            return "“" + AnswerText + "”";
        }

        /// <summary>
        /// What a condition asks for outside of the scene: what the game says, or the answer of another scene with that scene. The name of its scene comes only once.
        /// </summary>
        public static string DescribeStoryAnswer(SceneAnswer Answer)
        {
            if (Answer.AsksGame())
            {
                return "the game says yes to “" + Answer.ConditionAnswer + "”";
            }

            string StorySceneName = GetSceneName(Answer.ConditionScene);
            string AnswerText = Answer.ConditionAnswer;
            if (AnswerText.StartsWith(StorySceneName + NameSeparator, StringComparison.Ordinal))
            {
                AnswerText = AnswerText.Substring(StorySceneName.Length + NameSeparator.Length);
            }

            return "“" + AnswerText + "” of " + StorySceneName;
        }

        /// <summary>
        /// The name of a scene among those of its game: its path in the folder of the game.
        /// </summary>
        public static string GetSceneName(string ScenePath)
        {
            const int GameFolderDepth = 2;
            string[] ArrayPart = Path.ChangeExtension(ScenePath, null).Split('/');
            int FirstPart = Math.Min(GameFolderDepth, ArrayPart.Length - 1);
            return string.Join("/", ArrayPart, FirstPart, ArrayPart.Length - FirstPart);
        }

        /// <summary>
        /// The name of an answer. One without any gets that of its scene with its text, that no other scene can have, and a number when another answer has it.
        /// </summary>
        public string GetAnswerName(SceneAnswer Answer)
        {
            if (Answer.Name.Length > 0)
            {
                return Answer.Name;
            }

            HashSet<string> SetName = new HashSet<string>();
            foreach (SceneAnswer KnownAnswer in DicQuestionByAnswer.Keys)
            {
                SetName.Add(KnownAnswer.Name);
            }

            string FirstName = SceneName + NameSeparator + Answer.Text;
            string NewName = FirstName;
            int NameNumber = 2;
            while (SetName.Contains(NewName))
            {
                NewName = FirstName + " " + NameNumber;
                NameNumber++;
            }

            return NewName;
        }

        /// <summary>
        /// Makes the conditions follow the answer they ask for once it has another name. Those another answer still meets under the old one stay.
        /// </summary>
        public void RenameConditions(string OldName, string NewName)
        {
            if (OldName.Length == 0 || NewName.Length == 0)
            {
                return;
            }

            foreach (SceneAnswer KnownAnswer in DicQuestionByAnswer.Keys)
            {
                if (KnownAnswer.Name == OldName)
                {
                    return;
                }
            }

            foreach (SceneAnswer KnownAnswer in DicQuestionByAnswer.Keys)
            {
                if (!KnownAnswer.AsksGame() && KnownAnswer.ConditionScene.Length == 0 && KnownAnswer.ConditionAnswer == OldName)
                {
                    KnownAnswer.ConditionAnswer = NewName;
                }
            }
        }

        /// <summary>
        /// The same path changed to go through an answer, without showing it.
        /// </summary>
        public SceneShownPath CreatePathThrough(SceneAnswer Answer)
        {
            SceneShownPath AnswerPath = new SceneShownPath(_Scene);
            AnswerPath.SetShownAnswer.UnionWith(SetShownAnswer);
            AnswerPath.ListStoryAnswer.AddRange(ListStoryAnswer);
            AnswerPath.ListTrueFact.AddRange(ListTrueFact);
            AnswerPath.ShowAnswer(Answer);
            return AnswerPath;
        }

        /// <summary>
        /// The same path without any answer to the question of that one, without showing it.
        /// </summary>
        public SceneShownPath CreatePathWithout(SceneAnswer Answer)
        {
            SceneShownPath OtherPath = new SceneShownPath(_Scene);
            OtherPath.SetShownAnswer.UnionWith(SetShownAnswer);
            OtherPath.SetShownAnswer.ExceptWith(GetQuestion(Answer).ListAnswer);
            OtherPath.ListStoryAnswer.AddRange(ListStoryAnswer);
            OtherPath.ListTrueFact.AddRange(ListTrueFact);
            OtherPath.CreateRoute();
            return OtherPath;
        }

        /// <summary>
        /// The shown route when it goes through a box, or the one it becomes once that box is selected, without selecting it.
        /// </summary>
        public CinematicScene GetRouteTo(SceneBox Box)
        {
            if (_Route.GetRouteFrame(Box.Timeline, 0) >= 0)
            {
                return _Route;
            }

            SceneShownPath BoxPath = new SceneShownPath(this);
            BoxPath.Open(GetAnswer(Box.Timeline));
            BoxPath.ShowFrame(Box.Timeline, 0);
            return BoxPath.Route;
        }

        /// <summary>
        /// Opens an answer to fill its boxes, or closes it with null. While it is open, the route goes through all its frames even if nothing happens in them.
        /// </summary>
        public void Open(SceneAnswer Answer)
        {
            _OpenAnswer = Answer;
            CreateRoute();
        }

        /// <summary>
        /// Makes the path go through a frame of a timeline, or its last one, and gives back its frame on the route.
        /// </summary>
        public int ShowFrame(CinematicScene Timeline, int RequestedFrame)
        {
            int TimelineFrame = Math.Min(RequestedFrame, Timeline.FrameCount - 1);
            SceneAnswer TimelineAnswer = GetAnswer(Timeline);
            if (TimelineAnswer != null && _Route.GetRouteFrame(Timeline, 0) < 0)
            {
                ShowAnswer(TimelineAnswer);
            }

            SetDecidedAnswer.Clear();
            SetDecidedFact.Clear();
            HashSet<SceneAnswer> SetNeededAnswer = GetAnswersTo(Timeline);
            bool PathChanged = true;
            while (PathChanged && _Route.GetRouteFrame(Timeline, TimelineFrame) < 0)
            {
                PathChanged = RemoveExits(SetNeededAnswer);
                RemoveUnofferedAnswers(SetNeededAnswer);
            }

            return Math.Max(0, _Route.GetRouteFrame(Timeline, TimelineFrame));
        }

        /// <summary>
        /// Leaves out the answers that take the player elsewhere before the rest of the scene, except those needed. False when nothing changes.
        /// </summary>
        private bool RemoveExits(HashSet<SceneAnswer> SetNeededAnswer)
        {
            bool PathChanged = false;
            foreach (SceneGivenAnswer GivenAnswer in new List<SceneGivenAnswer>(ListGivenAnswer))
            {
                SceneAnswer ExitAnswer = GivenAnswer.Answer;
                if (ExitAnswer.Destination == SceneAnswer.Destinations.ContinueScene || SetNeededAnswer.Contains(ExitAnswer))
                {
                    continue;
                }

                if (SetShownAnswer.Remove(ExitAnswer))
                {
                    PathChanged = true;
                }
                else
                {
                    // The scene took that one by itself.
                    PathChanged |= ChangeCondition(ExitAnswer, false, SetNeededAnswer);
                }
            }

            GoThrough(SetNeededAnswer);
            return PathChanged;
        }

        /// <summary>
        /// The parts of a route in the order they play, then those of what its answers play while it goes on.
        /// </summary>
        public static List<SceneShownPart> GetParts(CinematicScene Route)
        {
            List<SceneShownPart> ListShownPart = new List<SceneShownPart>();
            AddParts(ListShownPart, Route.GetRouteParts(), 0, Route.FrameCount);
            foreach (SceneLayer PlayedLayer in Route.ListLayer)
            {
                AddParts(ListShownPart, PlayedLayer.Timeline.GetRouteParts(), PlayedLayer.StartFrame, PlayedLayer.EndFrame);
            }

            return ListShownPart;
        }

        private static void AddParts(List<SceneShownPart> ListShownPart, List<SceneRoutePart> ListPart, int StartFrame, int EndFrame)
        {
            for (int P = 0; P < ListPart.Count; P++)
            {
                SceneRoutePart AddedPart = ListPart[P];
                int PartFrame = StartFrame + AddedPart.Frame;
                int PartEnd = EndFrame;
                if (P + 1 < ListPart.Count)
                {
                    PartEnd = Math.Min(EndFrame, StartFrame + ListPart[P + 1].Frame);
                }

                // The end of the scene can leave out the last boxes of what plays over it.
                if (PartFrame < PartEnd)
                {
                    ListShownPart.Add(new SceneShownPart(new SceneRoutePart(AddedPart.Timeline, AddedPart.TimelineFrame, AddedPart.StartFrame, PartFrame), PartEnd));
                }
            }
        }

        /// <summary>
        /// What an answer plays while a route goes on; null when it holds the scene, or when the route doesn't go through it.
        /// </summary>
        public static SceneLayer GetLayer(CinematicScene Route, SceneAnswer Answer)
        {
            foreach (SceneLayer PlayedLayer in Route.ListLayer)
            {
                if (PlayedLayer.Answer == Answer)
                {
                    return PlayedLayer;
                }
            }

            return null;
        }

        /// <summary>
        /// The part that takes the edits on a frame of a route: that of the open answer while it plays over the scene, or else that of the scene.
        /// </summary>
        public SceneRoutePart GetEditedPart(CinematicScene Route, int RouteFrame)
        {
            return GetPartOver(Route, _OpenAnswer, RouteFrame);
        }

        /// <summary>
        /// The part on a frame of the route that stays with a timeline: what an answer plays over the scene doesn't mix with the scene.
        /// </summary>
        public SceneRoutePart GetPartBeside(CinematicScene Timeline, int RouteFrame)
        {
            return GetPartOver(_Route, GetAnswer(Timeline), RouteFrame);
        }

        private static SceneRoutePart GetPartOver(CinematicScene Route, SceneAnswer Answer, int RouteFrame)
        {
            SceneLayer PlayedLayer = GetLayer(Route, Answer);
            if (PlayedLayer == null || !PlayedLayer.Covers(RouteFrame))
            {
                return Route.GetRoutePart(RouteFrame);
            }

            SceneRoutePart LayerPart = PlayedLayer.Timeline.GetRoutePart(RouteFrame - PlayedLayer.StartFrame);
            return new SceneRoutePart(LayerPart.Timeline, LayerPart.TimelineFrame, LayerPart.StartFrame, PlayedLayer.StartFrame + LayerPart.Frame);
        }

        /// <summary>
        /// The closest frame of the route an entry of a timeline can go to: those of an answer that plays over the scene stay in it.
        /// </summary>
        public int KeepWithTimeline(CinematicScene Timeline, int RouteFrame)
        {
            SceneLayer PlayedLayer = GetLayer(_Route, GetAnswer(Timeline));
            if (PlayedLayer == null)
            {
                return RouteFrame;
            }

            return Math.Clamp(RouteFrame, PlayedLayer.StartFrame, PlayedLayer.EndFrame - 1);
        }

        /// <summary>
        /// What the route plays before a box: the parts of the scene until then, and the boxes before it in its answer.
        /// </summary>
        public List<SceneShownPart> GetPartsBefore(CinematicScene BoxTimeline)
        {
            List<SceneShownPart> ListEarlierPart = new List<SceneShownPart>();
            SceneLayer PlayedLayer = GetLayer(_Route, GetAnswer(BoxTimeline));
            foreach (SceneRoutePart ScenePart in _Route.GetRouteParts())
            {
                if (ScenePart.Timeline == BoxTimeline)
                {
                    return ListEarlierPart;
                }

                if (PlayedLayer == null || ScenePart.Frame < PlayedLayer.StartFrame)
                {
                    ListEarlierPart.Add(new SceneShownPart(ScenePart, GetPartEnd(_Route.GetRouteParts().IndexOf(ScenePart))));
                }
            }

            if (PlayedLayer != null)
            {
                SceneShownPart LastPart = ListEarlierPart[ListEarlierPart.Count - 1];
                ListEarlierPart[ListEarlierPart.Count - 1] = new SceneShownPart(LastPart.Part, PlayedLayer.StartFrame);
                AddParts(ListEarlierPart, PlayedLayer.Timeline.GetRouteParts(), PlayedLayer.StartFrame, PlayedLayer.StartFrame + PlayedLayer.Timeline.GetRouteFrame(BoxTimeline, 0));
            }

            return ListEarlierPart;
        }

        /// <summary>
        /// The frame of a timeline shown on a route frame, or the last one shown before it.
        /// </summary>
        public int GetNearestFrame(CinematicScene Timeline, int RouteFrame)
        {
            int NearestFrame = 0;
            foreach (SceneShownPart ShownPart in GetParts(_Route))
            {
                if (ShownPart.Part.Timeline == Timeline && ShownPart.Part.Frame <= RouteFrame)
                {
                    NearestFrame = ShownPart.Part.GetTimelineFrame(Math.Min(RouteFrame, ShownPart.EndFrame - 1));
                }
            }

            return NearestFrame;
        }

        /// <summary>
        /// The frames of the route something takes that starts on a frame of a timeline and lasts that long there. The answers given meanwhile play before the rest of it;
        /// after one that leaves the scene, it goes on to the end. What starts in an answer that plays over the scene ends with it.
        /// </summary>
        public int GetRouteLength(CinematicScene Timeline, int TimelineFrame, int Length)
        {
            SceneLayer PlayedLayer = GetLayer(_Route, GetAnswer(Timeline));
            if (PlayedLayer != null)
            {
                return Math.Min(Length, PlayedLayer.EndFrame - _Route.GetRouteFrame(Timeline, TimelineFrame));
            }

            HashSet<SceneAnswer> SetEarlierAnswer = GetAnswersTo(Timeline);
            List<SceneRoutePart> ListPart = _Route.GetRouteParts();
            int RouteStart = _Route.GetRouteFrame(Timeline, TimelineFrame);
            int LeftLength = Length;
            for (int P = 0; P < ListPart.Count; P++)
            {
                int PartStart = Math.Max(RouteStart, ListPart[P].Frame);
                int PartLength = GetPartEnd(P) - PartStart;
                SceneAnswer PartAnswer = GetAnswer(ListPart[P].Timeline);
                if (PartLength <= 0 || (PartAnswer != null && !SetEarlierAnswer.Contains(PartAnswer)))
                {
                    continue;
                }

                if (LeftLength <= PartLength)
                {
                    return PartStart + LeftLength - RouteStart;
                }

                LeftLength -= PartLength;
            }

            return _Route.FrameCount - RouteStart;
        }

        /// <summary>
        /// Whether the route goes through the same boxes on the same frames as another one.
        /// </summary>
        public bool FollowsSameParts(CinematicScene OtherRoute)
        {
            List<SceneShownPart> ListPart = GetParts(_Route);
            List<SceneShownPart> ListOtherPart = GetParts(OtherRoute);
            bool SameParts = ListPart.Count == ListOtherPart.Count && _Route.FrameCount == OtherRoute.FrameCount;
            for (int P = 0; P < ListPart.Count && SameParts; P++)
            {
                SceneRoutePart Part = ListPart[P].Part;
                SceneRoutePart OtherPart = ListOtherPart[P].Part;
                bool SameFrames = Part.TimelineFrame == OtherPart.TimelineFrame && Part.Frame == OtherPart.Frame && ListPart[P].EndFrame == ListOtherPart[P].EndFrame;
                SameParts = Part.Timeline == OtherPart.Timeline && SameFrames;
            }

            return SameParts;
        }

        /// <summary>
        /// The frame of the route after the last one of a part.
        /// </summary>
        public int GetPartEnd(int PartIndex)
        {
            List<SceneRoutePart> ListPart = _Route.GetRouteParts();
            if (PartIndex + 1 < ListPart.Count)
            {
                return ListPart[PartIndex + 1].Frame;
            }

            return _Route.FrameCount;
        }

        /// <summary>
        /// Names a frame of the route: that of the scene, or that of an answer with its text.
        /// </summary>
        public string DescribeFrame(int RouteFrame)
        {
            SceneRoutePart FramePart = GetEditedPart(_Route, RouteFrame);
            SceneAnswer PartAnswer = GetAnswer(FramePart.Timeline);
            string FrameName = GetHolderFrame(FramePart.Timeline, FramePart.GetTimelineFrame(RouteFrame)).ToString();
            if (PartAnswer != null)
            {
                FrameName += " of “" + PartAnswer.Text + "”";
            }

            return FrameName;
        }

        /// <summary>
        /// The dialogues of the scene or of an answer, in the order they play. Those of its boxes come one box after the other.
        /// </summary>
        public static List<SceneDialogue> GetDialogues(CinematicScene Holder)
        {
            List<SceneDialogue> ListOrderedDialogue = new List<SceneDialogue>();
            AddDialogues(ListOrderedDialogue, Holder);
            foreach (SceneBox HeldBox in Holder.ListBox)
            {
                AddDialogues(ListOrderedDialogue, HeldBox.Timeline);
            }

            return ListOrderedDialogue;
        }

        private static void AddDialogues(List<SceneDialogue> ListOrderedDialogue, CinematicScene Timeline)
        {
            int FirstIndex = ListOrderedDialogue.Count;
            foreach (SceneDialogue Dialogue in Timeline.ListDialogue)
            {
                // Those that share a frame keep their order.
                int InsertIndex = ListOrderedDialogue.Count;
                while (InsertIndex > FirstIndex && ListOrderedDialogue[InsertIndex - 1].Frame > Dialogue.Frame)
                {
                    InsertIndex--;
                }

                ListOrderedDialogue.Insert(InsertIndex, Dialogue);
            }
        }

        /// <summary>
        /// The buttons of the scene or of an answer, in the same way.
        /// </summary>
        public static List<SceneButtonPrompt> GetButtonPrompts(CinematicScene Holder)
        {
            List<SceneButtonPrompt> ListOrderedPrompt = new List<SceneButtonPrompt>();
            AddButtonPrompts(ListOrderedPrompt, Holder);
            foreach (SceneBox HeldBox in Holder.ListBox)
            {
                AddButtonPrompts(ListOrderedPrompt, HeldBox.Timeline);
            }

            return ListOrderedPrompt;
        }

        private static void AddButtonPrompts(List<SceneButtonPrompt> ListOrderedPrompt, CinematicScene Timeline)
        {
            int FirstIndex = ListOrderedPrompt.Count;
            foreach (SceneButtonPrompt Prompt in Timeline.ListButtonPrompt)
            {
                int InsertIndex = ListOrderedPrompt.Count;
                while (InsertIndex > FirstIndex && ListOrderedPrompt[InsertIndex - 1].Frame > Prompt.Frame)
                {
                    InsertIndex--;
                }

                ListOrderedPrompt.Insert(InsertIndex, Prompt);
            }
        }

        /// <summary>
        /// The questions of the scene, of an answer or of a box, in the order they get their answer: the dialogues that have some, and the buttons.
        /// </summary>
        public List<SceneChoice> GetQuestions(CinematicScene AskingTimeline)
        {
            List<SceneChoice> ListQuestion = new List<SceneChoice>();
            foreach (SceneDialogue Dialogue in GetDialogues(AskingTimeline))
            {
                if (Dialogue.ListAnswer.Count > 0)
                {
                    ListQuestion.Add(GetQuestion(Dialogue.ListAnswer[0]));
                }
            }

            foreach (SceneButtonPrompt Prompt in GetButtonPrompts(AskingTimeline))
            {
                int InsertIndex = ListQuestion.Count;
                while (InsertIndex > 0 && IsGivenBefore(Prompt.ListAnswer[0], ListQuestion[InsertIndex - 1].ListAnswer[0]))
                {
                    InsertIndex--;
                }

                ListQuestion.Insert(InsertIndex, GetQuestion(Prompt.ListAnswer[0]));
            }

            return ListQuestion;
        }

        /// <summary>
        /// Where an answer stands, to find it again in another state of the scene: whether a dialogue or a button asks for it, the number of that one among those of the scene
        /// or the answer that holds it, and its own there. Null stands for the scene itself, at no place. Cutting a box or joining two of them changes no place.
        /// </summary>
        public List<int> GetPlace(SceneAnswer Answer)
        {
            List<int> ListPlace = new List<int>();
            SceneAnswer PathAnswer = Answer;
            while (PathAnswer != null)
            {
                SceneChoice Question = GetQuestion(PathAnswer);
                CinematicScene Holder = GetHolder(GetAskingTimeline(PathAnswer));
                ListPlace.Insert(0, Question.ListAnswer.IndexOf(PathAnswer));
                if (Question.Dialogue != null)
                {
                    ListPlace.Insert(0, GetDialogues(Holder).IndexOf(Question.Dialogue));
                    ListPlace.Insert(0, DialoguePlace);
                }
                else
                {
                    ListPlace.Insert(0, GetButtonPrompts(Holder).IndexOf(Question.Prompt));
                    ListPlace.Insert(0, ButtonPlace);
                }

                PathAnswer = GetAnswer(Holder);
            }

            return ListPlace;
        }

        /// <summary>
        /// The timeline of the answer standing at that place in a scene; the scene itself when it has none there.
        /// </summary>
        public static CinematicScene GetTimelineAt(CinematicScene ReadScene, List<int> ListPlace)
        {
            CinematicScene Timeline = ReadScene;
            for (int P = 0; P < ListPlace.Count; P += 3)
            {
                List<SceneAnswer> ListAnswer = GetAnswersAt(Timeline, ListPlace[P], ListPlace[P + 1]);
                if (ListPlace[P + 2] >= ListAnswer.Count)
                {
                    return ReadScene;
                }

                Timeline = ListAnswer[ListPlace[P + 2]].Timeline;
            }

            return Timeline;
        }

        // Those of the dialogue or the button that has that number in the scene or in an answer; none when there is no such one.
        private static List<SceneAnswer> GetAnswersAt(CinematicScene Holder, int PlaceKind, int QuestionIndex)
        {
            List<SceneDialogue> ListDialogue = GetDialogues(Holder);
            List<SceneButtonPrompt> ListPrompt = GetButtonPrompts(Holder);
            if (PlaceKind == DialoguePlace && QuestionIndex < ListDialogue.Count)
            {
                return ListDialogue[QuestionIndex].ListAnswer;
            }

            if (PlaceKind == ButtonPlace && QuestionIndex < ListPrompt.Count)
            {
                return ListPrompt[QuestionIndex].ListAnswer;
            }

            return new List<SceneAnswer>();
        }

        /// <summary>
        /// The box a timeline is that of; null for any other timeline.
        /// </summary>
        public SceneBox GetBox(CinematicScene Timeline)
        {
            foreach (SceneBox HeldBox in GetHolder(Timeline).ListBox)
            {
                if (HeldBox.Timeline == Timeline)
                {
                    return HeldBox;
                }
            }

            return null;
        }

        /// <summary>
        /// The box of another state of the scene that stands where one of this state does, and the same frame of it: a box of the same number when there are as many of them,
        /// or the one that plays at the same moment.
        /// </summary>
        public SceneBox GetSameBox(SceneBox Box, CinematicScene ReadScene, ref int Frame)
        {
            CinematicScene Holder = GetHolder(Box.Timeline);
            CinematicScene ReadHolder = GetTimelineAt(ReadScene, GetPlace(GetAnswer(Holder)));
            if (ReadHolder.ListBox.Count != Holder.ListBox.Count)
            {
                Frame = GetHolderFrame(Box.Timeline, Frame);
                return GetBoxOnFrame(ReadHolder, ref Frame);
            }

            SceneBox SameBox = ReadHolder.ListBox[Holder.ListBox.IndexOf(Box)];
            Frame = Math.Min(Frame, SameBox.Timeline.FrameCount - 1);
            return SameBox;
        }

        /// <summary>
        /// The box that plays a frame of the scene or of an answer, or its last one. The frame becomes that of the box.
        /// </summary>
        public static SceneBox GetBoxOnFrame(CinematicScene Holder, ref int Frame)
        {
            int BoxIndex = 0;
            while (BoxIndex + 1 < Holder.ListBox.Count && Frame >= Holder.ListBox[BoxIndex].Timeline.FrameCount)
            {
                Frame -= Holder.ListBox[BoxIndex].Timeline.FrameCount;
                BoxIndex++;
            }

            Frame = Math.Min(Frame, Holder.ListBox[BoxIndex].Timeline.FrameCount - 1);
            return Holder.ListBox[BoxIndex];
        }

        /// <summary>
        /// Shows another state of the scene through the answers that stand at the same places.
        /// </summary>
        public void ReadAgain(CinematicScene ReadScene)
        {
            List<int> ListOpenPlace = GetPlace(_OpenAnswer);
            List<List<int>> ListShownPlace = new List<List<int>>();
            foreach (SceneAnswer ShownAnswer in SetShownAnswer)
            {
                ListShownPlace.Add(GetPlace(ShownAnswer));
            }

            Read(ReadScene);
            _OpenAnswer = GetAnswer(GetTimelineAt(ReadScene, ListOpenPlace));
            foreach (List<int> ListPlace in ListShownPlace)
            {
                SceneAnswer FoundAnswer = GetAnswer(GetTimelineAt(ReadScene, ListPlace));
                if (FoundAnswer != null)
                {
                    SetShownAnswer.Add(FoundAnswer);
                }
            }

            CreateRoute();
        }
    }
}
