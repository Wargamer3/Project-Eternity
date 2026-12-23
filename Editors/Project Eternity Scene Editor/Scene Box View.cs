using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The boxes of a scene and of its answers. The mouse selects them, moves them, makes them longer or shorter, and shows their frames.
    /// </summary>
    public sealed class SceneBoxView : Control
    {
        private enum PressedActions { None, Press, Scrub, Move, Stretch }

        private const int EdgeWidth = 7;
        // The bottom of an animation box shows its frames under the mouse; the rest takes hold of the box.
        private const int StripHeight = 9;
        private const int ConditionHeight = 17;
        private const int ScrollStep = 24;
        private const int ScrollDelay = 40;
        private static readonly Color ConditionColor = Color.FromArgb(235, 190, 70);
        private readonly SceneShownPath ShownPath;
        private readonly Panel ScrollPanel;
        private readonly Font TitleFont;
        private readonly ToolTip PlaceTip;
        // Scrolls while a box is held above or below what is shown.
        private readonly Timer ScrollTimer;
        private SceneBoxLayout BoxLayout;
        private SceneBox _SelectedBox;
        private SceneAnswer _SelectedAnswer;
        // The box the playhead is on, and its frame.
        private SceneBox ShownBox;
        private int _Frame;
        private PressedActions PressedAction;
        private Point PressLocation;
        private int _StretchedLength;
        // Where the moved box goes when the mouse is released: beside a place, on its right or its left; null where it can't go.
        private SceneBoxPlace DropPlace;
        private bool DropsAfter;
        private string _OpenedScenePath;

        public event EventHandler SelectionChanged;
        public event EventHandler FrameChanged;
        public event EventHandler SelectionOpened;
        public event EventHandler SceneOpened;
        public event EventHandler BoxStretched;
        public event EventHandler BoxMoved;
        public event MouseEventHandler MenuRequested;

        // The selected box; null when an answer is selected, or nothing.
        public SceneBox SelectedBox
        {
            get
            {
                return _SelectedBox;
            }
        }

        // The answer whose heading is selected.
        public SceneAnswer SelectedAnswer
        {
            get
            {
                return _SelectedAnswer;
            }
        }

        // The frame of the shown box.
        public int Frame
        {
            get
            {
                return _Frame;
            }
        }

        // The length the mouse gave to the selected box.
        public int StretchedLength
        {
            get
            {
                return _StretchedLength;
            }
        }

        public string OpenedScenePath
        {
            get
            {
                return _OpenedScenePath;
            }
        }

        // The scene or the answer the selected box was moved to, and its place among the boxes there.
        public CinematicScene DropHolder
        {
            get
            {
                return DropPlace.Holder;
            }
        }

        public int DropIndex
        {
            get
            {
                if (DropsAfter && DropPlace.Box != null)
                {
                    return DropPlace.BoxIndex + 1;
                }

                return DropPlace.BoxIndex;
            }
        }

        public SceneBoxView(SceneShownPath ShownPath, Panel ScrollPanel)
        {
            this.ShownPath = ShownPath;
            this.ScrollPanel = ScrollPanel;
            _OpenedScenePath = string.Empty;
            TitleFont = new Font(Font, FontStyle.Bold);
            PlaceTip = new ToolTip();
            ScrollTimer = new Timer();
            ScrollTimer.Interval = ScrollDelay;
            ScrollTimer.Tick += ScrollToMouse;
            Dock = DockStyle.Top;
            DoubleBuffered = true;
            ForeColor = Color.White;
            BackColor = Color.FromArgb(25, 33, 39);
            PlaceBoxes();
            ScrollPanel.ClientSizeChanged += ChangeWidth;
        }

        private void ChangeWidth(object sender, EventArgs e)
        {
            PlaceBoxes();
        }

        /// <summary>
        /// Puts the boxes of the scene at their places again.
        /// </summary>
        public void PlaceBoxes()
        {
            SceneBox StretchedBox = null;
            if (PressedAction == PressedActions.Stretch)
            {
                StretchedBox = _SelectedBox;
            }

            BoxLayout = new SceneBoxLayout(ShownPath, ScrollPanel.ClientSize.Width, StretchedBox, _StretchedLength);
            Height = BoxLayout.GetHeight();
            ScrollPanel.AutoScrollMinSize = new Size(0, Height);
            Invalidate();
        }

        public string GetTitle(SceneBox Box)
        {
            return BoxLayout.GetTitle(Box);
        }

        public void ShowFrame(SceneBox Box, int Frame)
        {
            ShownBox = Box;
            _Frame = Frame;
            Invalidate();
        }

        /// <summary>
        /// Selects a box or an answer, or neither.
        /// </summary>
        public void Select(SceneBox Box, SceneAnswer Answer)
        {
            _SelectedBox = Box;
            _SelectedAnswer = Answer;
            Invalidate();
        }

        /// <summary>
        /// Scrolls until the selected box or answer is shown.
        /// </summary>
        public void ScrollToSelection()
        {
            foreach (SceneBoxPlace Place in BoxLayout.ListPlace)
            {
                if (IsSelected(Place))
                {
                    int ShownY = -ScrollPanel.AutoScrollPosition.Y;
                    int ScrollY = Math.Max(ShownY, Place.Bounds.Bottom + SceneBoxLayout.RowGap - ScrollPanel.ClientSize.Height);
                    ScrollPanel.AutoScrollPosition = new Point(0, Math.Min(ScrollY, Place.Bounds.Y - SceneBoxLayout.RowGap));
                }
            }
        }

        private bool IsSelected(SceneBoxPlace Place)
        {
            return (Place.Box != null && Place.Box == _SelectedBox) || (Place.Answer != null && Place.Answer == _SelectedAnswer);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawLinks(e.Graphics);
            foreach (SceneBoxPlace Place in BoxLayout.ListPlace)
            {
                if (Place.Bounds.IntersectsWith(e.ClipRectangle))
                {
                    DrawPlace(e.Graphics, Place);
                }
            }

            if (PressedAction == PressedActions.Move && DropPlace != null)
            {
                int DropX = DropPlace.Bounds.X - 4;
                if (DropsAfter)
                {
                    DropX = DropPlace.Bounds.Right + 1;
                }

                e.Graphics.FillRectangle(Brushes.White, DropX, DropPlace.Bounds.Y - 5, 3, DropPlace.Bounds.Height + 10);
            }
        }

        /// <summary>
        /// Links each question to its answers, that stand on the rows below it.
        /// </summary>
        private void DrawLinks(Graphics Canvas)
        {
            const int LinkOffset = 14;
            Pen LinkPen = new Pen(Color.FromArgb(91, 106, 116), 2);
            foreach (SceneBoxPlace Heading in BoxLayout.ListPlace)
            {
                if (Heading.Answer == null)
                {
                    continue;
                }

                CinematicScene QuestionTimeline = ShownPath.GetTimeline(ShownPath.GetQuestion(Heading.Answer));
                foreach (SceneBoxPlace QuestionPlace in BoxLayout.ListPlace)
                {
                    if (QuestionPlace.Box != null && QuestionPlace.Box.Timeline == QuestionTimeline)
                    {
                        int StartX = QuestionPlace.Bounds.X + LinkOffset;
                        int RowY = QuestionPlace.Bounds.Bottom + SceneBoxLayout.RowGap / 2;
                        int LinkX = Heading.Bounds.X - LinkOffset;
                        int EndY = Heading.Bounds.Y + Heading.Bounds.Height / 2;
                        Canvas.DrawLines(LinkPen, new Point[] { new Point(StartX, QuestionPlace.Bounds.Bottom), new Point(StartX, RowY), new Point(LinkX, RowY), new Point(LinkX, EndY), new Point(Heading.Bounds.X, EndY) });
                    }
                }
            }

            LinkPen.Dispose();
        }

        private void DrawPlace(Graphics Canvas, SceneBoxPlace Place)
        {
            const TextFormatFlags TextFormat = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Rectangle Bounds = Place.Bounds;
            Color PlaceColor = GetShownColor(Place, Place.Color);
            Color TextColor = GetShownColor(Place, ForeColor);
            Color NoteColor = GetShownColor(Place, Color.Gold);
            FillRectangle(Canvas, PlaceColor, Bounds);
            int TextWidth = Bounds.Width - 16;
            int TextY = Bounds.Y + 8;
            if (Place.Condition.Length > 0)
            {
                FillRectangle(Canvas, GetShownColor(Place, ConditionColor), new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, ConditionHeight));
                TextRenderer.DrawText(Canvas, Place.Condition, Font, new Rectangle(Bounds.X + 8, Bounds.Y + 1, TextWidth, ConditionHeight), Color.Black, TextFormat);
                TextY = Bounds.Y + ConditionHeight + 4;
            }

            TextRenderer.DrawText(Canvas, Place.Title, TitleFont, new Rectangle(Bounds.X + 8, TextY, TextWidth, 18), TextColor, TextFormat);
            TextRenderer.DrawText(Canvas, Place.Detail, Font, new Rectangle(Bounds.X + 8, TextY + 19, TextWidth, 16), TextColor, TextFormat);
            Rectangle LastLine = new Rectangle(Bounds.X + 8, Bounds.Y + 42, TextWidth, 16);
            TextRenderer.DrawText(Canvas, Place.Duration, Font, LastLine, TextColor, TextFormat);
            string Note = string.Empty;
            if (Place.AnswerCount == 1)
            {
                Note = "1 answer";
            }
            else if (Place.AnswerCount > 1)
            {
                Note = Place.AnswerCount + " answers";
            }
            else if (Place.ListRunningCue.Count > 0)
            {
                Note = "continues ▸";
            }

            TextRenderer.DrawText(Canvas, Note, Font, LastLine, NoteColor, TextFormat | TextFormatFlags.Right);
            if (Place.Box != null && Place.Stop == null)
            {
                FillRectangle(Canvas, GetShownColor(Place, Color.FromArgb(38, 44, 124)), GetStrip(Place));
            }

            if (Place.Box != null && Place.Box == ShownBox)
            {
                int PlayheadX = Bounds.X;
                if (Place.Stop == null)
                {
                    PlayheadX += _Frame * Bounds.Width / Place.Box.Timeline.FrameCount;
                }

                Canvas.FillRectangle(Brushes.White, PlayheadX, Bounds.Y - 5, 2, Bounds.Height + 10);
            }

            if (Place.Answer != null && _SelectedAnswer != null && SceneShownPath.AreLinked(Place.Answer, _SelectedAnswer))
            {
                DrawOutline(Canvas, ConditionColor, Rectangle.Inflate(Bounds, 3, 3));
            }

            if (IsSelected(Place))
            {
                DrawOutline(Canvas, Color.White, Bounds);
            }
        }

        private static Rectangle GetStrip(SceneBoxPlace Place)
        {
            return new Rectangle(Place.Bounds.X, Place.Bounds.Bottom - StripHeight, Place.Bounds.Width, StripHeight);
        }

        private static void FillRectangle(Graphics Canvas, Color FilledColor, Rectangle Bounds)
        {
            SolidBrush FilledBrush = new SolidBrush(FilledColor);
            Canvas.FillRectangle(FilledBrush, Bounds);
            FilledBrush.Dispose();
        }

        private static void DrawOutline(Graphics Canvas, Color OutlineColor, Rectangle Bounds)
        {
            Pen OutlinePen = new Pen(OutlineColor, 2);
            Canvas.DrawRectangle(OutlinePen, Bounds.X + 1, Bounds.Y + 1, Bounds.Width - 2, Bounds.Height - 2);
            OutlinePen.Dispose();
        }

        /// <summary>
        /// A colour of a place, darker when the shown path goes through another answer.
        /// </summary>
        private Color GetShownColor(SceneBoxPlace Place, Color PlaceColor)
        {
            if (!Place.LeftOut)
            {
                return PlaceColor;
            }

            return Color.FromArgb((PlaceColor.R + BackColor.R * 2) / 3, (PlaceColor.G + BackColor.G * 2) / 3, (PlaceColor.B + BackColor.B * 2) / 3);
        }

        private SceneBoxPlace GetPlaceAt(Point Location)
        {
            foreach (SceneBoxPlace Place in BoxLayout.ListPlace)
            {
                if (Place.Bounds.Contains(Location))
                {
                    return Place;
                }
            }

            return null;
        }

        private static bool IsOnEnd(SceneBoxPlace Place, int X)
        {
            return Place.Box != null && Place.Stop == null && X >= Place.Bounds.Right - EdgeWidth;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            SceneBoxPlace PressedPlace = GetPlaceAt(e.Location);
            if (PressedPlace == null || (PressedPlace.Box == null && PressedPlace.Answer == null))
            {
                return;
            }

            Select(PressedPlace.Box, PressedPlace.Answer);
            SelectionChanged(this, EventArgs.Empty);
            if (e.Button == MouseButtons.Right)
            {
                ScrubTo(PressedPlace, e.X);
                MenuRequested(this, e);
                return;
            }

            if (e.Button != MouseButtons.Left || PressedPlace.Box == null)
            {
                return;
            }

            PressLocation = e.Location;
            Capture = true;
            if (IsOnEnd(PressedPlace, e.X))
            {
                PressedAction = PressedActions.Stretch;
                _StretchedLength = PressedPlace.Box.Timeline.FrameCount;
                return;
            }

            PressedAction = PressedActions.Press;
            if (PressedPlace.Stop == null && GetStrip(PressedPlace).Contains(e.Location))
            {
                PressedAction = PressedActions.Scrub;
            }

            ScrubTo(PressedPlace, e.X);
        }

        /// <summary>
        /// Shows the frame at that place of a box. The heading of an answer has none.
        /// </summary>
        private void ScrubTo(SceneBoxPlace Place, int X)
        {
            if (Place.Box == null)
            {
                return;
            }

            int BoxLength = Place.Box.Timeline.FrameCount;
            ShownBox = Place.Box;
            _Frame = Math.Clamp((X - Place.Bounds.X) * BoxLength / Place.Bounds.Width, 0, BoxLength - 1);
            FrameChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Size DragSize = SystemInformation.DragSize;
            if (PressedAction == PressedActions.Press && (Math.Abs(e.X - PressLocation.X) >= DragSize.Width || Math.Abs(e.Y - PressLocation.Y) >= DragSize.Height))
            {
                PressedAction = PressedActions.Move;
                ScrollTimer.Start();
            }

            switch (PressedAction)
            {
                case PressedActions.Stretch:
                    _StretchedLength = Math.Max(1, _SelectedBox.Timeline.FrameCount + e.X - PressLocation.X);
                    PlaceBoxes();
                    break;

                case PressedActions.Scrub:
                    foreach (SceneBoxPlace Place in BoxLayout.ListPlace)
                    {
                        if (Place.Box == _SelectedBox)
                        {
                            ScrubTo(Place, e.X);
                        }
                    }

                    break;

                case PressedActions.Move:
                    Cursor = Cursors.SizeAll;
                    FindDropPlace(e.Location);
                    break;

                case PressedActions.None:
                    ShowTip(GetPlaceAt(e.Location), e.X);
                    break;
            }
        }

        private void ShowTip(SceneBoxPlace Place, int X)
        {
            Cursor = Cursors.Default;
            string Tip = string.Empty;
            if (Place != null)
            {
                if (IsOnEnd(Place, X))
                {
                    Cursor = Cursors.SizeWE;
                }

                if (Place.Stop != null)
                {
                    Tip = Place.Detail;
                }
                else if (Place.Answer != null)
                {
                    Tip = Place.Condition;
                }
                else if (Place.ListRunningCue.Count > 0)
                {
                    Tip = "Goes on after this box: " + string.Join(", ", Place.ListRunningCue);
                }
            }

            if (PlaceTip.GetToolTip(this) != Tip)
            {
                PlaceTip.SetToolTip(this, Tip);
            }
        }

        /// <summary>
        /// Finds where the held box would go: beside the place nearest to the mouse. A question can't go into its own answers.
        /// </summary>
        private void FindDropPlace(Point Location)
        {
            DropPlace = null;
            int NearestDistance = int.MaxValue;
            foreach (SceneBoxPlace Place in BoxLayout.ListPlace)
            {
                int DistanceX = Math.Max(0, Math.Max(Place.Bounds.X - Location.X, Location.X - Place.Bounds.Right));
                int DistanceY = Math.Max(0, Math.Max(Place.Bounds.Y - Location.Y, Location.Y - Place.Bounds.Bottom));
                // The nearest row comes first, then the nearest place of the row.
                int Distance = DistanceX + DistanceY * Width;
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    DropPlace = Place;
                }
            }

            // Only what comes before the first box of an answer is on the right of its heading, and nothing comes after what an answer leads to.
            DropsAfter = DropPlace.Answer != null || (DropPlace.Box != null && Location.X > DropPlace.Bounds.X + DropPlace.Bounds.Width / 2);
            foreach (SceneAnswer HoldingAnswer in ShownPath.GetAnswersTo(DropPlace.Holder))
            {
                if (ShownPath.GetTimeline(ShownPath.GetQuestion(HoldingAnswer)) == _SelectedBox.Timeline)
                {
                    DropPlace = null;
                    break;
                }
            }

            Invalidate();
        }

        private void ScrollToMouse(object sender, EventArgs e)
        {
            Point PanelLocation = ScrollPanel.PointToClient(MousePosition);
            int ScrolledDistance = 0;
            if (PanelLocation.Y < 0)
            {
                ScrolledDistance = -ScrollStep;
            }
            else if (PanelLocation.Y > ScrollPanel.ClientSize.Height)
            {
                ScrolledDistance = ScrollStep;
            }

            if (ScrolledDistance != 0)
            {
                ScrollPanel.AutoScrollPosition = new Point(0, ScrolledDistance - ScrollPanel.AutoScrollPosition.Y);
                FindDropPlace(PointToClient(MousePosition));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            PressedActions ReleasedAction = PressedAction;
            LeaveBox();
            Capture = false;
            if (ReleasedAction == PressedActions.Stretch)
            {
                PlaceBoxes();
                if (_StretchedLength != _SelectedBox.Timeline.FrameCount)
                {
                    BoxStretched(this, EventArgs.Empty);
                }
            }
            else if (ReleasedAction == PressedActions.Move && DropPlace != null)
            {
                BoxMoved(this, EventArgs.Empty);
            }
        }

        private void LeaveBox()
        {
            PressedAction = PressedActions.None;
            ScrollTimer.Stop();
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && PressedAction != PressedActions.None)
            {
                LeaveBox();
                PlaceBoxes();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            SceneBoxPlace PressedPlace = GetPlaceAt(e.Location);
            if (e.Button != MouseButtons.Left || PressedPlace == null)
            {
                return;
            }

            LeaveBox();
            if (PressedPlace.Box != null || PressedPlace.Answer != null)
            {
                SelectionOpened(this, EventArgs.Empty);
            }
            else if (PressedPlace.ScenePath.Length > 0)
            {
                _OpenedScenePath = PressedPlace.ScenePath;
                SceneOpened(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                TitleFont.Dispose();
                PlaceTip.Dispose();
                ScrollTimer.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
