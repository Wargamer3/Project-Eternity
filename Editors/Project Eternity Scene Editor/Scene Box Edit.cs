using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What the main timeline does to the boxes of the scene or of an answer. Either always keeps one box at least.
    /// A clip that goes on in the next boxes still ends at the same place of them.
    /// </summary>
    public static class SceneBoxEdit
    {
        private const int NewBoxLength = 120;

        public static SceneBox CreateBox()
        {
            SceneBox NewBox = new SceneBox();
            NewBox.Timeline.FrameCount = NewBoxLength;
            return NewBox;
        }

        /// <summary>
        /// The same scene with everything it plays in boxes. An answer that shows nothing gets an empty one to be filled.
        /// </summary>
        public static CinematicScene CreateBoxedScene(CinematicScene Scene)
        {
            CinematicScene BoxedScene = SceneBoxSplitter.CreateBoxedScene(Scene);
            foreach (SceneAnswer KnownAnswer in BoxedScene.GetAllAnswers())
            {
                if (KnownAnswer.Timeline.IsEmpty() && KnownAnswer.Timeline.ListBox.Count == 0)
                {
                    KnownAnswer.Timeline.ListBox.Add(CreateBox());
                }
            }

            return BoxedScene;
        }

        /// <summary>
        /// The box of a new dialogue: its only frame, on which the scene waits for the player.
        /// </summary>
        public static SceneBox CreateDialogueBox()
        {
            SceneDialogue NewDialogue = new SceneDialogue();
            NewDialogue.ListPage.Add(new SceneDialoguePage());
            SceneBox NewBox = new SceneBox();
            NewBox.Timeline.FrameCount = 1;
            NewBox.Timeline.ListDialogue.Add(NewDialogue);
            return NewBox;
        }

        /// <summary>
        /// A line said while the scene goes on, on a frame of an animation.
        /// </summary>
        public static SceneDialogue CreateLine(int Frame)
        {
            SceneDialogue NewLine = new SceneDialogue();
            NewLine.Frame = Frame;
            MakeLine(NewLine);
            return NewLine;
        }

        /// <summary>
        /// Makes a new dialogue a line, ready to be given its text.
        /// </summary>
        public static void MakeLine(SceneDialogue NewDialogue)
        {
            NewDialogue.WaitForConfirm = false;
            NewDialogue.ListPage.Add(new SceneDialoguePage());
        }

        /// <summary>
        /// A button to press from a frame of an animation on.
        /// </summary>
        public static SceneButtonPrompt CreateButtonPrompt(int Frame)
        {
            SceneButtonPrompt NewPrompt = new SceneButtonPrompt();
            NewPrompt.Frame = Frame;
            FillButtonPrompt(NewPrompt);
            return NewPrompt;
        }

        /// <summary>
        /// Gives a new button what its success and its failure need to be filled: a name and a first box each.
        /// </summary>
        public static void FillButtonPrompt(SceneButtonPrompt NewPrompt)
        {
            NewPrompt.ListAnswer[0].Text = "Success";
            NewPrompt.ListAnswer[1].Text = "Failure";
            foreach (SceneAnswer PromptAnswer in NewPrompt.ListAnswer)
            {
                PromptAnswer.Timeline.ListBox.Add(CreateBox());
            }
        }

        /// <summary>
        /// Draws a dialogue just added to the scene with the animation of the one before it, or of the next one when none comes before.
        /// </summary>
        public static void TakeBoxAnimation(CinematicScene Scene, SceneDialogue NewDialogue)
        {
            TakeEarlierBoxAnimation(Scene, NewDialogue, string.Empty);
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneDialogue NextDialogue in SceneShownPath.GetDialogues(SceneTimeline))
                {
                    if (NewDialogue.BoxAnimationPath.Length == 0)
                    {
                        NewDialogue.BoxAnimationPath = NextDialogue.BoxAnimationPath;
                    }
                }
            }
        }

        // The first dialogue of an answer comes after the question. False when the new one is not in the scene or the answer.
        private static bool TakeEarlierBoxAnimation(CinematicScene Holder, SceneDialogue NewDialogue, string EarlierPath)
        {
            string BoxAnimationPath = EarlierPath;
            foreach (SceneDialogue Dialogue in SceneShownPath.GetDialogues(Holder))
            {
                if (Dialogue == NewDialogue)
                {
                    NewDialogue.BoxAnimationPath = BoxAnimationPath;
                    return true;
                }

                if (Dialogue.BoxAnimationPath.Length > 0)
                {
                    BoxAnimationPath = Dialogue.BoxAnimationPath;
                }

                foreach (SceneAnswer DialogueAnswer in Dialogue.ListAnswer)
                {
                    if (TakeEarlierBoxAnimation(DialogueAnswer.Timeline, NewDialogue, BoxAnimationPath))
                    {
                        return true;
                    }
                }
            }

            foreach (SceneButtonPrompt Prompt in SceneShownPath.GetButtonPrompts(Holder))
            {
                foreach (SceneAnswer PromptAnswer in Prompt.ListAnswer)
                {
                    if (TakeEarlierBoxAnimation(PromptAnswer.Timeline, NewDialogue, BoxAnimationPath))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // A question keeps its box even when it doesn't wait: its answers stand under it.
        private static bool IsLine(SceneDialogue Dialogue)
        {
            return !Dialogue.WaitForConfirm && Dialogue.ListAnswer.Count == 0;
        }

        /// <summary>
        /// Gives the objects and cameras the scene moves a place of their own on the first frame of a box, the one they have there now, and keeps its camera.
        /// Wherever the box goes, it then starts the same. Returns the names of what had no such place yet.
        /// </summary>
        public static SortedSet<string> FixStart(SceneShownPath ShownPath, SceneBox Box)
        {
            SceneMotion Motion = new SceneMotion(ShownPath.Route);
            int RouteStart = ShownPath.Route.GetRouteFrame(Box.Timeline, 0);
            int StoryStart = RouteStart + Motion.GetStoryOffset(RouteStart);
            Dictionary<string, Dictionary<string, SceneMovingKey>> DicSceneKey = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            foreach (CinematicScene SceneTimeline in ShownPath.Scene.GetAllTimelines())
            {
                SceneBoxStarts.AddFirstKeys(DicSceneKey, SceneTimeline);
            }

            Dictionary<string, Dictionary<string, SceneMovingKey>> DicBoxKey = new Dictionary<string, Dictionary<string, SceneMovingKey>>();
            SceneBoxStarts.AddFirstKeys(DicBoxKey, Box.Timeline);
            HashSet<string> SetHeldName = SceneAttachmentEdit.FixStart(Motion, StoryStart, Box.Timeline);
            SortedSet<string> SetFixedName = new SortedSet<string>(SetHeldName);
            SetFixedName.UnionWith(SceneFaceEdit.FixStart(Motion, StoryStart, Box.Timeline));
            foreach (KeyValuePair<string, Dictionary<string, SceneMovingKey>> TypeKeys in DicSceneKey)
            {
                foreach (SceneMovingKey SceneKey in TypeKeys.Value.Values)
                {
                    SceneMovingKey BoxKey;
                    bool HoldsKey = SceneLastKeys.GetKeysByName(DicBoxKey, TypeKeys.Key).TryGetValue(SceneKey.GetMovedName(), out BoxKey);
                    Vector4 StartPose = SceneKey.SamplePose(Motion, StoryStart);
                    // Nothing says where a character placed by the game is.
                    bool IsPlaced = SetHeldName.Contains(SceneKey.GetMovedName()) && (SceneKey is ScenePositionKey || SceneKey is SceneRotation || SceneKey is SceneScaleKey);
                    if (!IsPlaced && (!HoldsKey || BoxKey.Frame > 0) && !float.IsNaN(StartPose.X))
                    {
                        SceneMovingKey StartKey = SceneKey.CreateKeyTo(StartPose);
                        StartKey.Cut = true;
                        StartKey.AddToScene(Box.Timeline);
                        SetFixedName.Add(StartKey.GetMovedName());
                    }
                }
            }

            SceneCameraCut ShownCut = Motion.GetCameraCut(StoryStart);
            if (ShownCut != null && Box.Timeline.GetCameraCut(0) == null)
            {
                SceneCameraCut StartCut = new SceneCameraCut();
                StartCut.CameraName = ShownCut.CameraName;
                StartCut.AddToScene(Box.Timeline);
                SetFixedName.Add(StartCut.CameraName);
            }

            return SetFixedName;
        }

        /// <summary>
        /// The dialogue or the signal that has a box for itself; null for a box that plays, even one that only holds a line.
        /// </summary>
        public static SceneEvent GetStop(SceneBox Box)
        {
            if (Box.Timeline.FrameCount > 1)
            {
                return null;
            }

            foreach (SceneDialogue Dialogue in Box.Timeline.GetShownDialogues())
            {
                if (!IsLine(Dialogue))
                {
                    return Dialogue;
                }
            }

            foreach (SceneDialogue Dialogue in Box.Timeline.ListDialogue)
            {
                if (!IsLine(Dialogue))
                {
                    return Dialogue;
                }
            }

            foreach (SceneSignalWait SignalWait in Box.Timeline.ListSignalWait)
            {
                return SignalWait;
            }

            return null;
        }

        /// <summary>
        /// Whether the scene waits for the player or for a signal on that frame of a box.
        /// </summary>
        public static bool WaitsOn(SceneBox Box, int Frame)
        {
            foreach (SceneDialogue Dialogue in Box.Timeline.GetShownDialogues())
            {
                if (Dialogue.Frame == Frame && Dialogue.WaitForConfirm)
                {
                    return true;
                }
            }

            foreach (SceneSignalWait SignalWait in Box.Timeline.ListSignalWait)
            {
                if (SignalWait.Frame == Frame && SignalWait.SignalName.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBlank(SceneBox Box)
        {
            return Box.Name.Length == 0 && Box.Timeline.IsEmpty();
        }

        private static int GetStart(CinematicScene Holder, int BoxIndex)
        {
            int BoxStart = 0;
            for (int B = 0; B < BoxIndex; B++)
            {
                BoxStart += Holder.ListBox[B].Timeline.FrameCount;
            }

            return BoxStart;
        }

        /// <summary>
        /// Puts a box among those of the scene or of an answer. It takes the place of the empty one an answer starts with.
        /// </summary>
        public static void Insert(CinematicScene Holder, int BoxIndex, SceneBox NewBox)
        {
            if (Holder.ListBox.Count == 1 && IsBlank(Holder.ListBox[0]) && !IsBlank(NewBox))
            {
                Holder.ListBox[0] = NewBox;
                return;
            }

            MoveClipEnds(Holder, BoxIndex, GetStart(Holder, BoxIndex) + 1, NewBox.Timeline.FrameCount, 0);
            Holder.ListBox.Insert(BoxIndex, NewBox);
        }

        public static void Remove(CinematicScene Holder, SceneBox Box)
        {
            int BoxIndex = Holder.ListBox.IndexOf(Box);
            int BoxStart = GetStart(Holder, BoxIndex);
            // What ended in the box ends where it was.
            MoveClipEnds(Holder, BoxIndex, BoxStart + 1, -Box.Timeline.FrameCount, BoxStart);
            Holder.ListBox.RemoveAt(BoxIndex);
            if (Holder.ListBox.Count == 0)
            {
                Holder.ListBox.Add(CreateBox());
            }
        }

        /// <summary>
        /// Moves a box before the one that has that index, there or in another holder. False when it already stands there.
        /// </summary>
        public static bool Move(CinematicScene Holder, SceneBox Box, CinematicScene NextHolder, int NextIndex)
        {
            int BoxIndex = Holder.ListBox.IndexOf(Box);
            if (Holder != NextHolder)
            {
                Remove(Holder, Box);
                Insert(NextHolder, NextIndex, Box);
                return true;
            }

            if (NextIndex == BoxIndex || NextIndex == BoxIndex + 1)
            {
                return false;
            }

            Remove(Holder, Box);
            if (NextIndex > BoxIndex)
            {
                Insert(Holder, NextIndex - 1, Box);
            }
            else
            {
                Insert(Holder, NextIndex, Box);
            }

            return true;
        }

        /// <summary>
        /// Gives a box another length. It ends right after its last entry at the earliest.
        /// </summary>
        public static void SetLength(CinematicScene Holder, SceneBox Box, int Length)
        {
            int NextLength = Math.Max(1, Length);
            foreach (SceneEvent HeldEvent in Box.Timeline.GetHeldEvents())
            {
                NextLength = Math.Max(NextLength, HeldEvent.Frame + 1);
            }

            int BoxIndex = Holder.ListBox.IndexOf(Box);
            MoveClipEnds(Holder, BoxIndex + 1, GetStart(Holder, BoxIndex + 1), NextLength - Box.Timeline.FrameCount, 0);
            Box.Timeline.FrameCount = NextLength;
        }

        /// <summary>
        /// Moves the ends of the clips that start before a box and end on a frame of their holder or later.
        /// </summary>
        private static void MoveClipEnds(CinematicScene Holder, int BoxIndex, int FirstEnd, int AddedFrames, int ShortestEnd)
        {
            int BoxStart = 0;
            for (int B = 0; B < BoxIndex; B++)
            {
                CinematicScene BoxTimeline = Holder.ListBox[B].Timeline;
                foreach (SceneModelClip ModelClip in BoxTimeline.ListModelClip)
                {
                    if (ModelClip.EndFrame >= 0 && BoxStart + ModelClip.EndFrame >= FirstEnd)
                    {
                        ModelClip.EndFrame = Math.Max(ModelClip.EndFrame + AddedFrames, ShortestEnd - BoxStart);
                    }
                }

                foreach (SceneAnimation AnimationClip in BoxTimeline.ListAnimation)
                {
                    if (AnimationClip.StopFrame >= 0 && BoxStart + AnimationClip.StopFrame >= FirstEnd)
                    {
                        AnimationClip.StopFrame = Math.Max(AnimationClip.StopFrame + AddedFrames, ShortestEnd - BoxStart);
                    }
                }

                BoxStart += BoxTimeline.FrameCount;
            }
        }

        /// <summary>
        /// Cuts a box so that one starts on that frame. What the scene waits on there gets a box for itself. False when the box is already so.
        /// </summary>
        public static bool Cut(CinematicScene Scene, SceneBox Box, int Frame)
        {
            CinematicScene Holder = Scene.GetHoldingTimeline(Box);
            int BoxIndex = Holder.ListBox.IndexOf(Box);
            bool EndsWait = WaitsOn(Box, Frame) && Frame + 1 < Box.Timeline.FrameCount;
            if (EndsWait)
            {
                SceneBoxSplitter.CutBox(Scene, Box, Frame + 1);
            }

            if (Frame > 0)
            {
                SceneBoxSplitter.CutBox(Scene, Holder.ListBox[BoxIndex], Frame);
            }

            return EndsWait || Frame > 0;
        }

        /// <summary>
        /// Gives a box for itself to each dialogue and signal the scene waits on, wherever an edit put them.
        /// </summary>
        public static void SeparateStops(CinematicScene Scene)
        {
            foreach (CinematicScene Holder in Scene.GetAllTimelines())
            {
                // The boxes a cut leaves are looked at too.
                for (int B = 0; B < Holder.ListBox.Count; B++)
                {
                    int WaitFrame = GetFirstWait(Holder.ListBox[B]);
                    if (WaitFrame >= 0 && Holder.ListBox[B].Timeline.FrameCount > 1)
                    {
                        Cut(Scene, Holder.ListBox[B], WaitFrame);
                    }
                }
            }
        }

        // The first frame of a box the scene waits on; -1 for none.
        private static int GetFirstWait(SceneBox Box)
        {
            List<SceneEvent> ListStop = new List<SceneEvent>(Box.Timeline.ListDialogue);
            ListStop.AddRange(Box.Timeline.ListSignalWait);
            int FirstWait = -1;
            foreach (SceneEvent Stop in ListStop)
            {
                if ((FirstWait < 0 || Stop.Frame < FirstWait) && WaitsOn(Box, Stop.Frame))
                {
                    FirstWait = Stop.Frame;
                }
            }

            return FirstWait;
        }

        /// <summary>
        /// Joins what is left of the boxes whose dialogue or signal was deleted, moved elsewhere or made a line with the box before or after. Everything else stays on its frame.
        /// </summary>
        public static void JoinLostStops(CinematicScene Scene)
        {
            foreach (CinematicScene Holder in Scene.GetAllTimelines())
            {
                int BoxIndex = 0;
                while (BoxIndex < Holder.ListBox.Count)
                {
                    SceneBox Box = Holder.ListBox[BoxIndex];
                    bool Lost = Box.Timeline.FrameCount == 1 && Box.Name.Length == 0 && GetStop(Box) == null;
                    if (Lost && BoxIndex > 0 && GetStop(Holder.ListBox[BoxIndex - 1]) == null)
                    {
                        SceneBoxSplitter.JoinNextBox(Scene, Holder.ListBox[BoxIndex - 1]);
                        continue;
                    }

                    if (Lost && BoxIndex + 1 < Holder.ListBox.Count && GetStop(Holder.ListBox[BoxIndex + 1]) == null)
                    {
                        SceneBoxSplitter.JoinNextBox(Scene, Box);
                    }
                    else if (Lost && Holder.ListBox.Count > 1 && IsBlank(Box))
                    {
                        Remove(Holder, Box);
                        continue;
                    }
                    else if (Lost && Box.Timeline.ListDialogue.Count > 0)
                    {
                        // No animation stands beside it to say the line over.
                        SetLength(Holder, Box, Box.Timeline.ListDialogue[0].Duration);
                    }

                    BoxIndex++;
                }
            }
        }
    }
}
