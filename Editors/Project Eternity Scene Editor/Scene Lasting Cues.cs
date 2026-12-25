using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The sounds and the music that start in a box of a path and go on in the next ones, the lines laid on its animations, and the buttons the player has to press.
    /// </summary>
    public sealed class SceneLastingCues
    {
        private const string MusicSign = "♪ ";
        private const string PlayerName = "Player";
        private static readonly Color SoundColor = Color.FromArgb(58, 98, 122);
        private static readonly Color MusicColor = Color.FromArgb(132, 76, 112);
        private readonly SceneSoundLengths SoundLengths;
        // What the path plays of each box, in the order of the story.
        private readonly List<SceneStoryPart> ListPart;
        private readonly HashSet<SceneBox> SetPlayedBox;
        // What plays under each name: the next sound of that name replaces it. The music without a name plays under an empty one.
        private readonly Dictionary<string, SceneLastingCue> DicCueByName;
        private SceneLastingCue LastLine;
        private SceneLastingCue LastButton;
        // In the order they start.
        public readonly List<SceneLastingCue> ListCue;

        public SceneLastingCues(SceneShownPath ShownPath, CinematicScene Route, SceneSoundLengths SoundLengths)
        {
            this.SoundLengths = SoundLengths;
            ListPart = new List<SceneStoryPart>();
            SetPlayedBox = new HashSet<SceneBox>();
            DicCueByName = new Dictionary<string, SceneLastingCue>();
            ListCue = new List<SceneLastingCue>();
            int StoryFrame = 0;
            List<SceneRoutePart> ListRoutePart = Route.GetRouteParts();
            for (int P = 0; P < ListRoutePart.Count; P++)
            {
                int NextFrame = Route.FrameCount;
                if (P + 1 < ListRoutePart.Count)
                {
                    NextFrame = ListRoutePart[P + 1].Frame;
                }

                SceneRoutePart BoxPart = ListRoutePart[P];
                SceneStoryPart StoryPart = new SceneStoryPart(ShownPath.GetBox(BoxPart.Timeline), BoxPart.TimelineFrame, BoxPart.GetTimelineFrame(NextFrame), StoryFrame);
                ListPart.Add(StoryPart);
                SetPlayedBox.Add(StoryPart.Box);
                ReadPart(StoryPart);
                StoryFrame = StoryPart.End;
            }

            for (int C = ListCue.Count - 1; C >= 0; C--)
            {
                SceneLastingCue Cue = ListCue[C];
                Cue.End = Math.Min(Cue.End, StoryFrame);
                foreach (SceneStoryPart PlayedPart in ListPart)
                {
                    if (PlaysDuring(Cue, PlayedPart))
                    {
                        Cue.LastBox = PlayedPart.Box;
                    }
                }

                if (Cue.Entry is SceneAudio && StaysInPart(Cue))
                {
                    ListCue.RemoveAt(C);
                }
            }
        }

        private static bool PlaysDuring(SceneLastingCue Cue, SceneStoryPart PlayedPart)
        {
            return Cue.End > PlayedPart.Start && Cue.Start < PlayedPart.End;
        }

        // Whether a cue ends before the path goes to another box, or to an answer.
        private bool StaysInPart(SceneLastingCue Cue)
        {
            foreach (SceneStoryPart PlayedPart in ListPart)
            {
                if (Cue.Start < PlayedPart.End)
                {
                    return Cue.End <= PlayedPart.End;
                }
            }

            return true;
        }

        public bool GoesThrough(SceneBox Box)
        {
            return SetPlayedBox.Contains(Box);
        }

        /// <summary>
        /// Whether a cue plays during a box the path goes through.
        /// </summary>
        public bool PlaysDuring(SceneLastingCue Cue, SceneBox Box)
        {
            foreach (SceneStoryPart PlayedPart in ListPart)
            {
                if (PlayedPart.Box == Box && PlaysDuring(Cue, PlayedPart))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The part of a box played before a story frame, from 0 to 1.
        /// </summary>
        public double GetPlayedPart(SceneBox Box, int StoryFrame)
        {
            double BoxLength = Box.Timeline.FrameCount;
            double PlayedLength = 0;
            foreach (SceneStoryPart PlayedPart in ListPart)
            {
                if (PlayedPart.Box == Box && PlayedPart.Start <= StoryFrame)
                {
                    double StoryLength = PlayedPart.End - PlayedPart.Start;
                    double PartShare = Math.Min(1, (StoryFrame - PlayedPart.Start) / StoryLength);
                    PlayedLength = PlayedPart.FirstFrame + PartShare * (PlayedPart.EndFrame - PlayedPart.FirstFrame);
                }
            }

            return Math.Min(1, PlayedLength / BoxLength);
        }

        /// <summary>
        /// Reads what a part of a box starts, and the story frame after its last one.
        /// </summary>
        private void ReadPart(SceneStoryPart PlayedPart)
        {
            SceneBox Box = PlayedPart.Box;
            List<SceneEvent> ListStart = GetOrderedAudio(Box.Timeline);
            foreach (SceneDialogue Dialogue in Box.Timeline.GetShownDialogues())
            {
                // The sounds of its frame start before it.
                InsertInOrder(ListStart, Dialogue);
            }

            foreach (SceneButtonPrompt Prompt in Box.Timeline.ListButtonPrompt)
            {
                InsertInOrder(ListStart, Prompt);
            }

            int PageFrameCount = 0;
            foreach (SceneEvent StartedCue in ListStart)
            {
                if (StartedCue.Frame < PlayedPart.FirstFrame || StartedCue.Frame >= PlayedPart.EndFrame)
                {
                    continue;
                }

                int StoryFrame = PlayedPart.Start + StartedCue.Frame - PlayedPart.FirstFrame + PageFrameCount;
                SceneButtonPrompt Prompt = StartedCue as SceneButtonPrompt;
                if (StartedCue is SceneAudio)
                {
                    ReadAudio((SceneAudio)StartedCue, StartedCue, Box, StoryFrame);
                }
                else if (Prompt != null)
                {
                    LastButton = new SceneLastingCue(Prompt, Box, SceneBoxLayout.GetButtonName(Prompt), SceneBoxLayout.ButtonColor, StoryFrame, StoryFrame + Math.Max(1, Prompt.Duration));
                    ListCue.Add(LastButton);
                }
                else
                {
                    int DialogueLength = ReadDialogue((SceneDialogue)StartedCue, Box, StoryFrame);
                    PageFrameCount += DialogueLength;
                    if (LastButton != null && LastButton.End > StoryFrame)
                    {
                        // The time to press it stops while a dialogue holds the scene.
                        LastButton.End += DialogueLength;
                    }
                }
            }

            PlayedPart.End = PlayedPart.Start + PlayedPart.EndFrame - PlayedPart.FirstFrame + PageFrameCount;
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
