using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Splits a scene written on a single timeline into boxes that play the same: one for each frame the scene waits on, and one for what plays between two of them.
    /// A cue goes in the box it starts in, even when it ends in a later one. A movement stays in its box: one that goes past a border gets a key on each side of it.
    /// A scene that is split doesn't change; the boxes hold copies. It also cuts a box in two and joins two of them.
    /// </summary>
    public sealed class SceneBoxSplitter
    {
        // How far from a key its speed is measured, in frames and in parts of the movement: a short turn changes speed too much for a longer look.
        private const float MeasuredFrames = 4;
        private const float MeasuredParts = 8;
        private const float SmallestMove = 0.000001f;
        // The frame, among those of the timeline, that stands for everything played before it.
        private const int FrameBeforeTimeline = -1;

        private readonly CinematicScene Timeline;
        // The scene that plays through the timeline, and its frame on which the timeline starts.
        private readonly CinematicScene Route;
        private readonly int RouteFrame;
        private readonly SceneMotion Motion;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly HashSet<int> SetWaitFrame;
        private readonly List<int> ListBoxStart;
        // The objects and cameras moved by the pages of the dialogues the timeline waits on, and by their answers that go on with it, by the frame of the dialogue.
        // The timeline moves them on from where those left them.
        private readonly Dictionary<int, HashSet<string>> DicPageTrackByFrame;
        private readonly Dictionary<int, HashSet<string>> DicAnswerTrackByFrame;

        private SceneBoxSplitter(CinematicScene Timeline, CinematicScene Route, int RouteFrame, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            this.Timeline = Timeline;
            this.Route = Route;
            this.RouteFrame = RouteFrame;
            this.DicSceneEventByType = DicSceneEventByType;
            Motion = new SceneMotion(Route);
            SetWaitFrame = new HashSet<int>();
            ListBoxStart = new List<int>();
            DicPageTrackByFrame = new Dictionary<int, HashSet<string>>();
            DicAnswerTrackByFrame = new Dictionary<int, HashSet<string>>();
            ListBoxStart.Add(0);
            AddWaits();
            AddTracksAnsweredBefore();
            AddTracksMovedByPrompts();
        }

        /// <summary>
        /// The scene in boxes, its answers too, on the same stage; the scene itself when it already has boxes.
        /// </summary>
        public static CinematicScene CreateBoxedScene(CinematicScene Scene)
        {
            if (Scene.ListBox.Count > 0)
            {
                return Scene;
            }

            CinematicScene BoxedScene = SceneRoute.CreateRoute(Scene);
            BoxedScene.NextScene = Scene.NextScene;
            SceneBoxSplitter SceneSplitter = new SceneBoxSplitter(Scene, Scene, 0, CinematicScene.LoadAllSceneEvents());
            SceneSplitter.SplitTimeline(BoxedScene);
            return BoxedScene;
        }

        /// <summary>
        /// Cuts a box of the scene in two, the second one starting on that frame of the box. The first one keeps the name.
        /// </summary>
        public static void CutBox(CinematicScene Scene, SceneBox CutBox, int Frame)
        {
            SceneBoxSplitter BoxSplitter = CreateBoxSplitter(Scene, CutBox);
            BoxSplitter.ListBoxStart.Add(Frame);
            CinematicScene PartTimeline = new CinematicScene();
            BoxSplitter.AddBoxes(CutBox.Timeline, PartTimeline);
            PartTimeline.ListBox[0].Name = CutBox.Name;
            List<SceneBox> ListHoldingBox = Scene.GetHoldingTimeline(CutBox).ListBox;
            int BoxIndex = ListHoldingBox.IndexOf(CutBox);
            ListHoldingBox.RemoveAt(BoxIndex);
            ListHoldingBox.InsertRange(BoxIndex, PartTimeline.ListBox);
        }

        /// <summary>
        /// Adds the next box of the scene at the end of a box, which keeps its name or takes that of the other one.
        /// </summary>
        public static void JoinNextBox(CinematicScene Scene, SceneBox JoinedBox)
        {
            List<SceneBox> ListHoldingBox = Scene.GetHoldingTimeline(JoinedBox).ListBox;
            SceneBox NextBox = ListHoldingBox[ListHoldingBox.IndexOf(JoinedBox) + 1];
            CreateBoxSplitter(Scene, JoinedBox).HoldMovements(JoinedBox.Timeline, NextBox.Timeline);
            foreach (SceneEvent NextCue in GetCues(NextBox.Timeline))
            {
                MoveCue(NextCue, JoinedBox.Timeline.FrameCount);
                NextCue.AddToScene(JoinedBox.Timeline);
            }

            JoinedBox.Timeline.FrameCount += NextBox.Timeline.FrameCount;
            if (JoinedBox.Name.Length == 0)
            {
                JoinedBox.Name = NextBox.Name;
            }

            ListHoldingBox.Remove(NextBox);
        }

        private static SceneBoxSplitter CreateBoxSplitter(CinematicScene Scene, SceneBox SplitBox)
        {
            Dictionary<string, SceneEvent> DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            CinematicScene BoxRoute = SceneRoute.CreateRouteTo(Scene, SplitBox.Timeline);
            int BoxRouteFrame = BoxRoute.GetRouteFrame(SplitBox.Timeline, 0);
            // The movements are followed on a copy, since the keys of the box change.
            CinematicScene FollowedTimeline = CreateCopy(SplitBox.Timeline, DicSceneEventByType);
            ReplaceTimeline(BoxRoute.ListRoutePart, SplitBox.Timeline, FollowedTimeline);
            foreach (SceneLayer PlayedLayer in BoxRoute.ListLayer)
            {
                ReplaceTimeline(PlayedLayer.Timeline.ListRoutePart, SplitBox.Timeline, FollowedTimeline);
            }

            return new SceneBoxSplitter(FollowedTimeline, BoxRoute, BoxRouteFrame, DicSceneEventByType);
        }

        private static void ReplaceTimeline(List<SceneRoutePart> ListRoutePart, CinematicScene Timeline, CinematicScene NewTimeline)
        {
            for (int P = 0; P < ListRoutePart.Count; P++)
            {
                SceneRoutePart PlayedPart = ListRoutePart[P];
                if (PlayedPart.Timeline == Timeline)
                {
                    ListRoutePart[P] = new SceneRoutePart(NewTimeline, PlayedPart.TimelineFrame, PlayedPart.StartFrame, PlayedPart.Frame);
                }
            }
        }

        private void AddWaits()
        {
            foreach (SceneDialogue Dialogue in Timeline.GetShownDialogues())
            {
                if (!Dialogue.WaitForConfirm)
                {
                    continue;
                }

                SetWaitFrame.Add(Dialogue.Frame);
                foreach (SceneDialoguePage Page in Dialogue.ListPage)
                {
                    if (Page.HasMotion())
                    {
                        AddMovedTracks(DicPageTrackByFrame, Dialogue.Frame, Page.Motion);
                    }
                }

                foreach (SceneAnswer DialogueAnswer in Dialogue.ListAnswer)
                {
                    if (DialogueAnswer.Destination == SceneAnswer.Destinations.ContinueScene && !DialogueAnswer.PlaysWithScene())
                    {
                        AddMovedTracks(DicAnswerTrackByFrame, Dialogue.Frame, DialogueAnswer.Timeline);
                    }
                }
            }

            foreach (SceneSignalWait SignalWait in Timeline.ListSignalWait)
            {
                if (SignalWait.SignalName.Length > 0)
                {
                    SetWaitFrame.Add(SignalWait.Frame);
                }
            }
        }

        private static void AddMovedTracks(Dictionary<int, HashSet<string>> DicTrackByFrame, int DialogueFrame, CinematicScene MovingTimeline)
        {
            HashSet<string> SetMovedTrack;
            if (!DicTrackByFrame.TryGetValue(DialogueFrame, out SetMovedTrack))
            {
                SetMovedTrack = new HashSet<string>();
                DicTrackByFrame.Add(DialogueFrame, SetMovedTrack);
            }

            foreach (CinematicScene HeldTimeline in MovingTimeline.GetAllTimelines())
            {
                foreach (SceneMovingKey MovingKey in HeldTimeline.GetMovingKeys())
                {
                    SetMovedTrack.Add(GetTrackName(MovingKey));
                }
            }
        }

        // An answer given earlier can have left an object somewhere else than the scene that plays through the timeline.
        private void AddTracksAnsweredBefore()
        {
            HashSet<CinematicScene> SetPlayedTimeline = GetPlayedTimelines();
            foreach (SceneDialogue Dialogue in Route.GetShownDialogues())
            {
                if (Dialogue.Frame >= RouteFrame || !Dialogue.WaitForConfirm || HasPlayedAnswer(Dialogue.ListAnswer, SetPlayedTimeline))
                {
                    continue;
                }

                foreach (SceneAnswer DialogueAnswer in Dialogue.ListAnswer)
                {
                    if (DialogueAnswer.Destination == SceneAnswer.Destinations.ContinueScene && !DialogueAnswer.PlaysWithScene())
                    {
                        AddMovedTracks(DicAnswerTrackByFrame, FrameBeforeTimeline, DialogueAnswer.Timeline);
                    }
                }
            }
        }

        // The time of a button can end in this timeline or before it. The scene goes on from where the success or the failure left the objects.
        private void AddTracksMovedByPrompts()
        {
            HashSet<CinematicScene> SetPlayedTimeline = GetPlayedTimelines();
            foreach (SceneChoice PromptChoice in Route.GetPromptChoices())
            {
                int LeftFrame = Math.Max(PromptChoice.Frame - RouteFrame, FrameBeforeTimeline);
                if (LeftFrame >= Timeline.FrameCount || HasPlayedAnswer(PromptChoice.ListAnswer, SetPlayedTimeline))
                {
                    continue;
                }

                foreach (SceneAnswer PromptAnswer in PromptChoice.ListAnswer)
                {
                    if (PromptAnswer.Destination == SceneAnswer.Destinations.ContinueScene && !PromptAnswer.PlaysWithScene())
                    {
                        AddMovedTracks(DicAnswerTrackByFrame, LeftFrame, PromptAnswer.Timeline);
                    }
                }
            }
        }

        private HashSet<CinematicScene> GetPlayedTimelines()
        {
            HashSet<CinematicScene> SetPlayedTimeline = new HashSet<CinematicScene>();
            foreach (SceneRoutePart PlayedPart in Route.GetRouteParts())
            {
                SetPlayedTimeline.Add(PlayedPart.Timeline);
            }

            foreach (SceneLayer PlayedLayer in Route.ListLayer)
            {
                foreach (SceneRoutePart LayerPart in PlayedLayer.Timeline.GetRouteParts())
                {
                    SetPlayedTimeline.Add(LayerPart.Timeline);
                }
            }

            return SetPlayedTimeline;
        }

        private static bool HasPlayedAnswer(List<SceneAnswer> ListAnswer, HashSet<CinematicScene> SetPlayedTimeline)
        {
            foreach (SceneAnswer GivenAnswer in ListAnswer)
            {
                if (SetPlayedTimeline.Overlaps(GivenAnswer.Timeline.GetAllTimelines()))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsMovedOn(Dictionary<int, HashSet<string>> DicTrackByFrame, int DialogueFrame, SceneMovingKey TrackKey)
        {
            HashSet<string> SetMovedTrack;
            return DicTrackByFrame.TryGetValue(DialogueFrame, out SetMovedTrack) && SetMovedTrack.Contains(GetTrackName(TrackKey));
        }

        private static bool IsMovedBefore(Dictionary<int, HashSet<string>> DicTrackByFrame, SceneMovingKey TrackKey)
        {
            foreach (int DialogueFrame in DicTrackByFrame.Keys)
            {
                if (DialogueFrame < TrackKey.Frame && IsMovedOn(DicTrackByFrame, DialogueFrame, TrackKey))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetTrackName(SceneMovingKey MovingKey)
        {
            return MovingKey.SceneEventType + "\n" + MovingKey.GetMovedName();
        }

        private void AddBoxStarts()
        {
            SortedSet<int> SetBoxStart = new SortedSet<int>();
            foreach (int WaitFrame in SetWaitFrame)
            {
                SetBoxStart.Add(WaitFrame);
                SetBoxStart.Add(WaitFrame + 1);
            }

            foreach (int BoxStart in SetBoxStart)
            {
                if (BoxStart > 0 && BoxStart < Timeline.FrameCount)
                {
                    ListBoxStart.Add(BoxStart);
                }
            }
        }

        private int GetBoxIndex(int Frame)
        {
            int BoxIndex = ListBoxStart.Count - 1;
            while (BoxIndex > 0 && ListBoxStart[BoxIndex] > Frame)
            {
                BoxIndex--;
            }

            return BoxIndex;
        }

        /// <summary>
        /// Fills another timeline with the boxes of the whole one and of its answers.
        /// </summary>
        private void SplitTimeline(CinematicScene BoxedTimeline)
        {
            AddBoxStarts();
            BoxedTimeline.FrameCount = Timeline.FrameCount;
            CinematicScene CopiedTimeline = CreateCopy(Timeline, DicSceneEventByType);
            // The boxes take the dialogues and the buttons.
            List<SceneDialogue> ListCopiedDialogue = new List<SceneDialogue>(CopiedTimeline.ListDialogue);
            List<SceneButtonPrompt> ListCopiedPrompt = new List<SceneButtonPrompt>(CopiedTimeline.ListButtonPrompt);
            AddBoxes(CopiedTimeline, BoxedTimeline);
            for (int D = 0; D < Timeline.ListDialogue.Count; D++)
            {
                SceneDialogue AskingDialogue = Timeline.ListDialogue[D];
                SplitAnswers(new SceneChoice(AskingDialogue.CopyTo(RouteFrame + AskingDialogue.Frame)), ListCopiedDialogue[D].ListAnswer);
            }

            for (int P = 0; P < Timeline.ListButtonPrompt.Count; P++)
            {
                SceneButtonPrompt AskingPrompt = Timeline.ListButtonPrompt[P];
                SplitAnswers(Route.GetPromptChoice(AskingPrompt.CopyTo(RouteFrame + AskingPrompt.Frame, AskingPrompt.Duration)), ListCopiedPrompt[P].ListAnswer);
            }
        }

        /// <summary>
        /// Gives the cues of a timeline to boxes that play them one after the other.
        /// </summary>
        private void AddBoxes(CinematicScene GivenTimeline, CinematicScene BoxedTimeline)
        {
            SplitMovements(GivenTimeline);
            for (int B = 0; B < ListBoxStart.Count; B++)
            {
                int BoxEnd = Timeline.FrameCount;
                if (B + 1 < ListBoxStart.Count)
                {
                    BoxEnd = ListBoxStart[B + 1];
                }

                SceneBox CreatedBox = new SceneBox(DicSceneEventByType);
                CreatedBox.Timeline.FrameCount = BoxEnd - ListBoxStart[B];
                BoxedTimeline.ListBox.Add(CreatedBox);
            }

            foreach (SceneEvent GivenCue in GetCues(GivenTimeline))
            {
                int BoxIndex = GetBoxIndex(GivenCue.Frame);
                MoveCue(GivenCue, -ListBoxStart[BoxIndex]);
                GivenCue.AddToScene(BoxedTimeline.ListBox[BoxIndex].Timeline);
            }
        }

        private static CinematicScene CreateCopy(CinematicScene Timeline, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            using MemoryStream TimelineStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(TimelineStream);
            using BinaryReader BR = new BinaryReader(TimelineStream);
            Timeline.WriteTimeline(BW, Timeline.GetHeldEvents());
            TimelineStream.Position = 0;
            CinematicScene CopiedTimeline = new CinematicScene();
            CopiedTimeline.ReadTimeline(BR, DicSceneEventByType);
            return CopiedTimeline;
        }

        /// <summary>
        /// Everything a box holds.
        /// </summary>
        private static List<SceneEvent> GetCues(CinematicScene CueTimeline)
        {
            List<SceneEvent> ListCue = new List<SceneEvent>(CueTimeline.GetOwnMovingKeys());
            ListCue.AddRange(CueTimeline.ListCameraCut);
            ListCue.AddRange(CueTimeline.ListDialogue);
            ListCue.AddRange(CueTimeline.ListButtonPrompt);
            ListCue.AddRange(CueTimeline.GetSimpleCues());
            ListCue.AddRange(CueTimeline.ListModelClip);
            ListCue.AddRange(CueTimeline.ListAnimation);
            return ListCue;
        }

        // The end of a clip or of an animation is counted from the start of the box it starts in. One that plays on has none.
        private static void MoveCue(SceneEvent MovedCue, int FrameOffset)
        {
            SceneModelClip MovedClip = MovedCue as SceneModelClip;
            if (MovedClip != null && MovedClip.EndFrame >= 0)
            {
                MovedClip.EndFrame += FrameOffset;
            }

            SceneAnimation MovedAnimation = MovedCue as SceneAnimation;
            if (MovedAnimation != null && MovedAnimation.StopFrame >= 0)
            {
                MovedAnimation.StopFrame += FrameOffset;
            }

            MovedCue.Frame += FrameOffset;
        }

        private void SplitAnswers(SceneChoice RouteChoice, List<SceneAnswer> ListSplitAnswer)
        {
            for (int A = 0; A < RouteChoice.ListAnswer.Count; A++)
            {
                SceneAnswer ChoiceAnswer = RouteChoice.ListAnswer[A];
                CinematicScene AnswerRoute = SceneRoute.CreateAnsweredScene(Route, RouteChoice, RouteChoice.Frame, ChoiceAnswer, ChoiceAnswer);
                SceneBoxSplitter AnswerSplitter = new SceneBoxSplitter(ChoiceAnswer.Timeline, AnswerRoute, RouteChoice.Frame + 1, DicSceneEventByType);
                CinematicScene BoxedAnswer = new CinematicScene();
                AnswerSplitter.SplitTimeline(BoxedAnswer);
                ListSplitAnswer[A].Timeline = BoxedAnswer;
            }
        }

        /// <summary>
        /// The moving keys of a timeline by what they move, in the order they play.
        /// </summary>
        private static Dictionary<string, List<SceneMovingKey>> GetTracks(CinematicScene MovingTimeline)
        {
            Dictionary<string, List<SceneMovingKey>> DicKeyByTrack = new Dictionary<string, List<SceneMovingKey>>();
            foreach (SceneMovingKey MovingKey in MovingTimeline.GetMovingKeys())
            {
                string TrackName = GetTrackName(MovingKey);
                List<SceneMovingKey> ListTrackKey;
                if (!DicKeyByTrack.TryGetValue(TrackName, out ListTrackKey))
                {
                    ListTrackKey = new List<SceneMovingKey>();
                    DicKeyByTrack.Add(TrackName, ListTrackKey);
                }

                // Keys sharing a frame keep their order.
                int InsertIndex = ListTrackKey.Count;
                while (InsertIndex > 0 && ListTrackKey[InsertIndex - 1].Frame > MovingKey.Frame)
                {
                    InsertIndex--;
                }

                ListTrackKey.Insert(InsertIndex, MovingKey);
            }

            return DicKeyByTrack;
        }

        private void SplitMovements(CinematicScene SplitTimeline)
        {
            foreach (List<SceneMovingKey> ListTrackKey in GetTracks(SplitTimeline).Values)
            {
                SplitTrack(SplitTimeline, ListTrackKey);
            }
        }

        private void SplitTrack(CinematicScene SplitTimeline, List<SceneMovingKey> ListTrackKey)
        {
            SceneMovingKey PreviousKey = null;
            // The frame the movement to the previous key starts on; that of the key when nothing moves to it.
            int ArrivalStart = 0;
            for (int K = 0; K < ListTrackKey.Count; K++)
            {
                SceneMovingKey NextKey = ListTrackKey[K];
                if (K + 1 < ListTrackKey.Count && ListTrackKey[K + 1].Frame == NextKey.Frame)
                {
                    // The movement goes to the last of the keys sharing a frame.
                    continue;
                }

                // An object goes to its first key from where the pages, the answers or the scene before this answer left it. Without them, it jumps there.
                bool ComesFromElsewhere = PreviousKey != null || RouteFrame > 0 || IsMovedBefore(DicPageTrackByFrame, NextKey);
                if (!ComesFromElsewhere && !IsMovedBefore(DicAnswerTrackByFrame, NextKey))
                {
                    NextKey.Cut |= GetBoxIndex(NextKey.Frame) > 0;
                }

                if (ComesFromElsewhere && !NextKey.Cut)
                {
                    SplitMovement(SplitTimeline, PreviousKey, ArrivalStart, NextKey);
                }

                ArrivalStart = NextKey.Frame;
                if (PreviousKey != null)
                {
                    ArrivalStart = PreviousKey.Frame;
                }
                else if (ComesFromElsewhere)
                {
                    ArrivalStart = 0;
                }

                PreviousKey = NextKey;
            }
        }

        /// <summary>
        /// Adds a key on each side of the borders a movement goes past, so its boxes follow the same curve one after the other.
        /// </summary>
        private void SplitMovement(CinematicScene SplitTimeline, SceneMovingKey PreviousKey, int ArrivalStart, SceneMovingKey NextKey)
        {
            int PreviousFrame = -1;
            if (PreviousKey != null)
            {
                PreviousFrame = PreviousKey.Frame;
            }

            int PreviousBoxIndex = GetBoxIndex(PreviousFrame);
            int NextBoxIndex = GetBoxIndex(NextKey.Frame);
            if (PreviousBoxIndex == NextBoxIndex)
            {
                return;
            }

            bool Moves = PreviousKey == null || IsAway(PreviousKey, NextKey);
            List<SceneMovingKey> ListBorderKey = new List<SceneMovingKey>();
            int LastBorderFrame = PreviousFrame;
            if (PreviousKey == null && RouteFrame > 0 && NextKey.Easing != SceneKeyEasing.Easings.Linear && !IsMovedOn(DicAnswerTrackByFrame, FrameBeforeTimeline, NextKey))
            {
                // The curve starts with the answer. Its first part needs a key there for the speed it leaves at.
                AddBorderKey(ListBorderKey, NextKey, 0);
                LastBorderFrame = 0;
            }

            for (int B = PreviousBoxIndex + 1; B <= NextBoxIndex; B++)
            {
                int BoxStart = ListBoxStart[B];
                if (BoxStart - 1 > LastBorderFrame)
                {
                    AddBorderKey(ListBorderKey, NextKey, BoxStart - 1);
                }

                if (IsMovedOn(DicAnswerTrackByFrame, BoxStart - 1, NextKey))
                {
                    // Each answer leaves the object at its own place: the box moves it from there.
                    Moves = true;
                }
                else if (BoxStart < NextKey.Frame)
                {
                    AddBorderKey(ListBorderKey, NextKey, BoxStart);
                }

                LastBorderFrame = BoxStart;
            }

            foreach (SceneMovingKey BorderKey in ListBorderKey)
            {
                Moves |= IsAway(BorderKey, NextKey);
            }

            if (!Moves)
            {
                return;
            }

            if (PreviousKey != null && PreviousKey.ArrivesSmoothly())
            {
                string ArrivalSpeed = MeasureSpeed(PreviousKey, ArrivalStart, PreviousFrame);
                if (ArrivalSpeed.Length > 0)
                {
                    PreviousKey.ArrivalSpeed = ArrivalSpeed;
                }
            }

            if (NextKey.Easing != SceneKeyEasing.Easings.Linear && ListBorderKey.Count > 0)
            {
                KeepCurve(PreviousKey, ListBorderKey, NextKey);
            }

            foreach (SceneMovingKey BorderKey in ListBorderKey)
            {
                BorderKey.AddToScene(SplitTimeline);
            }
        }

        /// <summary>
        /// Keeps what the next box moves still until the end of this one, once both are one box.
        /// </summary>
        private void HoldMovements(CinematicScene JoinedTimeline, CinematicScene NextTimeline)
        {
            int LastFrame = JoinedTimeline.FrameCount - 1;
            Dictionary<string, List<SceneMovingKey>> DicJoinedKeyByTrack = GetTracks(JoinedTimeline);
            foreach (KeyValuePair<string, List<SceneMovingKey>> NextTrack in GetTracks(NextTimeline))
            {
                // The movement goes to the last of the keys sharing the first frame.
                int FirstKeyIndex = 0;
                while (FirstKeyIndex + 1 < NextTrack.Value.Count && NextTrack.Value[FirstKeyIndex + 1].Frame == NextTrack.Value[0].Frame)
                {
                    FirstKeyIndex++;
                }

                SceneMovingKey NextKey = NextTrack.Value[FirstKeyIndex];
                if (NextKey.Cut)
                {
                    continue;
                }

                SceneMovingKey LastKey = null;
                int LastKeyFrame = FrameBeforeTimeline;
                List<SceneMovingKey> ListJoinedKey;
                if (DicJoinedKeyByTrack.TryGetValue(NextTrack.Key, out ListJoinedKey))
                {
                    LastKey = ListJoinedKey[ListJoinedKey.Count - 1];
                    LastKeyFrame = LastKey.Frame;
                }

                if (LastKeyFrame == LastFrame)
                {
                    StopOnKey(LastKey, NextKey);
                }
                else if (!IsAnsweredBetween(NextKey, LastKeyFrame, LastFrame))
                {
                    AddHeldKey(JoinedTimeline, NextKey, LastFrame);
                }
            }
        }

        // The movements on both sides of a border don't share a speed: the one before it stops there, and the one after it starts from there.
        private static void StopOnKey(SceneMovingKey LastKey, SceneMovingKey NextKey)
        {
            if (LastKey.ArrivesSmoothly())
            {
                LastKey.ArrivalSpeed = SceneMovingKey.WriteSpeed(LastKey.GetArrivalSpeed(Vector3.Zero));
            }

            if (NextKey.ArrivesSmoothly())
            {
                LastKey.DepartureSpeed = SceneMovingKey.WriteSpeed(Vector3.Zero);
            }
        }

        // Each answer leaves the object at its own place: no single key can hold it there.
        private bool IsAnsweredBetween(SceneMovingKey TrackKey, int FirstFrame, int LastFrame)
        {
            foreach (int DialogueFrame in DicAnswerTrackByFrame.Keys)
            {
                if (DialogueFrame >= FirstFrame && DialogueFrame < LastFrame && IsMovedOn(DicAnswerTrackByFrame, DialogueFrame, TrackKey))
                {
                    return true;
                }
            }

            return false;
        }

        private void AddHeldKey(CinematicScene JoinedTimeline, SceneMovingKey NextKey, int Frame)
        {
            Vector4 HeldPose = NextKey.SamplePose(Motion, GetStoryFrame(Frame));
            if (!float.IsNaN(HeldPose.X))
            {
                SceneMovingKey HeldKey = NextKey.CreateKeyTo(HeldPose);
                HeldKey.Frame = Frame;
                HeldKey.AddToScene(JoinedTimeline);
            }
        }

        private void AddBorderKey(List<SceneMovingKey> ListBorderKey, SceneMovingKey NextKey, int Frame)
        {
            Vector4 BorderPose = NextKey.SamplePose(Motion, GetStoryFrame(Frame));
            if (float.IsNaN(BorderPose.X) && Frame == NextKey.Frame - 1 && !IsMovedOn(DicPageTrackByFrame, Frame, NextKey))
            {
                // The game places the object, so the border can't be on its way. It arrives a frame early, and its movement stays in one box.
                BorderPose = NextKey.SamplePose(Motion, GetStoryFrame(NextKey.Frame));
            }

            if (!float.IsNaN(BorderPose.X))
            {
                SceneMovingKey BorderKey = NextKey.CreateKeyTo(BorderPose);
                BorderKey.Frame = Frame;
                ListBorderKey.Add(BorderKey);
            }
        }

        private bool IsAway(SceneMovingKey TrackKey, SceneMovingKey NextKey)
        {
            Vector4 KeyPose = TrackKey.SamplePose(Motion, GetStoryFrame(TrackKey.Frame));
            return Vector4.Distance(KeyPose, NextKey.SamplePose(Motion, GetStoryFrame(NextKey.Frame))) > SmallestMove;
        }

        private float GetStoryFrame(float Frame)
        {
            // A moment after a dialogue comes after its pages.
            return RouteFrame + Frame + Motion.GetStoryOffset(RouteFrame + Convert.ToInt32(Math.Ceiling(Frame)));
        }

        /// <summary>
        /// Gives the keys of a movement that speeds up or slows down the speed it has on each of them. A part of such a movement is a smooth one between two known speeds.
        /// </summary>
        private void KeepCurve(SceneMovingKey PreviousKey, List<SceneMovingKey> ListBorderKey, SceneMovingKey NextKey)
        {
            int MovementStart = 0;
            if (PreviousKey != null)
            {
                MovementStart = PreviousKey.Frame;
                string DepartureSpeed = MeasureSpeed(PreviousKey, MovementStart, NextKey.Frame);
                if (DepartureSpeed.Length > 0)
                {
                    PreviousKey.DepartureSpeed = DepartureSpeed;
                }
            }

            List<SceneMovingKey> ListCurveKey = new List<SceneMovingKey>(ListBorderKey);
            if (!IsMovedOn(DicAnswerTrackByFrame, ListBoxStart[GetBoxIndex(NextKey.Frame)] - 1, NextKey))
            {
                ListCurveKey.Add(NextKey);
            }

            foreach (SceneMovingKey CurveKey in ListCurveKey)
            {
                string ArrivalSpeed = MeasureSpeed(CurveKey, MovementStart, NextKey.Frame);
                if (ArrivalSpeed.Length > 0)
                {
                    if (CurveKey.DepartureSpeed.Length == 0)
                    {
                        // Without its own, a key leaves at the speed it was given to arrive.
                        CurveKey.DepartureSpeed = CurveKey.ArrivalSpeed;
                    }

                    CurveKey.ArrivalSpeed = ArrivalSpeed;
                    CurveKey.Easing = SceneKeyEasing.Easings.Smooth;
                    if (ListBoxStart.Contains(CurveKey.Frame))
                    {
                        // One frame leads to it from the box before.
                        CurveKey.Easing = SceneKeyEasing.Easings.Linear;
                    }
                }
            }
        }

        /// <summary>
        /// The speed a movement has on the frame of one of its keys, as keys store it; empty when it can't be known. The movement may start or end on another key.
        /// </summary>
        private string MeasureSpeed(SceneMovingKey MeasuredKey, int MovementStart, int MovementEnd)
        {
            // Pages that move the object take it elsewhere: the frames on the other side of their dialogue belong to another curve.
            float Reach = Math.Min(MeasuredFrames, (MovementEnd - MovementStart) / MeasuredParts);
            int FirstFrame = MeasuredKey.Frame;
            while (FirstFrame > MovementStart && MeasuredKey.Frame - FirstFrame < Reach && !IsMovedOn(DicPageTrackByFrame, FirstFrame - 1, MeasuredKey))
            {
                FirstFrame--;
            }

            int LastFrame = MeasuredKey.Frame;
            while (LastFrame < MovementEnd && LastFrame - MeasuredKey.Frame < Reach && !IsMovedOn(DicPageTrackByFrame, LastFrame, MeasuredKey))
            {
                LastFrame++;
            }

            if (FirstFrame == LastFrame)
            {
                return string.Empty;
            }

            // A movement is at most a cubic curve, so its exact speed comes from four moments of it. Quarters keep the moments exact.
            float FirstMoment = Math.Max(FirstFrame, MeasuredKey.Frame - Reach);
            float Step = (Math.Min(LastFrame, MeasuredKey.Frame + Reach) - FirstMoment) / 4;
            float Moment = (MeasuredKey.Frame - FirstMoment) / Step;
            float SquaredMoment = Moment * Moment;
            float[] ArrayWeight = new float[4];
            ArrayWeight[0] = (12 * Moment - 3 * SquaredMoment - 11) / 6;
            ArrayWeight[1] = (3 * SquaredMoment - 10 * Moment + 6) / 2;
            ArrayWeight[2] = (8 * Moment - 3 * SquaredMoment - 3) / 2;
            ArrayWeight[3] = (3 * SquaredMoment - 6 * Moment + 2) / 6;
            Vector4 KeyPose = MeasuredKey.SamplePose(Motion, GetStoryFrame(MeasuredKey.Frame));
            Vector3 Speed = Vector3.Zero;
            for (int W = 0; W < ArrayWeight.Length; W++)
            {
                Vector4 MomentPose = MeasuredKey.SamplePose(Motion, GetStoryFrame(FirstMoment + W * Step));
                Speed += MeasuredKey.GetChange(KeyPose, MomentPose) * ArrayWeight[W] / Step;
            }

            if (float.IsNaN(Speed.X))
            {
                return string.Empty;
            }

            return SceneMovingKey.WriteSpeed(Speed);
        }
    }
}
