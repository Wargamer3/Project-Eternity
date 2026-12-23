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
    /// The choices of a scene as a tree: each question, its answers on its right, the questions they ask in turn, and where they all lead in the last column.
    /// </summary>
    public sealed class SceneChoiceTree
    {
        public const int ConditionHeight = 17;
        private const int BoxHeight = 44;
        private const int BoxWidth = 156;
        private const int ColumnGap = 36;
        private const int RowGap = 10;
        private const int TreeMargin = 12;
        public static readonly Color QuestionColor = Color.FromArgb(34, 140, 66);
        private static readonly Color SceneColor = Color.FromArgb(63, 72, 204);
        private static readonly Color ExitColor = Color.FromArgb(74, 90, 100);
        private readonly SceneShownPath ShownPath;
        public readonly List<SceneChoiceBox> ListBox;
        // The places the answers of the question being placed lead to.
        private readonly List<SceneChoiceBox> ListPlaceBox;
        private int LastColumn;
        private int NextRowY;

        public SceneChoiceTree(SceneShownPath ShownPath)
        {
            this.ShownPath = ShownPath;
            ListBox = new List<SceneChoiceBox>();
            ListPlaceBox = new List<SceneChoiceBox>();
        }

        public void Read(CinematicScene Scene)
        {
            ListBox.Clear();
            NextRowY = TreeMargin;
            LastColumn = GetColumnCount(Scene);
            foreach (SceneDialogue Question in GetQuestions(Scene))
            {
                int FirstRowY = NextRowY;
                ListPlaceBox.Clear();
                AddQuestion(Question, 0);
                AddPlaces(FirstRowY);
            }
        }

        public Size GetSize()
        {
            if (ListBox.Count == 0)
            {
                return Size.Empty;
            }

            return new Size(GetColumnX(LastColumn + 1) - ColumnGap + TreeMargin, NextRowY);
        }

        private static int GetColumnX(int Column)
        {
            return TreeMargin + Column * (BoxWidth + ColumnGap);
        }

        private static List<SceneDialogue> GetQuestions(CinematicScene Timeline)
        {
            List<SceneDialogue> ListQuestion = new List<SceneDialogue>();
            foreach (SceneDialogue Dialogue in SceneShownPath.GetDialogues(Timeline))
            {
                if (Dialogue.ListAnswer.Count > 0)
                {
                    ListQuestion.Add(Dialogue);
                }
            }

            return ListQuestion;
        }

        /// <summary>
        /// The columns the questions of a timeline and their answers need: two, and as many again for a question asked by an answer.
        /// </summary>
        private static int GetColumnCount(CinematicScene Timeline)
        {
            int ColumnCount = 0;
            foreach (SceneDialogue Question in GetQuestions(Timeline))
            {
                foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
                {
                    ColumnCount = Math.Max(ColumnCount, 2 + GetColumnCount(QuestionAnswer.Timeline));
                }
            }

            return ColumnCount;
        }

        private SceneChoiceBox AddQuestion(SceneDialogue Question, int Column)
        {
            string Title = string.Empty;
            string Detail = "Asked at frame " + ShownPath.GetHolderFrame(Question);
            if (Question.ListPage.Count > 0)
            {
                Title = Question.ListPage[Question.ListPage.Count - 1].Text.Replace("\r", string.Empty).Replace('\n', ' ');
            }

            if (!Question.AsksChoice() || Question.ListPage.Count == 0)
            {
                Detail = "Never asked: doesn't wait";
            }

            SceneChoiceBox QuestionBox = new SceneChoiceBox(Question, null, string.Empty, QuestionColor, Title, Detail, string.Empty);
            ListBox.Add(QuestionBox);
            foreach (SceneAnswer QuestionAnswer in Question.ListAnswer)
            {
                QuestionBox.ListNextBox.Add(AddAnswer(QuestionAnswer, Column + 1));
            }

            PlaceBox(QuestionBox, Column);
            if (Question.CanOfferNothing())
            {
                QuestionBox.PassY = NextRowY;
                NextRowY += RowGap * 2;
                QuestionBox.ListNextBox.Add(GetRestPlace(Question));
            }

            return QuestionBox;
        }

        private SceneChoiceBox AddAnswer(SceneAnswer Answer, int Column)
        {
            string Detail = "Shows nothing";
            if (Answer.GetLength() > 0)
            {
                Detail = (Answer.GetLength() / Timeline.FramesPerSeconds).ToString("0.0", CultureInfo.CurrentCulture) + " s";
            }

            Color BoxColor = SceneBoxLayout.AnswerColor;
            if (Answer.Automatic)
            {
                BoxColor = SceneBoxLayout.AutomaticColor;
            }

            SceneChoiceBox AnswerBox = new SceneChoiceBox(null, Answer, string.Empty, BoxColor, Answer.Text, Detail, ShownPath.GetConditionText(Answer));
            ListBox.Add(AnswerBox);
            foreach (SceneDialogue Question in GetQuestions(Answer.Timeline))
            {
                AnswerBox.ListNextBox.Add(AddQuestion(Question, Column + 1));
            }

            PlaceBox(AnswerBox, Column);
            if (AnswerBox.ListNextBox.Count == 0)
            {
                AnswerBox.ListNextBox.Add(GetPlace(Answer));
            }

            return AnswerBox;
        }

        /// <summary>
        /// Puts a box on a row of its own, or in the middle of those it leads to.
        /// </summary>
        private void PlaceBox(SceneChoiceBox Box, int Column)
        {
            int Y = NextRowY;
            int Height = BoxHeight;
            if (Box.Condition.Length > 0)
            {
                Height += ConditionHeight;
            }

            if (Box.ListNextBox.Count > 0)
            {
                Y = (Box.ListNextBox[0].Bounds.Y + Box.ListNextBox[Box.ListNextBox.Count - 1].Bounds.Bottom - Height) / 2;
            }

            NextRowY = Math.Max(NextRowY, Y + Height + RowGap);
            Box.Bounds = new Rectangle(GetColumnX(Column), Y, BoxWidth, Height);
        }

        /// <summary>
        /// Where an answer leads in the end: one that goes on with the answer that asked its question leads where that one does.
        /// </summary>
        private SceneChoiceBox GetPlace(SceneAnswer Answer)
        {
            switch (Answer.Destination)
            {
                case SceneAnswer.Destinations.AnotherScene:
                    string SceneName = Path.GetFileNameWithoutExtension(Answer.NextScenePath);
                    if (SceneName.Length == 0)
                    {
                        SceneName = "No scene chosen yet";
                    }

                    return AddPlace(new SceneChoiceBox(null, null, Answer.NextScenePath, ExitColor, SceneName, "Another scene", string.Empty));

                case SceneAnswer.Destinations.EndScene:
                    return AddPlace(new SceneChoiceBox(null, null, string.Empty, ExitColor, "End", "The scene stops there", string.Empty));

                default:
                    return GetRestPlace(ShownPath.GetQuestion(Answer));
            }
        }

        /// <summary>
        /// Where the timeline of a question leads after it.
        /// </summary>
        private SceneChoiceBox GetRestPlace(SceneDialogue Question)
        {
            SceneAnswer AskingAnswer = ShownPath.GetAnswer(ShownPath.GetTimeline(Question));
            if (AskingAnswer != null)
            {
                return GetPlace(AskingAnswer);
            }

            return AddPlace(new SceneChoiceBox(null, null, string.Empty, SceneColor, "Scene goes on", "From frame " + (ShownPath.GetHolderFrame(Question) + 1), string.Empty));
        }

        /// <summary>
        /// Adds a place, or gives back the same one when other answers already lead to it.
        /// </summary>
        private SceneChoiceBox AddPlace(SceneChoiceBox PlaceBox)
        {
            foreach (SceneChoiceBox KnownBox in ListPlaceBox)
            {
                if (KnownBox.Title == PlaceBox.Title && KnownBox.ScenePath == PlaceBox.ScenePath && KnownBox.Detail == PlaceBox.Detail)
                {
                    return KnownBox;
                }
            }

            ListPlaceBox.Add(PlaceBox);
            return PlaceBox;
        }

        /// <summary>
        /// Puts each place in front of the boxes that lead to it, one under the other.
        /// </summary>
        private void AddPlaces(int FirstRowY)
        {
            foreach (SceneChoiceBox PlaceBox in ListPlaceBox)
            {
                int FirstY = int.MaxValue;
                int LastY = 0;
                foreach (SceneChoiceBox LeadingBox in ListBox)
                {
                    if (LeadingBox.ListNextBox.Contains(PlaceBox))
                    {
                        FirstY = Math.Min(FirstY, LeadingBox.Bounds.Y);
                        LastY = Math.Max(LastY, LeadingBox.Bounds.Bottom);
                    }
                }

                PlaceBox.Bounds = new Rectangle(GetColumnX(LastColumn), (FirstY + LastY - BoxHeight) / 2, BoxWidth, BoxHeight);
            }

            ListPlaceBox.Sort(CompareRows);
            int FreeY = FirstRowY;
            foreach (SceneChoiceBox PlaceBox in ListPlaceBox)
            {
                PlaceBox.Bounds.Y = Math.Max(FreeY, PlaceBox.Bounds.Y);
                FreeY = PlaceBox.Bounds.Bottom + RowGap;
                ListBox.Add(PlaceBox);
            }

            NextRowY = Math.Max(NextRowY, FreeY) + RowGap;
        }

        private static int CompareRows(SceneChoiceBox FirstBox, SceneChoiceBox SecondBox)
        {
            return FirstBox.Bounds.Y.CompareTo(SecondBox.Bounds.Y);
        }

        /// <summary>
        /// Whether the shown path goes through a link of the tree.
        /// </summary>
        public bool IsOnPath(SceneChoiceBox Box, SceneChoiceBox NextBox)
        {
            if (NextBox.Answer != null)
            {
                return ShownPath.IsOnRoute(NextBox.Answer);
            }

            if (Box.Answer != null)
            {
                return ShownPath.IsOnRoute(Box.Answer);
            }

            // The path passes a question that offers it nothing.
            return ShownPath.Reaches(Box.Question) && ShownPath.OffersNothing(Box.Question);
        }

        /// <summary>
        /// Whether the shown path can't give the answer of a box.
        /// </summary>
        public bool IsClosed(SceneChoiceBox Box)
        {
            return Box.Answer != null && !ShownPath.IsOffered(Box.Answer);
        }

        public SceneChoiceBox GetBoxAt(Point Location)
        {
            foreach (SceneChoiceBox Box in ListBox)
            {
                if (Box.Bounds.Contains(Location))
                {
                    return Box;
                }
            }

            return null;
        }
    }
}
