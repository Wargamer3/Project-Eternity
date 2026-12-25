using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Where the boxes of a scene stand on the main timeline: one after the other, on as many rows as they need.
    /// After a question, each answer has its own boxes on the rows below, and the rest of the scene goes on under them.
    /// </summary>
    public sealed class SceneBoxLayout
    {
        public const int BoxHeight = 68;
        public const int RowGap = 12;
        private const int BoxMargin = 12;
        private const int BoxGap = 4;
        private const int AnswerIndent = 28;
        private const int StopWidth = 142;
        private const int ShortestWidth = 124;
        private const int LongestWidth = 260;
        private const int BarHeight = 14;
        private const int BarGap = 2;
        private const int NarrowestBar = 6;
        public static readonly Color AnswerColor = Color.FromArgb(122, 63, 168);
        public static readonly Color AutomaticColor = Color.FromArgb(26, 118, 134);
        private static readonly Color AnimationColor = Color.FromArgb(63, 72, 204);
        public static readonly Color DialogueColor = Color.FromArgb(34, 140, 66);
        public static readonly Color ButtonColor = Color.FromArgb(186, 52, 92);
        private static readonly Color SignalColor = Color.FromArgb(178, 98, 24);
        private static readonly Color ExitColor = Color.FromArgb(74, 90, 100);
        private readonly SceneShownPath ShownPath;
        private readonly SceneBandCues BandCues;
        private readonly int ViewWidth;
        // The box whose end the mouse holds and the length it gives it; null for none.
        private readonly SceneBox StretchedBox;
        private readonly int StretchedLength;
        private readonly Dictionary<SceneBox, string> DicTitleByBox;
        public readonly List<SceneBoxPlace> ListPlace;
        // What plays above the boxes.
        public readonly List<SceneCueBar> ListBar;
        private int X;
        private int Y;
        private bool RowEnded;
        private int DialogueCount;
        private int AnimationCount;

        public SceneBoxLayout(SceneShownPath ShownPath, SceneBandCues BandCues, int ViewWidth, SceneBox StretchedBox, int StretchedLength)
        {
            this.ShownPath = ShownPath;
            this.BandCues = BandCues;
            this.ViewWidth = ViewWidth;
            this.StretchedBox = StretchedBox;
            this.StretchedLength = StretchedLength;
            DicTitleByBox = new Dictionary<SceneBox, string>();
            ListPlace = new List<SceneBoxPlace>();
            ListBar = new List<SceneCueBar>();
            X = BoxMargin;
            Y = BoxMargin;
            AddBoxes(ShownPath.Scene, BoxMargin, false);
            AddBars();
        }

        public int GetHeight()
        {
            return Y + BoxHeight + BoxMargin;
        }

        /// <summary>
        /// Makes room above each row for the bars of what plays during its boxes. A row without any takes no more height.
        /// </summary>
        private void AddBars()
        {
            int AddedHeight = 0;
            int RowIndex = 0;
            while (RowIndex < ListPlace.Count)
            {
                int NextRowIndex = RowIndex;
                while (NextRowIndex < ListPlace.Count && ListPlace[NextRowIndex].Bounds.Y == ListPlace[RowIndex].Bounds.Y)
                {
                    NextRowIndex++;
                }

                int BandHeight = AddRowBars(RowIndex, NextRowIndex, ListPlace[RowIndex].Bounds.Y + AddedHeight);
                AddedHeight += BandHeight;
                for (int P = RowIndex; P < NextRowIndex; P++)
                {
                    ListPlace[P].Bounds.Offset(0, AddedHeight);
                    ListPlace[P].BandHeight = BandHeight;
                }

                RowIndex = NextRowIndex;
            }

            Y += AddedHeight;
        }

        /// <summary>
        /// Adds the bars of the places of a row, on as many lines as there are at once, and returns the height they take.
        /// </summary>
        private int AddRowBars(int FirstPlace, int EndPlace, int BandY)
        {
            SceneLastingCues LastingCues = null;
            for (int P = FirstPlace; P < EndPlace && LastingCues == null; P++)
            {
                if (ListPlace[P].Box != null)
                {
                    LastingCues = BandCues.GetCues(ListPlace[P].Holder, ListPlace[P].Box);
                }
            }

            if (LastingCues == null)
            {
                return 0;
            }

            // Where the last bar of each line ends.
            List<int> ListLineEnd = new List<int>();
            foreach (SceneLastingCue Cue in LastingCues.ListCue)
            {
                int BarStart = int.MaxValue;
                int BarEnd = 0;
                bool HoldsStart = false;
                for (int P = FirstPlace; P < EndPlace; P++)
                {
                    SceneBoxPlace Place = ListPlace[P];
                    if (Place.Box != null && LastingCues.GoesThrough(Place.Box) && LastingCues.PlaysDuring(Cue, Place.Box))
                    {
                        BarStart = Math.Min(BarStart, GetX(Place, LastingCues.GetPlayedPart(Place.Box, Cue.Start)));
                        BarEnd = GetX(Place, LastingCues.GetPlayedPart(Place.Box, Cue.End));
                        HoldsStart |= Place.Box == Cue.Box;
                    }
                }

                if (BarStart == int.MaxValue)
                {
                    continue;
                }

                int BarLine = 0;
                while (BarLine < ListLineEnd.Count && ListLineEnd[BarLine] > BarStart)
                {
                    BarLine++;
                }

                if (BarLine == ListLineEnd.Count)
                {
                    ListLineEnd.Add(0);
                }

                Rectangle BarBounds = new Rectangle(BarStart, BandY + BarLine * (BarHeight + BarGap), Math.Max(NarrowestBar, BarEnd - BarStart), BarHeight);
                ListLineEnd[BarLine] = BarBounds.Right + BarGap;
                ListBar.Add(new SceneCueBar(Cue, BarBounds, HoldsStart, ListPlace[FirstPlace].LeftOut));
            }

            return ListLineEnd.Count * (BarHeight + BarGap);
        }

        private static int GetX(SceneBoxPlace Place, double PlayedPart)
        {
            return Place.Bounds.X + Convert.ToInt32(Place.Bounds.Width * PlayedPart);
        }

        public string GetTitle(SceneBox Box)
        {
            return DicTitleByBox[Box];
        }

        private void AddBoxes(CinematicScene Holder, int RowX, bool LeftOut)
        {
            int BoxStart = 0;
            for (int B = 0; B < Holder.ListBox.Count; B++)
            {
                SceneBox Box = Holder.ListBox[B];
                SceneBoxPlace BoxPlace = CreateBoxPlace(Holder, B, BoxStart);
                BoxPlace.LeftOut = LeftOut;
                AddPlace(BoxPlace, GetBoxWidth(BoxPlace), RowX);
                DicTitleByBox.Add(Box, BoxPlace.Title);
                BoxStart += Box.Timeline.FrameCount;
                foreach (SceneChoice Question in ShownPath.GetQuestions(Box.Timeline))
                {
                    foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
                    {
                        AddAnswer(QuestionAnswer, RowX + AnswerIndent);
                    }
                }
            }
        }

        private void AddPlace(SceneBoxPlace Place, int PlaceWidth, int RowX)
        {
            if (RowEnded || (X > RowX && X + PlaceWidth > ViewWidth - BoxMargin))
            {
                X = RowX;
                Y += BoxHeight + RowGap;
                RowEnded = false;
            }

            Place.Bounds = new Rectangle(X, Y, PlaceWidth, BoxHeight);
            X += PlaceWidth + BoxGap;
            ListPlace.Add(Place);
        }

        /// <summary>
        /// A longer box is wider, within limits: a short one keeps its name readable and a long one leaves room for the others.
        /// </summary>
        private int GetBoxWidth(SceneBoxPlace BoxPlace)
        {
            if (BoxPlace.Stop != null)
            {
                return StopWidth;
            }

            int Length = BoxPlace.Box.Timeline.FrameCount;
            int BoxWidth = Math.Clamp(ShortestWidth + Length / 4, ShortestWidth, LongestWidth);
            if (BoxPlace.Box == StretchedBox)
            {
                // The end of the box follows the mouse.
                return Math.Max(ShortestWidth / 2, BoxWidth + StretchedLength - Length);
            }

            return BoxWidth;
        }

        private SceneBoxPlace CreateBoxPlace(CinematicScene Holder, int BoxIndex, int BoxStart)
        {
            SceneBox Box = Holder.ListBox[BoxIndex];
            int BoxLength = Box.Timeline.FrameCount;
            SceneBoxPlace BoxPlace = new SceneBoxPlace(Holder, BoxIndex, Box, SceneBoxEdit.GetStop(Box), null);
            SceneDialogue StopDialogue = BoxPlace.Stop as SceneDialogue;
            SceneSignalWait StopSignal = BoxPlace.Stop as SceneSignalWait;
            if (StopDialogue != null)
            {
                BoxPlace.Color = DialogueColor;
                BoxPlace.Title = "Dialogue " + (DialogueCount + 1);
                BoxPlace.AnswerCount = StopDialogue.ListAnswer.Count;
                if (StopDialogue.ListPage.Count > 0)
                {
                    BoxPlace.Detail = StopDialogue.ListPage[0].Text.Replace("\r", string.Empty).Replace('\n', ' ');
                }
            }
            else if (StopSignal != null)
            {
                BoxPlace.Color = SignalColor;
                BoxPlace.Title = "Signal";
                BoxPlace.Detail = StopSignal.SignalName;
            }
            else
            {
                AnimationCount++;
                BoxPlace.Color = AnimationColor;
                BoxPlace.Title = "Animation " + AnimationCount;
                BoxPlace.Detail = "Frames " + BoxStart + "-" + (BoxStart + BoxLength - 1);
                BoxPlace.Duration = GetSeconds(BoxLength);
                SceneAnswer HoldingAnswer = ShownPath.GetAnswer(Holder);
                if (HoldingAnswer != null && HoldingAnswer.GetLength() == 0)
                {
                    // The scene goes on at once after an answer that holds nothing.
                    BoxPlace.Detail = "Nothing in it yet";
                    BoxPlace.Duration = string.Empty;
                }

                if (HoldingAnswer != null || BoxIndex < Holder.ListBox.Count - 1)
                {
                    AddRunningCues(BoxPlace);
                }

                if (Box == StretchedBox)
                {
                    BoxPlace.Detail = BoxLength + " → " + StretchedLength + " frames";
                    BoxPlace.Duration = GetSeconds(StretchedLength);
                }
            }

            BoxPlace.ButtonCount = Box.Timeline.ListButtonPrompt.Count;
            DialogueCount += Box.Timeline.ListDialogue.Count;
            if (Box.Name.Length > 0)
            {
                BoxPlace.Title = Box.Name;
            }

            return BoxPlace;
        }

        /// <summary>
        /// Names a button to press: the one of the game, and how many times when once isn't enough.
        /// </summary>
        public static string GetButtonName(SceneButtonPrompt Prompt)
        {
            string ButtonName = "Press " + Prompt.Button;
            if (Prompt.PressCount > 1)
            {
                ButtonName += " × " + Prompt.PressCount;
            }

            return ButtonName;
        }

        private static string GetSeconds(int Length)
        {
            return (Length / Timeline.FramesPerSeconds).ToString("0.0", CultureInfo.CurrentCulture) + " s";
        }

        /// <summary>
        /// Names what starts in a box and ends in a later one, without the sounds and the lines, that have bars. The others show on the stage until something replaces them.
        /// </summary>
        private static void AddRunningCues(SceneBoxPlace BoxPlace)
        {
            CinematicScene BoxTimeline = BoxPlace.Box.Timeline;
            int BoxLength = BoxTimeline.FrameCount;
            foreach (SceneModelClip ModelClip in BoxTimeline.ListModelClip)
            {
                if (ModelClip.EndFrame > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add(ModelClip.ModelName + " — " + ModelClip.Clip);
                }
            }

            foreach (SceneAnimation AnimationClip in BoxTimeline.ListAnimation)
            {
                if (AnimationClip.StopFrame > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add(AnimationClip.Name);
                }
            }

            foreach (SceneFade Fade in BoxTimeline.ListFade)
            {
                if (Fade.Frame + Fade.Duration > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add("The screen fade");
                }
            }

            foreach (SceneColorGrade ColorGrade in BoxTimeline.ListColorGrade)
            {
                if (ColorGrade.Frame + ColorGrade.BlendFrames > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add("The change of colors");
                }
            }

            foreach (SceneFilmLook FilmLook in BoxTimeline.ListFilmLook)
            {
                if (FilmLook.Frame + FilmLook.BlendFrames > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add("The change of film look");
                }
            }

            foreach (SceneShake Shake in BoxTimeline.ListShake)
            {
                if (Shake.Frame + Shake.Duration > BoxLength)
                {
                    BoxPlace.ListRunningCue.Add("The camera shake");
                }
            }
        }

        private void AddAnswer(SceneAnswer Answer, int RowX)
        {
            SceneBoxPlace Heading = new SceneBoxPlace(Answer.Timeline, 0, null, null, Answer);
            Heading.LeftOut = ShownPath.IsLeftOut(Answer);
            Heading.Title = Answer.Text;
            Heading.Condition = ShownPath.GetConditionText(Answer);
            Heading.Detail = "Shows nothing";
            if (Answer.GetLength() > 0)
            {
                Heading.Detail = GetSeconds(Answer.GetLength());
            }

            Heading.Color = AnswerColor;
            if (Answer.Automatic)
            {
                Heading.Color = AutomaticColor;
            }

            RowEnded = true;
            AddPlace(Heading, StopWidth, RowX);
            int BoxesX = RowX;
            if (X + LongestWidth <= ViewWidth - BoxMargin)
            {
                // Its boxes stay on the right of its heading, on every row they need.
                BoxesX = X;
            }

            AddBoxes(Answer.Timeline, BoxesX, Heading.LeftOut);
            if (Answer.Destination != SceneAnswer.Destinations.ContinueScene)
            {
                SceneBoxPlace Exit = CreateExit(Answer);
                Exit.LeftOut = Heading.LeftOut;
                AddPlace(Exit, ShortestWidth, BoxesX);
            }

            RowEnded = true;
        }

        private static SceneBoxPlace CreateExit(SceneAnswer Answer)
        {
            SceneBoxPlace Exit = new SceneBoxPlace(Answer.Timeline, Answer.Timeline.ListBox.Count, null, null, null);
            Exit.Color = ExitColor;
            Exit.Title = "End";
            Exit.Detail = "The scene stops there";
            if (Answer.Destination == SceneAnswer.Destinations.AnotherScene)
            {
                Exit.ScenePath = Answer.NextScenePath;
                Exit.Title = Path.GetFileNameWithoutExtension(Answer.NextScenePath);
                Exit.Detail = "Another scene";
                if (Answer.NextScenePath.Length == 0)
                {
                    Exit.Title = "No scene chosen yet";
                }
            }

            return Exit;
        }
    }
}
