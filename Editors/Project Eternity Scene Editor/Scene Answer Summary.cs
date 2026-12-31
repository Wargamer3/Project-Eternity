using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Where an object stands and the way it faces.
    /// </summary>
    public sealed class SceneObjectPlace
    {
        public readonly Vector3 Position;
        public readonly Vector3 Front;

        public SceneObjectPlace(Vector3 Position, Vector3 Front)
        {
            this.Position = Position;
            this.Front = Front;
        }
    }

    /// <summary>
    /// Tells in a few words what an answer shows, what follows it and where it leaves the objects, compared with the other answers to its question.
    /// </summary>
    public sealed class SceneAnswerSummary
    {
        private const float SamePlaceDistance = 0.01f;
        private const float SameAngle = 1;
        // Under these an object doesn't seem to jump, or while it goes that many times less far than on the next frame of the scene.
        private const float SmallestJump = 0.05f;
        private const float SmallestTurn = 5;
        private const float FastestMove = 2;
        private readonly SceneShownPath ShownPath;
        private readonly SceneAnswerNames OtherSceneNames;
        private readonly SceneAnswer Answer;
        private readonly SceneChoice Question;
        public readonly string Length;
        public readonly string Content;
        public readonly string Next;
        public readonly string End;
        // What keeps the answer from being given, and the answers that lead to the same rest of the scene but leave something elsewhere; empty without any.
        public readonly string Warning;

        public SceneAnswerSummary(SceneShownPath ShownPath, SceneAnswerNames OtherSceneNames, SceneAnswer Answer)
        {
            this.ShownPath = ShownPath;
            this.OtherSceneNames = OtherSceneNames;
            this.Answer = Answer;
            Question = ShownPath.GetQuestion(Answer);
            Length = GetLengthText();
            Content = GetContentText();
            Next = GetNextText();
            if (Answer.PlaysWithScene())
            {
                End = GetReturnText();
                CinematicScene Route = ShownPath.CreatePathThrough(Answer).Route;
                Warning = (GetConditionWarning() + " " + GetCutWarning(Route) + GetJumpWarning(Route)).Trim();
            }
            else
            {
                End = GetEndText(GetPlaces(Answer, true, false));
                Warning = (GetConditionWarning() + " " + GetWarning()).Trim();
            }
        }

        /// <summary>
        /// The change of a key's pose under which what it moves stays where it is.
        /// </summary>
        public static float GetSmallestMove(SceneMovingKey MovingKey)
        {
            if (MovingKey is SceneRotation)
            {
                return SameAngle;
            }

            return SamePlaceDistance;
        }

        private string GetConditionWarning()
        {
            if (Question.Prompt != null && ShownPath.IsJudgedLater(Question.Prompt))
            {
                return "Never shown: the last QTE of “" + Question.Prompt.Group + "” shows the success or the failure for all of them.";
            }

            if (Question.Prompt != null)
            {
                foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
                {
                    if (ShownPath.IsOnRoute(QuestionAnswer))
                    {
                        return string.Empty;
                    }
                }

                return "The player never gets to this QTE on this path: another one is asked at that time, or an answer that shows something comes before its end.";
            }

            bool HasCondition = Answer.Condition != SceneAnswer.Conditions.Always;
            if (Answer.AsksGame() && Answer.ConditionAnswer.Length == 0)
            {
                return "Write the name the game is asked for.";
            }

            if (HasCondition && Answer.ConditionAnswer.Length == 0)
            {
                return "Choose the earlier answer it depends on.";
            }

            if (HasCondition && Answer.ConditionScene.Length > 0)
            {
                if (!OtherSceneNames.HasAnswer(Answer.ConditionScene, Answer.ConditionAnswer))
                {
                    return SceneShownPath.GetSceneName(Answer.ConditionScene) + ", as it was last saved, has no answer named “" + Answer.ConditionAnswer + "”.";
                }
            }
            else if (HasCondition && !Answer.AsksGame())
            {
                bool ConditionKnown = false;
                foreach (SceneAnswer EarlierAnswer in ShownPath.GetEarlierAnswers(Answer))
                {
                    ConditionKnown |= EarlierAnswer.Name == Answer.ConditionAnswer;
                }

                if (!ConditionKnown)
                {
                    return "No earlier answer of this scene is named “" + Answer.ConditionAnswer + "”: only a scene that leads to this one can give it.";
                }
            }

            if (!ShownPath.IsOffered(Answer))
            {
                return "Never offered on this path: its condition isn't met, or another answer plays by itself first.";
            }

            return string.Empty;
        }

        private string GetLengthText()
        {
            if (Answer.GetLength() == 0)
            {
                return "None. What follows comes at once.";
            }

            return (Answer.GetLength() / Timeline.FramesPerSeconds).ToString("0.0", CultureInfo.CurrentCulture) + " s (" + Answer.GetLength() + " frames)";
        }

        private string GetContentText()
        {
            int DialogueCount = 0;
            int QuestionCount = 0;
            int MovementCount = 0;
            int ClipCount = 0;
            int CameraChangeCount = 0;
            int ButtonCount = 0;
            int SoundCount = 0;
            int EntryCount = 0;
            foreach (SceneBox AnswerBox in Answer.Timeline.ListBox)
            {
                CinematicScene BoxTimeline = AnswerBox.Timeline;
                DialogueCount += BoxTimeline.ListDialogue.Count;
                MovementCount += BoxTimeline.ListPosition.Count + BoxTimeline.ListRotation.Count + BoxTimeline.ListScale.Count;
                ClipCount += BoxTimeline.ListModelClip.Count + BoxTimeline.ListGesture.Count;
                CameraChangeCount += BoxTimeline.ListCameraCut.Count;
                SoundCount += BoxTimeline.ListAudio.Count;
                ButtonCount += BoxTimeline.ListButtonPrompt.Count;
                foreach (SceneDialogue Dialogue in BoxTimeline.ListDialogue)
                {
                    if (Dialogue.ListAnswer.Count > 0)
                    {
                        QuestionCount++;
                    }
                }

                foreach (SceneEvent BoxEvent in BoxTimeline.GetHeldEvents())
                {
                    bool IsAnswerPart = BoxEvent is SceneDialogueAnswer || BoxEvent is SceneAnswerConditionScene || BoxEvent is SceneAnswerTiming;
                    if (!(BoxEvent is SceneDialogueMotion) && !(BoxEvent is SceneDialogueExpression) && !IsAnswerPart)
                    {
                        EntryCount++;
                    }
                }
            }

            int KnownCount = DialogueCount + MovementCount + ClipCount + CameraChangeCount + SoundCount + ButtonCount;
            List<string> ListPart = new List<string>();
            AddCount(ListPart, DialogueCount, "dialogue");
            AddCount(ListPart, QuestionCount, "question");
            AddCount(ListPart, ButtonCount, "QTE");
            AddCount(ListPart, MovementCount, "movement key");
            AddCount(ListPart, ClipCount, "character animation");
            AddCount(ListPart, CameraChangeCount, "camera change");
            AddCount(ListPart, SoundCount, "sound");
            AddCount(ListPart, EntryCount - KnownCount, "other entry");
            if (ListPart.Count == 0)
            {
                return "Nothing yet. Double-click the answer to open its first box.";
            }

            return string.Join(", ", ListPart);
        }

        private static void AddCount(List<string> ListPart, int Count, string Name)
        {
            if (Count == 1)
            {
                ListPart.Add("1 " + Name);
            }
            else if (Count > 1 && Name.EndsWith("y", StringComparison.Ordinal) && !Name.EndsWith("key", StringComparison.Ordinal))
            {
                ListPart.Add(Count + " " + Name.Substring(0, Name.Length - 1) + "ies");
            }
            else if (Count > 1)
            {
                ListPart.Add(Count + " " + Name + "s");
            }
        }

        private string GetNextText()
        {
            if (Answer.PlaysWithScene())
            {
                return "The scene goes on under it.";
            }

            if (Answer.Destination == SceneAnswer.Destinations.EndScene)
            {
                return "The scene ends.";
            }

            if (Answer.Destination == SceneAnswer.Destinations.AnotherScene)
            {
                if (Answer.NextScenePath.Length == 0)
                {
                    return "Another scene. Press “Choose scene” to name it.";
                }

                return "The scene “" + Path.GetFileNameWithoutExtension(Answer.NextScenePath) + "”.";
            }

            int ResumedFrame = ShownPath.GetGivenFrame(Answer) + 1;
            SceneAnswer AskingAnswer = ShownPath.GetAnswer(ShownPath.GetAskingTimeline(Answer));
            if (AskingAnswer != null)
            {
                return "“" + AskingAnswer.Text + "” goes on from its frame " + ResumedFrame + ".";
            }

            return "The scene goes on from its frame " + ResumedFrame + ".";
        }

        /// <summary>
        /// What happens to the objects and the animations an answer has over the scene, once it ends.
        /// </summary>
        private string GetReturnText()
        {
            SortedSet<string> SetReturningName = new SortedSet<string>(StringComparer.Ordinal);
            AddMovedObjectNames(SetReturningName, Answer);
            foreach (CinematicScene AnswerTimeline in Answer.Timeline.GetAllTimelines())
            {
                foreach (SceneModelClip AnswerClip in AnswerTimeline.ListModelClip)
                {
                    SetReturningName.Add(AnswerClip.ModelName);
                }
            }

            if (SetReturningName.Count == 0)
            {
                return "Nothing to bring back: the scene is already there.";
            }

            string ReturnText = string.Join(", ", SetReturningName);
            if (SetReturningName.Count == 1)
            {
                ReturnText += " goes back to what the scene has";
            }
            else
            {
                ReturnText += " go back to what the scene has";
            }

            if (Answer.ReturnFrames == 0)
            {
                return ReturnText + ", at once.";
            }

            return ReturnText + ", over the last " + Answer.ReturnFrames + " frames.";
        }

        /// <summary>
        /// Tells how much of the answer is never seen: nothing plays over a scene that is over.
        /// </summary>
        private string GetCutWarning(CinematicScene Route)
        {
            SceneLayer PlayedLayer = SceneShownPath.GetLayer(Route, Answer);
            if (PlayedLayer == null || PlayedLayer.EndFrame - PlayedLayer.StartFrame >= Answer.GetLength())
            {
                return string.Empty;
            }

            int ShownLength = PlayedLayer.EndFrame - PlayedLayer.StartFrame;
            return "Only " + ShownLength + " of its " + Answer.GetLength() + " frames are shown: the scene ends first. Make the scene longer, or let this play before the scene goes on.";
        }

        /// <summary>
        /// Names what is suddenly elsewhere once the answer ends and the scene shows alone again. A camera change on that frame hides it.
        /// </summary>
        private string GetJumpWarning(CinematicScene Route)
        {
            SceneLayer PlayedLayer = SceneShownPath.GetLayer(Route, Answer);
            SortedSet<string> SetObjectName = new SortedSet<string>(StringComparer.Ordinal);
            AddMovedObjectNames(SetObjectName, Answer);
            if (PlayedLayer == null || PlayedLayer.EndFrame + 1 >= Route.FrameCount || SetObjectName.Count == 0)
            {
                return string.Empty;
            }

            SceneMotion Motion = new SceneMotion(Route);
            float EndFrame = PlayedLayer.EndFrame + Motion.GetStoryOffset(PlayedLayer.EndFrame);
            SceneCameraCut EndCut = Motion.GetCameraCut(EndFrame);
            if (EndCut != null && EndCut.Frame == PlayedLayer.EndFrame)
            {
                return string.Empty;
            }

            Dictionary<string, SceneObjectPlace> DicLastPlace = GetObjectPlaces(SetObjectName, Motion, EndFrame - 1);
            Dictionary<string, SceneObjectPlace> DicScenePlace = GetObjectPlaces(SetObjectName, Motion, EndFrame);
            Dictionary<string, SceneObjectPlace> DicNextPlace = GetObjectPlaces(SetObjectName, Motion, EndFrame + 1);
            List<string> ListJumpingName = new List<string>();
            foreach (string ObjectName in SetObjectName)
            {
                // What moves fast in the scene goes as far on every frame.
                SceneObjectPlace ScenePlace = DicScenePlace[ObjectName];
                float SceneMove = Vector3.Distance(ScenePlace.Position, DicNextPlace[ObjectName].Position);
                float LastMove = Vector3.Distance(ScenePlace.Position, DicLastPlace[ObjectName].Position);
                double SceneTurn = 1 - Vector3.Dot(ScenePlace.Front, DicNextPlace[ObjectName].Front);
                double LastTurn = 1 - Vector3.Dot(ScenePlace.Front, DicLastPlace[ObjectName].Front);
                if (LastMove > SmallestJump + SceneMove * FastestMove || LastTurn > 1 - Math.Cos(MathHelper.ToRadians(SmallestTurn)) + SceneTurn * FastestMove)
                {
                    ListJumpingName.Add(ObjectName);
                }
            }

            if (ListJumpingName.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(", ", ListJumpingName) + " will jump to the place the scene has when this ends. Give “Goes back” some frames to bring it there smoothly.";
        }

        private static void AddMovedObjectNames(SortedSet<string> SetObjectName, SceneAnswer MovingAnswer)
        {
            foreach (CinematicScene AnswerTimeline in MovingAnswer.Timeline.GetAllTimelines())
            {
                foreach (SceneVectorKey PositionKey in AnswerTimeline.ListPosition)
                {
                    SetObjectName.Add(PositionKey.ObjectName);
                }

                foreach (SceneRotation RotationKey in AnswerTimeline.ListRotation)
                {
                    SetObjectName.Add(RotationKey.ObjectName);
                }
            }
        }

        /// <summary>
        /// Where an answer leaves the objects its question can move, or where they are when it is asked. RestStarted: one frame later, once the rest of the scene had its say.
        /// One that plays over the scene leaves everything where the scene has it.
        /// </summary>
        private Dictionary<string, SceneObjectPlace> GetPlaces(SceneAnswer EndedAnswer, bool AnswerPlayed, bool RestStarted)
        {
            SortedSet<string> SetObjectName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
            {
                AddMovedObjectNames(SetObjectName, QuestionAnswer);
            }

            if (SetObjectName.Count == 0)
            {
                return new Dictionary<string, SceneObjectPlace>();
            }

            if (EndedAnswer.PlaysWithScene())
            {
                CinematicScene RouteWithout = ShownPath.CreatePathWithout(EndedAnswer).Route;
                int GivenFrame = Math.Max(0, RouteWithout.GetRouteFrame(ShownPath.GetAskingTimeline(EndedAnswer), 0)) + Question.Frame;
                SceneMotion MotionWithout = new SceneMotion(RouteWithout);
                int NextFrame = Math.Min(GivenFrame + 1, RouteWithout.FrameCount - 1);
                return GetObjectPlaces(SetObjectName, MotionWithout, NextFrame + MotionWithout.GetStoryOffset(NextFrame));
            }

            SceneShownPath AnswerPath = ShownPath.CreatePathThrough(EndedAnswer);
            CinematicScene Route = AnswerPath.Route;
            int LastFrame = Math.Max(0, AnswerPath.GetRouteFrame(EndedAnswer));
            List<CinematicScene> ListAnswerTimeline = EndedAnswer.Timeline.GetAllTimelines();
            while (AnswerPlayed && LastFrame + 1 < Route.FrameCount && ListAnswerTimeline.Contains(Route.GetRoutePart(LastFrame + 1).Timeline))
            {
                LastFrame++;
            }

            if (RestStarted && LastFrame + 1 < Route.FrameCount)
            {
                LastFrame++;
            }

            SceneMotion Motion = new SceneMotion(Route);
            return GetObjectPlaces(SetObjectName, Motion, LastFrame + Motion.GetStoryOffset(LastFrame));
        }

        private Dictionary<string, SceneObjectPlace> GetObjectPlaces(SortedSet<string> SetObjectName, SceneMotion Motion, float StoryFrame)
        {
            Dictionary<string, SceneObjectPlace> DicEndByObject = new Dictionary<string, SceneObjectPlace>();
            foreach (string ObjectName in SetObjectName)
            {
                Vector3 InitialPosition = Vector3.Zero;
                float InitialYaw = 0;
                foreach (SceneModel StageModel in ShownPath.Scene.ListModel)
                {
                    if (StageModel.Name == ObjectName)
                    {
                        InitialPosition = CinematicScene.ReadVector(StageModel.PositionText, Vector3.Zero);
                        InitialYaw = StageModel.Yaw;
                    }
                }

                foreach (SceneWorldModel WorldModel in ShownPath.Scene.ListWorldModel)
                {
                    if (WorldModel.Name == ObjectName)
                    {
                        InitialPosition = CinematicScene.ReadVector(WorldModel.PreviewPosition, Vector3.Zero);
                        InitialYaw = WorldModel.PreviewYaw;
                    }
                }

                Quaternion InitialRotation = Quaternion.CreateFromAxisAngle(Vector3.Up, MathHelper.ToRadians(InitialYaw));
                Vector3 Position = Motion.GetObjectPosition(ObjectName, InitialPosition, StoryFrame);
                Vector3 Front = Vector3.Transform(Vector3.UnitZ, Motion.GetObjectRotation(ObjectName, InitialRotation, StoryFrame));
                DicEndByObject.Add(ObjectName, new SceneObjectPlace(Position, Front));
            }

            return DicEndByObject;
        }

        private static string GetEndText(Dictionary<string, SceneObjectPlace> DicEndByObject)
        {
            if (DicEndByObject.Count == 0)
            {
                return "Everything stays where it was.";
            }

            List<string> ListPart = new List<string>();
            foreach (KeyValuePair<string, SceneObjectPlace> ObjectEnd in DicEndByObject)
            {
                Vector3 Position = ObjectEnd.Value.Position;
                Vector3 Front = ObjectEnd.Value.Front;
                double Yaw = Math.Round(MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(Front.X, Front.Z))));
                ListPart.Add(ObjectEnd.Key + " at " + FormattableString.Invariant($"{Position.X:0.##}, {Position.Y:0.##}, {Position.Z:0.##}") + " turned to " + Yaw + "°");
            }

            return string.Join("; ", ListPart);
        }

        /// <summary>
        /// Two answers that go on with the same rest of the scene should leave everything at the same place, or it starts from two different ones.
        /// What the rest places by itself on its first frame doesn't matter.
        /// </summary>
        private string GetWarning()
        {
            List<string> ListPart = new List<string>();
            if (Answer.Destination != SceneAnswer.Destinations.ContinueScene)
            {
                return string.Empty;
            }

            Dictionary<string, SceneObjectPlace> DicPlaceByObject = GetPlaces(Answer, true, true);
            foreach (SceneAnswer OtherAnswer in Question.ListAnswer)
            {
                if (OtherAnswer != Answer && OtherAnswer.Destination == SceneAnswer.Destinations.ContinueScene)
                {
                    AddMovedObjects(ListPart, "“" + OtherAnswer.Text + "” leaves ", DicPlaceByObject, GetPlaces(OtherAnswer, true, true));
                }
            }

            if (Question.Dialogue != null && Question.Dialogue.CanOfferNothing())
            {
                AddMovedObjects(ListPart, "Without any answer, the scene goes on with ", DicPlaceByObject, GetPlaces(Answer, false, true));
            }

            return string.Join(" ", ListPart);
        }

        private static void AddMovedObjects(List<string> ListPart, string PartStart, Dictionary<string, SceneObjectPlace> DicEndByObject,
            Dictionary<string, SceneObjectPlace> DicOtherEndByObject)
        {
            List<string> ListObjectName = new List<string>();
            foreach (KeyValuePair<string, SceneObjectPlace> OtherEnd in DicOtherEndByObject)
            {
                if (!IsSamePlace(OtherEnd.Value, DicEndByObject[OtherEnd.Key]))
                {
                    ListObjectName.Add(OtherEnd.Key);
                }
            }

            if (ListObjectName.Count > 0)
            {
                ListPart.Add(PartStart + string.Join(", ", ListObjectName) + " at another place for the rest of the scene.");
            }
        }

        private static bool IsSamePlace(SceneObjectPlace FirstEnd, SceneObjectPlace SecondEnd)
        {
            float SharedFront = Vector3.Dot(FirstEnd.Front, SecondEnd.Front);
            return Vector3.Distance(FirstEnd.Position, SecondEnd.Position) <= SamePlaceDistance && SharedFront >= Math.Cos(MathHelper.ToRadians(SameAngle));
        }
    }
}
