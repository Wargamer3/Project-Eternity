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
            End = GetEndText(GetPlaces(Answer, true, false));
            Warning = (GetConditionWarning() + " " + GetWarning()).Trim();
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
            if (Question.Prompt != null)
            {
                foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
                {
                    if (ShownPath.IsOnRoute(QuestionAnswer))
                    {
                        return string.Empty;
                    }
                }

                return "The player never has to press this button on this path: another one is asked at that time, or an answer that shows something comes before its end.";
            }

            bool HasCondition = Answer.Condition != SceneAnswer.Conditions.Always;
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
            else if (HasCondition)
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
                    if (!(BoxEvent is SceneDialogueMotion) && !(BoxEvent is SceneDialogueExpression) && !(BoxEvent is SceneDialogueAnswer) && !(BoxEvent is SceneAnswerConditionScene))
                    {
                        EntryCount++;
                    }
                }
            }

            int KnownCount = DialogueCount + MovementCount + ClipCount + CameraChangeCount + SoundCount + ButtonCount;
            List<string> ListPart = new List<string>();
            AddCount(ListPart, DialogueCount, "dialogue");
            AddCount(ListPart, QuestionCount, "question");
            AddCount(ListPart, ButtonCount, "button");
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
        /// The names of the objects that an answer to the question moves or turns.
        /// </summary>
        private SortedSet<string> GetMovedObjectNames()
        {
            SortedSet<string> SetObjectName = new SortedSet<string>(StringComparer.Ordinal);
            foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
            {
                foreach (CinematicScene AnswerTimeline in QuestionAnswer.Timeline.GetAllTimelines())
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

            return SetObjectName;
        }

        /// <summary>
        /// Where an answer leaves the objects its question can move, or where they are when it is asked. RestStarted: one frame later, once the rest of the scene had its say.
        /// </summary>
        private Dictionary<string, SceneObjectPlace> GetPlaces(SceneAnswer EndedAnswer, bool AnswerPlayed, bool RestStarted)
        {
            Dictionary<string, SceneObjectPlace> DicEndByObject = new Dictionary<string, SceneObjectPlace>();
            SortedSet<string> SetObjectName = GetMovedObjectNames();
            if (SetObjectName.Count == 0)
            {
                return DicEndByObject;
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
            float StoryFrame = LastFrame + Motion.GetStoryOffset(LastFrame);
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
