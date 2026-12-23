using System;
using System.Collections.Generic;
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
        /// The dialogue or the signal that has a box for itself; null for a box that plays.
        /// </summary>
        public static SceneEvent GetStop(SceneBox Box)
        {
            if (Box.Timeline.FrameCount > 1)
            {
                return null;
            }

            foreach (SceneDialogue Dialogue in Box.Timeline.GetShownDialogues())
            {
                return Dialogue;
            }

            foreach (SceneDialogue Dialogue in Box.Timeline.ListDialogue)
            {
                return Dialogue;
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
        /// Joins what is left of the boxes whose dialogue or signal was deleted or moved elsewhere with the box before or after. Everything else stays on its frame.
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

                    BoxIndex++;
                }
            }
        }
    }
}
