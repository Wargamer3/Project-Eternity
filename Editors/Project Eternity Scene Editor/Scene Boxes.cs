using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The scene as a line of boxes: it plays until a dialogue or a signal holds it, then plays again. Nothing is stored for them except the cuts made by hand.
    /// </summary>
    public sealed class SceneBoxes
    {
        private CinematicScene Scene;
        public readonly List<SceneBox> ListBox;

        public SceneBoxes(CinematicScene Scene)
        {
            ListBox = new List<SceneBox>();
            Read(Scene);
        }

        /// <summary>
        /// Reads the boxes again after an edit. A box that is still there keeps its object, also when undo gives the scene back as a new one.
        /// </summary>
        public void Read(CinematicScene ReadScene)
        {
            bool SceneReplaced = ReadScene != Scene;
            Scene = ReadScene;
            List<SceneBox> ListPreviousBox = new List<SceneBox>(ListBox);
            List<SceneBox> ListReadBox = CreateBoxes();
            ListBox.Clear();
            for (int B = 0; B < ListReadBox.Count; B++)
            {
                SceneBox ReadBox = ListReadBox[B];
                SceneBox KeptBox = null;
                if (SceneReplaced && ListPreviousBox.Count == ListReadBox.Count)
                {
                    KeptBox = ListPreviousBox[B];
                }
                else
                {
                    foreach (SceneBox PreviousBox in ListPreviousBox)
                    {
                        bool SamePlace = PreviousBox.Anchor == ReadBox.Anchor;
                        if (SceneReplaced)
                        {
                            SamePlace = PreviousBox.FirstFrame == ReadBox.FirstFrame;
                        }

                        if (SamePlace && (PreviousBox.Stop == null) == (ReadBox.Stop == null) && !ListBox.Contains(PreviousBox))
                        {
                            KeptBox = PreviousBox;
                            break;
                        }
                    }
                }

                if (KeptBox == null)
                {
                    ListBox.Add(ReadBox);
                }
                else
                {
                    KeptBox.CopyFrom(ReadBox);
                    ListBox.Add(KeptBox);
                }
            }
        }

        private List<SceneBox> CreateBoxes()
        {
            List<SceneEvent> ListBorder = GetStops();
            foreach (SceneSection Section in Scene.ListSection)
            {
                if (Section.Frame >= 0 && Section.Frame < Scene.FrameCount)
                {
                    ListBorder.Add(Section);
                }
            }

            ListBorder.Sort(CompareBorders);
            List<SceneBox> ListReadBox = new List<SceneBox>();
            SceneBox PlayingBox = new SceneBox(this, Scene, 0);
            foreach (SceneEvent Border in ListBorder)
            {
                SceneSection Section = Border as SceneSection;
                if (Section != null && Section.Frame == PlayingBox.Start)
                {
                    PlayingBox.Section = Section;
                    continue;
                }

                PlayingBox.End = Border.Frame;
                PlayingBox.EndsOnStop = Section == null;
                ListReadBox.Add(PlayingBox);
                PlayingBox = new SceneBox(this, Border, Border.Frame);
                PlayingBox.Section = Section;
                if (Section == null)
                {
                    PlayingBox.StartsAfterStop = true;
                    SceneBox StopBox = new SceneBox(this, Border, Border.Frame);
                    StopBox.Stop = Border;
                    ListReadBox.Add(StopBox);
                }
            }

            PlayingBox.End = Scene.FrameCount;
            ListReadBox.Add(PlayingBox);
            DescribeBoxes(ListReadBox);
            return ListReadBox;
        }

        /// <summary>
        /// The dialogues and signals that hold the scene. Only the first dialogue of a frame is ever shown.
        /// </summary>
        private List<SceneEvent> GetStops()
        {
            List<SceneEvent> ListStop = new List<SceneEvent>();
            HashSet<int> SetDialogueFrame = new HashSet<int>();
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                bool Shown = Dialogue.Frame >= 0 && Dialogue.Frame < Scene.FrameCount && Dialogue.ListPage.Count > 0 && SetDialogueFrame.Add(Dialogue.Frame);
                if (Shown && Dialogue.WaitForConfirm)
                {
                    ListStop.Add(Dialogue);
                }
            }

            HashSet<int> SetSignalFrame = new HashSet<int>();
            foreach (SceneSignalWait SignalWait in Scene.ListSignalWait)
            {
                if (SignalWait.Frame >= 0 && SignalWait.Frame < Scene.FrameCount && SignalWait.SignalName.Length > 0 && SetSignalFrame.Add(SignalWait.Frame))
                {
                    ListStop.Add(SignalWait);
                }
            }

            return ListStop;
        }

        private static int CompareBorders(SceneEvent FirstBorder, SceneEvent SecondBorder)
        {
            if (FirstBorder.Frame != SecondBorder.Frame)
            {
                return FirstBorder.Frame.CompareTo(SecondBorder.Frame);
            }

            return GetBorderOrder(FirstBorder).CompareTo(GetBorderOrder(SecondBorder));
        }

        // On the same frame, the dialogue shows, then the signal waits, then what a cut names plays.
        private static int GetBorderOrder(SceneEvent Border)
        {
            if (Border is SceneDialogue)
            {
                return 0;
            }

            if (Border is SceneSignalWait)
            {
                return 1;
            }

            return 2;
        }

        private void DescribeBoxes(List<SceneBox> ListReadBox)
        {
            List<SceneMovement> ListMovement = GetMovements();
            int AnimationNumber = 1;
            foreach (SceneBox ReadBox in ListReadBox)
            {
                if (ReadBox.Stop is SceneDialogue)
                {
                    SceneDialogue Dialogue = (SceneDialogue)ReadBox.Stop;
                    ReadBox.Title = "Dialogue " + GetDialogueNumber(Dialogue);
                    ReadBox.Detail = Dialogue.ListPage[0].Text.Replace("\r", string.Empty).Replace('\n', ' ');
                    continue;
                }

                if (ReadBox.Stop is SceneSignalWait)
                {
                    ReadBox.Title = "Signal";
                    ReadBox.Detail = ((SceneSignalWait)ReadBox.Stop).SignalName;
                    continue;
                }

                ReadBox.Hidden = ReadBox.Section == null && ReadBox.Length <= 1 && ListReadBox.Count > 1;
                if (ReadBox.Hidden)
                {
                    continue;
                }

                ReadBox.Title = "Animation " + AnimationNumber;
                AnimationNumber++;
                if (ReadBox.Name.Length > 0)
                {
                    ReadBox.Title = ReadBox.Name;
                }

                ReadBox.Detail = "Frames " + ReadBox.FirstFrame + "-" + ReadBox.GetLastFrame();
                foreach (SceneMovement Movement in ListMovement)
                {
                    if (Movement.StartFrame < ReadBox.End && Movement.EndFrame > ReadBox.End && !ReadBox.ListCrossing.Contains(Movement.ObjectName))
                    {
                        ReadBox.ListCrossing.Add(Movement.ObjectName);
                    }
                }
            }
        }

        // The number the dialogue has on its track.
        private int GetDialogueNumber(SceneDialogue NumberedDialogue)
        {
            int DialogueNumber = 1;
            bool Passed = false;
            foreach (SceneDialogue Dialogue in Scene.ListDialogue)
            {
                if (Dialogue == NumberedDialogue)
                {
                    Passed = true;
                }
                else if (Dialogue.Frame < NumberedDialogue.Frame || (Dialogue.Frame == NumberedDialogue.Frame && !Passed))
                {
                    DialogueNumber++;
                }
            }

            return DialogueNumber;
        }

        private List<SceneMovement> GetMovements()
        {
            List<SceneMovement> ListMovement = new List<SceneMovement>();
            AddMovements(Scene.ListCameraPosition, ListMovement);
            AddMovements(Scene.ListCameraTarget, ListMovement);
            AddMovements(Scene.ListCameraLens, ListMovement);
            AddMovements(Scene.ListCameraRoll, ListMovement);
            AddMovements(Scene.ListPosition, ListMovement);
            AddMovements(Scene.ListScale, ListMovement);
            AddMovements(Scene.ListRotation, ListMovement);
            foreach (SceneFade Fade in Scene.ListFade)
            {
                ListMovement.Add(new SceneMovement("The screen fade", Fade.Frame, Fade.Frame + Fade.Duration));
            }

            return ListMovement;
        }

        /// <summary>
        /// Adds the movements that can go past the end of a box. Captured scenes have hundreds of thousands of keys, one on every frame: those can't.
        /// </summary>
        private static void AddMovements<T>(List<T> ListKey, List<SceneMovement> ListMovement) where T : SceneMovingKey
        {
            Dictionary<string, List<SceneMovingKey>> DicKeyByObject = new Dictionary<string, List<SceneMovingKey>>();
            HashSet<string> SetUnsortedObject = new HashSet<string>();
            foreach (SceneMovingKey MovingKey in ListKey)
            {
                string ObjectName = SceneMovement.GetObjectName(MovingKey);
                List<SceneMovingKey> ListObjectKey;
                if (!DicKeyByObject.TryGetValue(ObjectName, out ListObjectKey))
                {
                    ListObjectKey = new List<SceneMovingKey>();
                    DicKeyByObject.Add(ObjectName, ListObjectKey);
                }
                else if (ListObjectKey[ListObjectKey.Count - 1].Frame > MovingKey.Frame)
                {
                    SetUnsortedObject.Add(ObjectName);
                }

                ListObjectKey.Add(MovingKey);
            }

            foreach (KeyValuePair<string, List<SceneMovingKey>> ObjectKeys in DicKeyByObject)
            {
                List<SceneMovingKey> ListObjectKey = ObjectKeys.Value;
                if (SetUnsortedObject.Contains(ObjectKeys.Key))
                {
                    ListObjectKey.Sort(SceneMovement.CompareFrames);
                }

                for (int K = 1; K < ListObjectKey.Count; K++)
                {
                    SceneMovingKey PreviousKey = ListObjectKey[K - 1];
                    SceneMovingKey NextKey = ListObjectKey[K];
                    if (NextKey.Frame - PreviousKey.Frame > 1 && SceneMovement.Moves(PreviousKey, NextKey))
                    {
                        ListMovement.Add(new SceneMovement(ObjectKeys.Key, PreviousKey.Frame, NextKey.Frame));
                    }
                }
            }
        }

        /// <summary>
        /// The box that plays that frame, null on a frame that only holds dialogues.
        /// </summary>
        public SceneBox GetPlayingBox(int Frame)
        {
            foreach (SceneBox Box in ListBox)
            {
                if (Box.Stop == null && !Box.Hidden && Frame >= Box.FirstFrame && Frame <= Box.GetLastFrame())
                {
                    return Box;
                }
            }

            return null;
        }

        /// <summary>
        /// The box shown on that frame: the dialogue or signal that holds the scene there, or the box that plays it.
        /// </summary>
        public SceneBox GetShownBox(int Frame)
        {
            foreach (SceneBox Box in ListBox)
            {
                if (Box.Stop != null && Box.Start == Frame)
                {
                    return Box;
                }
            }

            return GetPlayingBox(Frame);
        }

        public SceneBox GetStopBox(object Stop)
        {
            foreach (SceneBox Box in ListBox)
            {
                if (Box.Stop != null && Box.Stop == Stop)
                {
                    return Box;
                }
            }

            return null;
        }

        /// <summary>
        /// Cuts the box that plays that frame in two; the second one starts on the frame. Null when the frame can't start a box.
        /// </summary>
        public SceneSection CutAt(int Frame)
        {
            SceneBox CutBox = GetPlayingBox(Frame);
            if (CutBox == null || Frame <= CutBox.FirstFrame || Frame >= CutBox.End)
            {
                return null;
            }

            SceneSection Section = new SceneSection();
            Section.Frame = Frame;
            Scene.ListSection.Add(Section);
            Read(Scene);
            return Section;
        }

        public void RemoveCut(SceneBox Box)
        {
            Scene.ListSection.Remove(Box.Section);
            Read(Scene);
        }

        public void SetName(SceneBox Box, string Name)
        {
            if (Box.Section == null)
            {
                Box.Section = new SceneSection();
                Box.Section.Frame = Box.Start;
                Scene.ListSection.Add(Box.Section);
            }

            Box.Section.Name = Name;
            // A box that something else starts doesn't need an entry without a name.
            if (Box.Section.Name.Length == 0 && Box.Anchor != Box.Section)
            {
                Scene.ListSection.Remove(Box.Section);
            }

            Read(Scene);
        }

        /// <summary>
        /// The box ends right after its last entry at the earliest, so nothing is lost or put out of order.
        /// </summary>
        public int GetShortestLength(SceneBox Box)
        {
            int ShortestLength = Math.Min(2, Box.Length);
            foreach (SceneEvent HeldEvent in Scene.GetSceneEvents())
            {
                if (HeldEvent.Frame > Box.Start && HeldEvent.Frame < Box.End)
                {
                    ShortestLength = Math.Max(ShortestLength, HeldEvent.Frame - Box.Start + 1);
                }

                int ClipEnd = GetClipEnd(HeldEvent);
                if (ClipEnd > Box.Start && ClipEnd < Box.End)
                {
                    ShortestLength = Math.Max(ShortestLength, ClipEnd - Box.Start);
                }
            }

            return ShortestLength;
        }

        /// <summary>
        /// Moves the end of a box and everything after it. A movement that goes past the end takes that much more or less time.
        /// </summary>
        public void SetLength(SceneBox Box, int Length)
        {
            int AddedFrames = Math.Max(Length, GetShortestLength(Box)) - Box.Length;
            int BoxEnd = Box.End;
            foreach (SceneEvent MovedEvent in Scene.GetSceneEvents())
            {
                if (MovedEvent.Frame >= BoxEnd)
                {
                    MovedEvent.Frame += AddedFrames;
                }

                if (GetClipEnd(MovedEvent) >= BoxEnd)
                {
                    if (MovedEvent is SceneModelClip)
                    {
                        ((SceneModelClip)MovedEvent).EndFrame += AddedFrames;
                    }
                    else
                    {
                        ((SceneAnimation)MovedEvent).StopFrame += AddedFrames;
                    }
                }
            }

            Scene.FrameCount += AddedFrames;
            Read(Scene);
        }

        // The frame a clip stops on; -1 for a clip that plays on and for everything else.
        private static int GetClipEnd(SceneEvent SceneCue)
        {
            if (SceneCue is SceneModelClip)
            {
                return ((SceneModelClip)SceneCue).EndFrame;
            }

            if (SceneCue is SceneAnimation)
            {
                return ((SceneAnimation)SceneCue).StopFrame;
            }

            return -1;
        }
    }
}
