using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The sounds and the music that start in a box of a path and go on in the next ones, and the lines laid on its animations.
    /// </summary>
    public sealed class SceneLastingCues
    {
        private const string MusicSign = "♪ ";
        private const string PlayerName = "Player";
        private static readonly Color SoundColor = Color.FromArgb(58, 98, 122);
        private static readonly Color MusicColor = Color.FromArgb(132, 76, 112);
        private readonly SceneSoundLengths SoundLengths;
        private readonly Dictionary<SceneBox, int> DicStartByBox;
        private readonly Dictionary<SceneBox, int> DicEndByBox;
        // What plays under each name: the next sound of that name replaces it. The music without a name plays under an empty one.
        private readonly Dictionary<string, SceneLastingCue> DicCueByName;
        private SceneLastingCue LastLine;
        // In the order they start.
        public readonly List<SceneLastingCue> ListCue;

        public SceneLastingCues(SceneShownPath ShownPath, CinematicScene Route, SceneSoundLengths SoundLengths)
        {
            this.SoundLengths = SoundLengths;
            DicStartByBox = new Dictionary<SceneBox, int>();
            DicEndByBox = new Dictionary<SceneBox, int>();
            DicCueByName = new Dictionary<string, SceneLastingCue>();
            ListCue = new List<SceneLastingCue>();
            int StoryFrame = 0;
            foreach (SceneRoutePart BoxPart in Route.GetRouteParts())
            {
                SceneBox PlayedBox = ShownPath.GetBox(BoxPart.Timeline);
                DicStartByBox.Add(PlayedBox, StoryFrame);
                StoryFrame = ReadBox(PlayedBox, StoryFrame);
                DicEndByBox.Add(PlayedBox, StoryFrame);
            }

            for (int C = ListCue.Count - 1; C >= 0; C--)
            {
                SceneLastingCue Cue = ListCue[C];
                Cue.End = Math.Min(Cue.End, StoryFrame);
                if (Cue.Entry is SceneAudio && Cue.End <= DicEndByBox[Cue.Box])
                {
                    ListCue.RemoveAt(C);
                    continue;
                }

                foreach (SceneBox PlayedBox in DicStartByBox.Keys)
                {
                    if (PlaysDuring(Cue, PlayedBox) && DicStartByBox[PlayedBox] > DicStartByBox[Cue.LastBox])
                    {
                        Cue.LastBox = PlayedBox;
                    }
                }
            }
        }

        public bool GoesThrough(SceneBox Box)
        {
            return DicStartByBox.ContainsKey(Box);
        }

        /// <summary>
        /// Whether a cue plays during a box the path goes through.
        /// </summary>
        public bool PlaysDuring(SceneLastingCue Cue, SceneBox Box)
        {
            return Cue.End > DicStartByBox[Box] && Cue.Start < DicEndByBox[Box];
        }

        /// <summary>
        /// The part of a box played before a story frame, from 0 to 1.
        /// </summary>
        public double GetPlayedPart(SceneBox Box, int StoryFrame)
        {
            double BoxLength = DicEndByBox[Box] - DicStartByBox[Box];
            return Math.Clamp((StoryFrame - DicStartByBox[Box]) / BoxLength, 0, 1);
        }

        /// <summary>
        /// Reads what a box starts and returns the story frame after its last one.
        /// </summary>
        private int ReadBox(SceneBox Box, int BoxStart)
        {
            List<SceneEvent> ListStart = GetOrderedAudio(Box.Timeline);
            foreach (SceneDialogue Dialogue in Box.Timeline.GetShownDialogues())
            {
                // The sounds of its frame start before it.
                InsertInOrder(ListStart, Dialogue);
            }

            int PageFrameCount = 0;
            foreach (SceneEvent StartedCue in ListStart)
            {
                int StoryFrame = BoxStart + StartedCue.Frame + PageFrameCount;
                if (StartedCue is SceneAudio)
                {
                    ReadAudio((SceneAudio)StartedCue, StartedCue, Box, StoryFrame);
                }
                else
                {
                    PageFrameCount += ReadDialogue((SceneDialogue)StartedCue, Box, StoryFrame);
                }
            }

            return BoxStart + Box.Timeline.FrameCount + PageFrameCount;
        }

        private static List<SceneEvent> GetOrderedAudio(CinematicScene AudioTimeline)
        {
            List<SceneEvent> ListOrderedAudio = new List<SceneEvent>();
            foreach (SceneAudio Audio in AudioTimeline.ListAudio)
            {
                InsertInOrder(ListOrderedAudio, Audio);
            }

            return ListOrderedAudio;
        }

        private static void InsertInOrder(List<SceneEvent> ListOrderedCue, SceneEvent NextCue)
        {
            int CueIndex = ListOrderedCue.Count;
            while (CueIndex > 0 && ListOrderedCue[CueIndex - 1].Frame > NextCue.Frame)
            {
                CueIndex--;
            }

            ListOrderedCue.Insert(CueIndex, NextCue);
        }

        /// <summary>
        /// Reads a line, or the sounds of a dialogue that waits. Returns how many story frames the pages of the dialogue take.
        /// </summary>
        private int ReadDialogue(SceneDialogue Dialogue, SceneBox Box, int StoryFrame)
        {
            if (LastLine != null)
            {
                // The next dialogue takes the place of a line that isn't over.
                LastLine.End = Math.Min(LastLine.End, StoryFrame);
                LastLine = null;
            }

            if (!Dialogue.WaitForConfirm)
            {
                LastLine = new SceneLastingCue(Dialogue, Box, GetLineName(Dialogue.ListPage[0]), SceneBoxLayout.DialogueColor, StoryFrame, StoryFrame + Math.Max(1, Dialogue.Duration));
                ListCue.Add(LastLine);
                return 0;
            }

            int PageFrameCount = 0;
            foreach (SceneDialoguePage Page in Dialogue.ListPage)
            {
                if (Page.HasMotion())
                {
                    // A page starts one story frame after what plays before it.
                    PageFrameCount++;
                    foreach (SceneEvent PageAudio in GetOrderedAudio(Page.Motion))
                    {
                        ReadAudio((SceneAudio)PageAudio, Dialogue, Box, StoryFrame + PageFrameCount + PageAudio.Frame);
                    }

                    PageFrameCount += Page.Motion.GetMotionLength();
                }
            }

            return PageFrameCount;
        }

        private static string GetLineName(SceneDialoguePage Page)
        {
            string LineText = Page.Text.Replace("\r", string.Empty).Replace('\n', ' ');
            string SpeakerName = Page.GetSpeakerName(PlayerName);
            if (LineText.Length == 0)
            {
                return "Line without text";
            }

            if (SpeakerName.Length == 0)
            {
                return LineText;
            }

            return SpeakerName + ": " + LineText;
        }

        private void ReadAudio(SceneAudio Audio, SceneEvent Entry, SceneBox Box, int StoryFrame)
        {
            switch (Audio.Operation)
            {
                case SceneAudio.Operations.Sound:
                    StartSound(Audio, Entry, Box, StoryFrame, SoundColor, string.Empty);
                    break;

                case SceneAudio.Operations.StartMusic:
                    StartSound(Audio, Entry, Box, StoryFrame, MusicColor, MusicSign);
                    break;

                case SceneAudio.Operations.StopSound:
                    if (Audio.InstanceName.Length > 0)
                    {
                        StopSound(Audio.InstanceName, StoryFrame + Audio.Duration);
                    }

                    break;

                case SceneAudio.Operations.StopMusic:
                    StopSound(Audio.InstanceName, StoryFrame + Audio.Duration);
                    break;
            }
        }

        private void StartSound(SceneAudio Audio, SceneEvent Entry, SceneBox Box, int StoryFrame, Color CueColor, string Sign)
        {
            if (Audio.SoundPath.Length == 0)
            {
                return;
            }

            // Sounds without a name play over one another, once each.
            bool TakesPlace = Audio.InstanceName.Length > 0 || Audio.Operation == SceneAudio.Operations.StartMusic;
            int End = int.MaxValue;
            if (!Audio.Loop || !TakesPlace)
            {
                End = StoryFrame + SoundLengths.GetLength(Audio.SoundPath);
            }

            SceneLastingCue StartedCue = new SceneLastingCue(Entry, Box, Sign + Path.GetFileNameWithoutExtension(Audio.SoundPath), CueColor, StoryFrame, End);
            ListCue.Add(StartedCue);
            if (TakesPlace)
            {
                StopSound(Audio.InstanceName, StoryFrame);
                DicCueByName.Add(Audio.InstanceName, StartedCue);
            }
        }

        private void StopSound(string InstanceName, int StoryFrame)
        {
            SceneLastingCue StoppedCue;
            if (DicCueByName.Remove(InstanceName, out StoppedCue))
            {
                StoppedCue.End = Math.Min(StoppedCue.End, StoryFrame);
            }
        }
    }
}
