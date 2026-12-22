using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    public sealed class SceneWorkbenchTrack
    {
        public enum TrackGroups { None, Camera, StageObject }

        public readonly string Name;
        public readonly IList ListEntry;
        public readonly Color Color;
        public readonly bool UsesNumberedMarkers;
        public readonly bool IsGroupHeading;
        public readonly bool IsCameraChangeTrack;
        public readonly TrackGroups Group;
        public readonly string GroupName;
        private readonly IList ListSceneEntry;
        private readonly PropertyDescriptor GroupNameProperty;
        private readonly Type EntryType;
        private readonly PropertyDescriptor FrameProperty;
        private readonly PropertyDescriptor LengthProperty;
        private readonly bool HasEndFrame;

        public SceneWorkbenchTrack(TrackGroups Group, string GroupName)
        {
            this.Group = Group;
            this.GroupName = GroupName;
            Name = GetGroupLabel();
            IsGroupHeading = true;
            ListEntry = new List<object>();
        }

        public SceneWorkbenchTrack(string Name, IList ListEntry, Type EntryType, Color Color, string LengthPropertyName)
            : this(Name, ListEntry, EntryType, Color, LengthPropertyName, TrackGroups.None, null, string.Empty)
        {
        }

        public SceneWorkbenchTrack(string Name, IList ListSceneEntry, Type EntryType, Color Color, string LengthPropertyName, TrackGroups Group, string GroupName, string GroupNamePropertyName)
        {
            this.Name = Name;
            this.ListSceneEntry = ListSceneEntry;
            this.EntryType = EntryType;
            this.Color = Color;
            this.Group = Group;
            this.GroupName = GroupName;
            UsesNumberedMarkers = EntryType == typeof(SceneDialogue);
            IsCameraChangeTrack = EntryType == typeof(SceneCameraCut);
            PropertyDescriptorCollection EntryProperties = TypeDescriptor.GetProperties(EntryType);
            FrameProperty = EntryProperties[nameof(SceneEvent.Frame)];
            LengthProperty = EntryProperties[LengthPropertyName];
            HasEndFrame = LengthPropertyName == nameof(SceneModelClip.EndFrame) || LengthPropertyName == nameof(SceneAnimation.StopFrame);
            if (GroupName == null)
            {
                ListEntry = ListSceneEntry;
            }
            else
            {
                GroupNameProperty = EntryProperties[GroupNamePropertyName];
                ListEntry = new List<object>();
                foreach (object SceneEntry in ListSceneEntry)
                {
                    if (GetObjectName(SceneEntry) == GroupName)
                    {
                        ListEntry.Add(SceneEntry);
                    }
                }
            }
        }

        // Captured scenes have hundreds of thousands of moving keys, too many to read them through their property's description.
        private string GetObjectName(object SceneEntry)
        {
            SceneMovingKey MovingKey = SceneEntry as SceneMovingKey;
            if (MovingKey != null)
            {
                return SceneMovement.GetObjectName(MovingKey);
            }

            return Convert.ToString(GroupNameProperty.GetValue(SceneEntry));
        }

        public string GetDisplayName()
        {
            if (GroupName == null)
            {
                return Name;
            }

            return GetGroupLabel() + " — " + Name;
        }

        private string GetGroupLabel()
        {
            if (GroupName.Length > 0)
            {
                return GroupName;
            }

            if (Group == TrackGroups.Camera)
            {
                return "Unnamed camera";
            }

            return "Unassigned stage keys";
        }

        public int GetFrame(object Entry)
        {
            return Convert.ToInt32(FrameProperty.GetValue(Entry));
        }

        public int GetDialogueNumber(object Entry)
        {
            int EntryFrame = GetFrame(Entry);
            int DialogueNumber = 1;
            bool PassedEntry = false;
            foreach (object Dialogue in ListEntry)
            {
                if (Dialogue == Entry)
                {
                    PassedEntry = true;
                    continue;
                }

                int DialogueFrame = GetFrame(Dialogue);
                if (DialogueFrame < EntryFrame || (DialogueFrame == EntryFrame && !PassedEntry))
                {
                    DialogueNumber++;
                }
            }

            return DialogueNumber;
        }

        public int GetDuration(object Entry)
        {
            if (LengthProperty == null)
            {
                return 1;
            }

            int Length = Convert.ToInt32(LengthProperty.GetValue(Entry));
            if (HasEndFrame)
            {
                Length -= GetFrame(Entry);
            }

            return Math.Max(1, Length);
        }

        /// <summary>
        /// The last frame an entry can start on. One that has an end frame keeps its whole length in the scene.
        /// </summary>
        public int GetLastStart(object Entry, int SceneLength)
        {
            int KeptLength = 1;
            if (HasEndFrame)
            {
                KeptLength = GetDuration(Entry);
            }

            return Math.Max(0, SceneLength - KeptLength);
        }

        public void MoveTo(object Entry, int Frame)
        {
            int PreviousFrame = GetFrame(Entry);
            if (HasEndFrame)
            {
                int EndFrame = Convert.ToInt32(LengthProperty.GetValue(Entry));
                if (EndFrame > PreviousFrame)
                {
                    LengthProperty.SetValue(Entry, Frame + EndFrame - PreviousFrame);
                }
            }

            FrameProperty.SetValue(Entry, Frame);
        }

        public bool HoldsKeysOf(Type KeyType, string ObjectName)
        {
            return EntryType == KeyType && GroupName == ObjectName;
        }

        /// <summary>
        /// Whether another track shows the same kind of entry for the same object or camera, in another state of the scene.
        /// </summary>
        public bool IsSameTrack(SceneWorkbenchTrack OtherTrack)
        {
            return Name == OtherTrack.Name && Group == OtherTrack.Group && GroupName == OtherTrack.GroupName && IsGroupHeading == OtherTrack.IsGroupHeading;
        }

        /// <summary>
        /// Whether objects or cameras move between the entries of this track.
        /// </summary>
        public bool HoldsMovingKeys()
        {
            return typeof(SceneMovingKey).IsAssignableFrom(EntryType);
        }

        public bool MovesSmoothly()
        {
            foreach (SceneMovingKey MovingKey in ListEntry)
            {
                if (MovingKey.Easing != SceneKeyEasing.Easings.Smooth)
                {
                    return false;
                }
            }

            return true;
        }

        public void SetEasing(SceneKeyEasing.Easings Easing)
        {
            foreach (SceneMovingKey MovingKey in ListEntry)
            {
                MovingKey.Easing = Easing;
            }
        }

        /// <summary>
        /// Gives an entry of this track's kind to the object or camera of this track.
        /// </summary>
        public void TakeEntry(object Entry)
        {
            if (GroupNameProperty != null && Entry.GetType() == EntryType)
            {
                GroupNameProperty.SetValue(Entry, GroupName);
            }
        }

        public object AddEntry(int Frame)
        {
            object Entry = Activator.CreateInstance(EntryType);
            FrameProperty.SetValue(Entry, Frame);
            if (GroupNameProperty != null)
            {
                GroupNameProperty.SetValue(Entry, GroupName);
                ListEntry.Add(Entry);
            }

            ListSceneEntry.Add(Entry);
            return Entry;
        }

        public void DeleteEntries(HashSet<object> SetDeletedEntry)
        {
            if (GroupNameProperty != null)
            {
                DeleteEntries(ListEntry, SetDeletedEntry);
            }

            DeleteEntries(ListSceneEntry, SetDeletedEntry);
        }

        // Moves the entries that stay together instead of closing one gap at a time: captured scenes have very long lists.
        private static void DeleteEntries(IList ListKeptEntry, HashSet<object> SetDeletedEntry)
        {
            int KeptCount = 0;
            for (int E = 0; E < ListKeptEntry.Count; E++)
            {
                object Entry = ListKeptEntry[E];
                if (!SetDeletedEntry.Contains(Entry))
                {
                    ListKeptEntry[KeptCount] = Entry;
                    KeptCount++;
                }
            }

            while (ListKeptEntry.Count > KeptCount)
            {
                ListKeptEntry.RemoveAt(ListKeptEntry.Count - 1);
            }
        }
    }

    /// <summary>
    /// Scrolls through the tracks of a timeline. Clicking the timeline doesn't scroll back to its top.
    /// </summary>
    public sealed class SceneWorkbenchTimelinePanel : Panel
    {
        protected override Point ScrollToControl(Control ActiveControl)
        {
            return DisplayRectangle.Location;
        }
    }

    public sealed class SceneWorkbenchTimeline : Control
    {
        private enum PressedActions { Scrub, None, DragSelection, DrawArea }

        private const int LabelWidth = 124;
        private const int RulerHeight = 26;
        private const int LaneHeight = 25;
        private const int ShortestView = 20;
        private const double ZoomStep = 1.5;
        private readonly List<SceneWorkbenchTrack> ListTrack;
        private readonly List<SceneWorkbenchTrack> ListVisibleTrack;
        private readonly HashSet<string> SetExpandedCamera;
        private readonly HashSet<string> SetExpandedStageObject;
        private readonly object VisibleEntry;
        private readonly Panel ScrollPanel;
        private readonly ContextMenuStrip TrackMenu;
        private readonly ToolStripMenuItem AddEntryMenuItem;
        private readonly ToolStripMenuItem SmoothMenuItem;
        private SceneWorkbenchTrack MenuTrack;
        private int MenuFrame;
        private int SceneLength;
        private PressedActions PressedAction;
        private bool KeepsSelection;
        private SceneTimelineSelection DraggedSelection;
        private int DragStartX;
        private int DragStartFrame;
        private int DragFrame;
        private int FirstDragFrame;
        private int LastDragFrame;
        private bool DragStarted;
        // The rectangle drawn to select what it touches, between the point where the mouse was pressed and where it is.
        private Point AreaStart;
        private Point AreaEnd;
        public readonly SceneTimelineSelection Selection;
        private int _Frame;
        // The part of the scene shown: its whole length at zoom 1, starting from FirstFrame.
        private double Zoom;
        private double FirstFrame;
        // The frames the timeline covers: the whole scene, or those of one box.
        private int RangeStart;
        private int RangeLength;
        private bool ShowsBox;
        // Moves the shown part; only visible while zoomed.
        public readonly HScrollBar FrameScroll;

        public event EventHandler SelectionChanged;
        public event EventHandler FrameChanged;
        public event EventHandler TimelineEdited;
        public event MouseEventHandler CameraMenuRequested;

        public SceneWorkbenchTrack SelectedTrack
        {
            get
            {
                return Selection.MainTrack;
            }
        }

        public object SelectedEntry
        {
            get
            {
                return Selection.MainEntry;
            }
        }

        public int Frame
        {
            get
            {
                return _Frame;
            }
        }

        public SceneWorkbenchTimeline(List<SceneWorkbenchTrack> ListTrack, int SceneLength, object VisibleEntry, Panel ScrollPanel)
        {
            this.ListTrack = ListTrack;
            this.SceneLength = SceneLength;
            RangeLength = SceneLength;
            this.VisibleEntry = VisibleEntry;
            this.ScrollPanel = ScrollPanel;
            ListVisibleTrack = new List<SceneWorkbenchTrack>();
            Selection = new SceneTimelineSelection();
            SetExpandedCamera = new HashSet<string>(StringComparer.Ordinal);
            SetExpandedStageObject = new HashSet<string>(StringComparer.Ordinal);
            TrackMenu = new ContextMenuStrip();
            TrackMenu.ItemClicked += SelectTrackMenuItem;
            AddEntryMenuItem = new ToolStripMenuItem();
            SmoothMenuItem = new ToolStripMenuItem();
            Dock = DockStyle.Top;
            DoubleBuffered = true;
            ForeColor = Color.FromArgb(226, 233, 237);
            BackColor = Color.FromArgb(25, 33, 39);
            Zoom = 1;
            FrameScroll = new HScrollBar();
            FrameScroll.Dock = DockStyle.Bottom;
            FrameScroll.Visible = false;
            FrameScroll.Scroll += ScrollFrames;
            UpdateVisibleTracks();
        }

        public void ShowFrame(int Frame, int SceneLength)
        {
            bool FrameMoved = _Frame != Frame;
            _Frame = Frame;
            this.SceneLength = SceneLength;
            if (!ShowsBox)
            {
                RangeLength = SceneLength;
            }

            double NextFirstFrame = FirstFrame;
            if (FrameMoved && (Frame < FirstFrame || Frame >= FirstFrame + VisibleLength()))
            {
                NextFirstFrame = Frame;
            }

            ShowFrames(Math.Min(Zoom, GetLargestZoom()), NextFirstFrame);
        }

        /// <summary>
        /// Keeps the timeline on the frames of one box.
        /// </summary>
        public void ShowBox(SceneBox Box)
        {
            bool BoxMoved = RangeStart != Box.FirstFrame;
            ShowsBox = true;
            RangeStart = Box.FirstFrame;
            RangeLength = Math.Max(1, Box.GetLastFrame() - Box.FirstFrame + 1);
            double NextFirstFrame = FirstFrame;
            if (BoxMoved)
            {
                NextFirstFrame = RangeStart;
            }

            ShowFrames(Math.Min(Zoom, GetLargestZoom()), NextFirstFrame);
        }

        private bool IsInRange(int TimelineFrame)
        {
            return TimelineFrame >= RangeStart && TimelineFrame < RangeStart + RangeLength;
        }

        public void ZoomIn()
        {
            ZoomAround(GetX(_Frame), ZoomStep);
        }

        public void ZoomOut()
        {
            ZoomAround(GetX(_Frame), 1 / ZoomStep);
        }

        public void ShowWholeScene()
        {
            ShowFrames(1, RangeStart);
        }

        private double GetLargestZoom()
        {
            return Math.Max(1, RangeLength / Convert.ToDouble(ShortestView));
        }

        private double VisibleLength()
        {
            return RangeLength / Zoom;
        }

        /// <summary>
        /// Zooms while keeping the frame at that position in place.
        /// </summary>
        private void ZoomAround(int X, double Factor)
        {
            double Part = Math.Clamp((X - LabelWidth) / Convert.ToDouble(TimeWidth()), 0, 1);
            double KeptFrame = FirstFrame + Part * VisibleLength();
            double NextZoom = Math.Clamp(Zoom * Factor, 1, GetLargestZoom());
            ShowFrames(NextZoom, KeptFrame - Part * RangeLength / NextZoom);
        }

        private void ShowFrames(double NextZoom, double NextFirstFrame)
        {
            Zoom = NextZoom;
            FirstFrame = Math.Clamp(NextFirstFrame, RangeStart, RangeStart + RangeLength - VisibleLength());
            FrameScroll.Visible = Zoom > 1;
            FrameScroll.Minimum = 0;
            FrameScroll.Maximum = Math.Max(0, RangeStart + RangeLength - 1);
            FrameScroll.Minimum = RangeStart;
            FrameScroll.LargeChange = Math.Max(1, Convert.ToInt32(Math.Floor(VisibleLength())));
            FrameScroll.SmallChange = Math.Max(1, FrameScroll.LargeChange / 10);
            FrameScroll.Value = Convert.ToInt32(Math.Floor(FirstFrame));
            Invalidate();
        }

        private void ScrollFrames(object sender, ScrollEventArgs e)
        {
            FirstFrame = Math.Clamp(e.NewValue, RangeStart, RangeStart + RangeLength - VisibleLength());
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (ModifierKeys == Keys.Control)
            {
                double Factor = ZoomStep;
                if (e.Delta < 0)
                {
                    Factor = 1 / ZoomStep;
                }

                ZoomAround(e.X, Factor);
                return;
            }

            if (ModifierKeys == Keys.Shift)
            {
                ShowFrames(Zoom, FirstFrame - Math.Sign(e.Delta) * VisibleLength() / 10);
                return;
            }

            base.OnMouseWheel(e);
        }

        public void ReplaceTracks(List<SceneWorkbenchTrack> ListSceneTrack)
        {
            ListTrack.Clear();
            ListTrack.AddRange(ListSceneTrack);
            UpdateVisibleTracks();
            if (Selection.Count > 0)
            {
                Selection.ChangeTracks(ListTrack);
                NotifySelection();
                return;
            }

            Selection.Select(null, null);
            Invalidate();
        }

        public void SelectEntry(object Entry)
        {
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                if (SceneTrack.ListEntry.Contains(Entry))
                {
                    SelectEntry(SceneTrack, Entry);
                    return;
                }
            }
        }

        private HashSet<string> GetExpandedGroups(SceneWorkbenchTrack.TrackGroups Group)
        {
            if (Group == SceneWorkbenchTrack.TrackGroups.Camera)
            {
                return SetExpandedCamera;
            }

            return SetExpandedStageObject;
        }

        private void UpdateVisibleTracks()
        {
            ListVisibleTrack.Clear();
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                if (VisibleEntry != null || SceneTrack.IsGroupHeading || SceneTrack.GroupName == null || GetExpandedGroups(SceneTrack.Group).Contains(SceneTrack.GroupName))
                {
                    ListVisibleTrack.Add(SceneTrack);
                }
            }

            Height = RulerHeight + LaneHeight * ListVisibleTrack.Count;
            ScrollPanel.AutoScrollMinSize = new Size(0, Height);
            Invalidate();
        }

        public void ExpandGroup(SceneWorkbenchTrack ExpandedTrack)
        {
            if (GetExpandedGroups(ExpandedTrack.Group).Add(ExpandedTrack.GroupName))
            {
                UpdateVisibleTracks();
            }
        }

        public void SelectEntry(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            Selection.Select(EntryTrack, Entry);
            NotifySelection();
        }

        /// <summary>
        /// Selects several entries of this timeline, one of them as the main one.
        /// </summary>
        public void SelectEntries(HashSet<object> SetEntry, object MainEntry)
        {
            Selection.SelectAll(ListTrack, SetEntry, MainEntry);
            NotifySelection();
        }

        private void NotifySelection()
        {
            Invalidate();
            if (SelectionChanged != null)
            {
                SelectionChanged(this, EventArgs.Empty);
            }
        }

        public void DeleteSelection()
        {
            if (Selection.Count > 0)
            {
                Selection.Delete();
                NotifySelection();
                NotifyEdit();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics Canvas = e.Graphics;
            Canvas.FillRectangle(Brushes.DarkSlateGray, LabelWidth, 0, Math.Max(1, Width - LabelWidth), RulerHeight);
            for (int T = 0; T <= 5; T++)
            {
                int TickFrame = Convert.ToInt32(Math.Floor(FirstFrame + T * VisibleLength() / 5));
                int X = GetX(TickFrame);
                Canvas.DrawLine(Pens.LightSlateGray, X, RulerHeight - 6, X, RulerHeight);
                TextRenderer.DrawText(Canvas, TickFrame.ToString(), Font, new Point(Math.Min(X + 3, Width - 36), 4), ForeColor);
            }

            for (int T = 0; T < ListVisibleTrack.Count; T++)
            {
                SceneWorkbenchTrack VisibleTrack = ListVisibleTrack[T];
                int Y = RulerHeight + T * LaneHeight;
                if (Y + LaneHeight < e.ClipRectangle.Top || Y > e.ClipRectangle.Bottom)
                {
                    continue;
                }

                if (VisibleTrack.IsGroupHeading)
                {
                    Canvas.FillRectangle(Brushes.MidnightBlue, 0, Y + 2, Width, LaneHeight - 4);
                    string Arrow = "▸";
                    if (GetExpandedGroups(VisibleTrack.Group).Contains(VisibleTrack.GroupName))
                    {
                        Arrow = "▾";
                    }

                    Color GroupColor = ForeColor;
                    if (ShowsBox && !HoldsEntriesInRange(VisibleTrack))
                    {
                        GroupColor = Color.SlateGray;
                    }

                    TextRenderer.DrawText(Canvas, Arrow, Font, new Point(8, Y + 4), GroupColor);
                    TextRenderer.DrawText(Canvas, VisibleTrack.Name, Font, new Point(26, Y + 4), GroupColor);
                    continue;
                }

                string TrackLabel = VisibleTrack.Name;
                if (VisibleTrack.UsesNumberedMarkers)
                {
                    TrackLabel += " (" + VisibleTrack.ListEntry.Count + ")";
                }

                int LabelX = 8;
                if (VisibleTrack.GroupName != null)
                {
                    LabelX = 26;
                }

                TextRenderer.DrawText(Canvas, TrackLabel, Font, new Point(LabelX, Y + 4), ForeColor);
                Canvas.FillRectangle(Brushes.DarkSlateGray, LabelWidth, Y + 2, Math.Max(1, Width - LabelWidth), LaneHeight - 4);
                SolidBrush EntryBrush = new SolidBrush(VisibleTrack.Color);
                Canvas.SetClip(new Rectangle(LabelWidth, Y, Math.Max(1, Width - LabelWidth), LaneHeight));
                if (ShowsBox && VisibleTrack.HoldsMovingKeys())
                {
                    DrawMovements(Canvas, VisibleTrack, Y);
                }

                foreach (object Entry in VisibleTrack.ListEntry)
                {
                    if (!IsShown(VisibleTrack, Entry))
                    {
                        continue;
                    }

                    Rectangle Bounds = GetEntryBounds(VisibleTrack, Entry, Y);
                    Canvas.FillRectangle(EntryBrush, Bounds);
                    if (VisibleTrack.UsesNumberedMarkers && Bounds.Width >= 12)
                    {
                        string DialogueNumber = VisibleTrack.GetDialogueNumber(Entry).ToString();
                        TextFormatFlags NumberAlignment = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
                        if (TextRenderer.MeasureText(DialogueNumber, Font, Size.Empty, NumberAlignment).Width <= Bounds.Width - 2)
                        {
                            TextRenderer.DrawText(Canvas, DialogueNumber, Font, Bounds, Color.Black, NumberAlignment);
                        }
                    }

                    if (IsMarked(VisibleTrack, Entry, Y))
                    {
                        Canvas.DrawRectangle(Pens.White, Bounds.X, Bounds.Y, Bounds.Width - 1, Bounds.Height - 1);
                    }
                }

                Canvas.ResetClip();
                EntryBrush.Dispose();
            }

            if (PressedAction == PressedActions.DrawArea)
            {
                Rectangle Area = GetArea();
                Canvas.SetClip(new Rectangle(LabelWidth, RulerHeight, Math.Max(1, Width - LabelWidth), Height));
                SolidBrush AreaBrush = new SolidBrush(Color.FromArgb(50, Color.White));
                Canvas.FillRectangle(AreaBrush, Area);
                AreaBrush.Dispose();
                Canvas.DrawRectangle(Pens.White, Area.X, Area.Y, Area.Width - 1, Area.Height - 1);
                Canvas.ResetClip();
            }

            int PlayheadX = GetX(_Frame);
            if (PlayheadX >= LabelWidth)
            {
                Canvas.DrawLine(Pens.White, PlayheadX, 0, PlayheadX, Height);
            }
        }

        /// <summary>
        /// Draws a line between the keys an object or a camera moves between. Its arrow shows a movement that comes from the box before or goes on in the next one.
        /// </summary>
        private void DrawMovements(Graphics Canvas, SceneWorkbenchTrack MovingTrack, int LaneY)
        {
            List<SceneMovingKey> ListKey = new List<SceneMovingKey>();
            foreach (SceneMovingKey MovingKey in MovingTrack.ListEntry)
            {
                ListKey.Add(MovingKey);
            }

            ListKey.Sort(SceneMovement.CompareFrames);
            int RangeEnd = RangeStart + RangeLength;
            int LineY = LaneY + LaneHeight / 2;
            Pen MovementPen = new Pen(MovingTrack.Color, 2);
            for (int K = 1; K < ListKey.Count; K++)
            {
                int StartFrame = ListKey[K - 1].Frame;
                int EndFrame = ListKey[K].Frame;
                if (StartFrame >= RangeEnd - 1 || EndFrame <= RangeStart || !SceneMovement.Moves(ListKey[K - 1], ListKey[K]))
                {
                    continue;
                }

                int StartX = Math.Max(LabelWidth, GetX(StartFrame));
                int EndX = Math.Min(Width, GetX(EndFrame));
                Canvas.DrawLine(MovementPen, StartX, LineY, EndX, LineY);
                if (StartFrame < RangeStart)
                {
                    TextRenderer.DrawText(Canvas, "◂", Font, new Point(LabelWidth, LaneY + 4), Color.Gold);
                }

                if (EndFrame >= RangeEnd)
                {
                    TextRenderer.DrawText(Canvas, "▸", Font, new Point(Width - 16, LaneY + 4), Color.Gold);
                }
            }

            MovementPen.Dispose();
        }

        private bool HoldsEntriesInRange(SceneWorkbenchTrack GroupHeading)
        {
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                if (SceneTrack.Group == GroupHeading.Group && SceneTrack.GroupName == GroupHeading.GroupName)
                {
                    foreach (object Entry in SceneTrack.ListEntry)
                    {
                        if (IsInRange(SceneTrack.GetFrame(Entry)))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            PressedAction = PressedActions.Scrub;
            int FrameAtMouse = GetFrameAt(e.X);
            if (e.Y < RulerHeight)
            {
                if (e.Button == MouseButtons.Left && e.X >= LabelWidth)
                {
                    Scrub(FrameAtMouse);
                }

                return;
            }

            int TrackIndex = (e.Y - RulerHeight) / LaneHeight;
            if (TrackIndex >= ListVisibleTrack.Count)
            {
                return;
            }

            SceneWorkbenchTrack ClickedTrack = ListVisibleTrack[TrackIndex];
            if (ClickedTrack.IsGroupHeading)
            {
                if (e.Button == MouseButtons.Left)
                {
                    HashSet<string> SetExpandedGroup = GetExpandedGroups(ClickedTrack.Group);
                    if (!SetExpandedGroup.Remove(ClickedTrack.GroupName))
                    {
                        SetExpandedGroup.Add(ClickedTrack.GroupName);
                    }

                    UpdateVisibleTracks();
                }

                return;
            }

            if (e.Button == MouseButtons.Right && ClickedTrack.IsCameraChangeTrack && CameraMenuRequested != null)
            {
                CameraMenuRequested(this, e);
                return;
            }

            if (e.X < LabelWidth)
            {
                return;
            }

            int LaneY = RulerHeight + TrackIndex * LaneHeight;
            if (e.Button == MouseButtons.Right)
            {
                ShowTrackMenu(ClickedTrack, FrameAtMouse, LaneY, e.Location);
                return;
            }

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            object ClickedEntry = null;
            int NearestStart = int.MaxValue;
            foreach (object Entry in ClickedTrack.ListEntry)
            {
                if (IsShown(ClickedTrack, Entry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(e.Location))
                {
                    int Distance = Math.Abs(GetX(ClickedTrack.GetFrame(Entry)) - e.X);
                    if (Distance < NearestStart)
                    {
                        ClickedEntry = Entry;
                        NearestStart = Distance;
                    }
                }
            }

            KeepsSelection = (ModifierKeys & Keys.Control) == Keys.Control;
            bool DrawsArea = (ModifierKeys & Keys.Shift) == Keys.Shift;
            if (DrawsArea || (KeepsSelection && ClickedEntry == null))
            {
                PressedAction = PressedActions.DrawArea;
                AreaStart = e.Location;
                AreaEnd = e.Location;
                Capture = true;
                Invalidate();
                return;
            }

            if (KeepsSelection && Selection.Contains(ClickedEntry))
            {
                PressedAction = PressedActions.None;
                Selection.Remove(ClickedEntry);
                NotifySelection();
                return;
            }

            if (KeepsSelection || (ClickedEntry != null && Selection.Contains(ClickedEntry)))
            {
                // The others stay selected: they can be dragged together from any of them.
                Selection.Add(ClickedTrack, ClickedEntry);
                NotifySelection();
            }
            else
            {
                SelectEntry(ClickedTrack, ClickedEntry);
            }

            if (ClickedEntry == null)
            {
                Scrub(FrameAtMouse);
                return;
            }

            if (!IsInRange(ClickedTrack.GetFrame(ClickedEntry)))
            {
                // It started in an earlier box: only its settings can change here.
                return;
            }

            DragStartX = e.X;
            DragStartFrame = ClickedTrack.GetFrame(ClickedEntry);
            DragFrame = DragStartFrame;
            // What started in an earlier box stays there.
            int RangeEnd = RangeStart + RangeLength;
            DraggedSelection = Selection.GetPart(RangeStart, RangeEnd);
            FirstDragFrame = DragStartFrame + RangeStart - DraggedSelection.GetFirstFrame();
            LastDragFrame = DragStartFrame + Math.Max(0, Math.Min(RangeEnd - 1 - DraggedSelection.GetLastFrame(), DraggedSelection.GetLargestMove(SceneLength)));
            // Clicking entries one by one to select them must not move them.
            DragStarted = Selection.Count == 1;
            PressedAction = PressedActions.DragSelection;
            Capture = true;
            Scrub(DragStartFrame);
        }

        private Rectangle GetArea()
        {
            int X = Math.Min(AreaStart.X, AreaEnd.X);
            int Y = Math.Min(AreaStart.Y, AreaEnd.Y);
            return new Rectangle(X, Y, Math.Abs(AreaEnd.X - AreaStart.X) + 1, Math.Abs(AreaEnd.Y - AreaStart.Y) + 1);
        }

        private bool IsInArea(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY)
        {
            return IsShown(EntryTrack, Entry) && IsInRange(EntryTrack.GetFrame(Entry)) && GetEntryBounds(EntryTrack, Entry, LaneY).IntersectsWith(GetArea());
        }

        /// <summary>
        /// Whether an entry is selected, or will be when the mouse is released.
        /// </summary>
        private bool IsMarked(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY)
        {
            if (PressedAction != PressedActions.DrawArea)
            {
                return Selection.Contains(Entry);
            }

            return (KeepsSelection && Selection.Contains(Entry)) || IsInArea(EntryTrack, Entry, LaneY);
        }

        private void SelectArea()
        {
            HashSet<object> SetMarkedEntry = new HashSet<object>();
            object MainEntry = null;
            if (KeepsSelection)
            {
                SetMarkedEntry = Selection.GetEntries();
                MainEntry = Selection.MainEntry;
            }

            for (int T = 0; T < ListVisibleTrack.Count; T++)
            {
                foreach (object Entry in ListVisibleTrack[T].ListEntry)
                {
                    if (IsInArea(ListVisibleTrack[T], Entry, RulerHeight + T * LaneHeight))
                    {
                        SetMarkedEntry.Add(Entry);
                    }
                }
            }

            SelectEntries(SetMarkedEntry, MainEntry);
        }

        private void ShowTrackMenu(SceneWorkbenchTrack ClickedTrack, int FrameAtMouse, int LaneY, Point MouseLocation)
        {
            MenuTrack = ClickedTrack;
            MenuFrame = FrameAtMouse;
            TrackMenu.Items.Clear();
            if (VisibleEntry == null)
            {
                AddEntryMenuItem.Text = "Add " + ClickedTrack.GetDisplayName() + " at " + FrameAtMouse;
                TrackMenu.Items.Add(AddEntryMenuItem);
            }

            if (ClickedTrack.HoldsMovingKeys() && ClickedTrack.ListEntry.Count > 1)
            {
                SmoothMenuItem.Text = "Make every movement smooth";
                if (ClickedTrack.MovesSmoothly())
                {
                    SmoothMenuItem.Text = "Make every movement straight";
                }

                TrackMenu.Items.Add(SmoothMenuItem);
            }

            foreach (object Entry in ClickedTrack.ListEntry)
            {
                if (IsShown(ClickedTrack, Entry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(MouseLocation))
                {
                    string EntryLabel = ClickedTrack.GetDisplayName();
                    if (ClickedTrack.UsesNumberedMarkers)
                    {
                        EntryLabel += " " + ClickedTrack.GetDialogueNumber(Entry);
                    }

                    ToolStripItem SelectEntryMenuItem = TrackMenu.Items.Add("Select " + EntryLabel + " at frame " + ClickedTrack.GetFrame(Entry));
                    SelectEntryMenuItem.Tag = Entry;
                }
            }

            if (TrackMenu.Items.Count > 0)
            {
                TrackMenu.Show(this, MouseLocation);
            }
        }

        private void SelectTrackMenuItem(object sender, ToolStripItemClickedEventArgs e)
        {
            if (e.ClickedItem == AddEntryMenuItem)
            {
                object AddedEntry = MenuTrack.AddEntry(MenuFrame);
                SelectEntry(MenuTrack, AddedEntry);
                NotifyEdit();
                Scrub(MenuFrame);
            }
            else if (e.ClickedItem == SmoothMenuItem)
            {
                SceneKeyEasing.Easings Easing = SceneKeyEasing.Easings.Smooth;
                if (MenuTrack.MovesSmoothly())
                {
                    Easing = SceneKeyEasing.Easings.Linear;
                }

                MenuTrack.SetEasing(Easing);
                NotifyEdit();
                Scrub(_Frame);
            }
            else
            {
                SelectEntry(MenuTrack, e.ClickedItem.Tag);
                Scrub(MenuTrack.GetFrame(e.ClickedItem.Tag));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (PressedAction == PressedActions.DragSelection)
            {
                if (!DragStarted && Math.Abs(e.X - DragStartX) < SystemInformation.DragSize.Width)
                {
                    return;
                }

                DragStarted = true;
                int Delta = Convert.ToInt32((e.X - DragStartX) * VisibleLength() / TimeWidth());
                DragFrame = Math.Clamp(DragStartFrame + Delta, FirstDragFrame, LastDragFrame);
                Scrub(DragFrame);
            }
            else if (PressedAction == PressedActions.DrawArea)
            {
                AreaEnd = e.Location;
                Invalidate();
            }
            else if (PressedAction == PressedActions.Scrub && e.Button == MouseButtons.Left && e.X >= LabelWidth)
            {
                Scrub(GetFrameAt(e.X));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (PressedAction == PressedActions.DragSelection)
            {
                PressedAction = PressedActions.None;
                Capture = false;
                if (DragFrame != DragStartFrame)
                {
                    DraggedSelection.Move(DragFrame - DragStartFrame);
                    NotifyEdit();
                    Scrub(DragFrame);
                }
                else if (!KeepsSelection && !DragStarted)
                {
                    SelectEntry(Selection.MainTrack, Selection.MainEntry);
                }
            }
            else if (PressedAction == PressedActions.DrawArea)
            {
                AreaEnd = e.Location;
                SelectArea();
                PressedAction = PressedActions.None;
                Capture = false;
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && (PressedAction == PressedActions.DragSelection || PressedAction == PressedActions.DrawArea))
            {
                PressedAction = PressedActions.None;
                Invalidate();
            }
        }

        /// <summary>
        /// Whether an entry has a place on this timeline. A box shows what starts in it and what is still playing when it starts.
        /// </summary>
        private bool IsShown(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            if (VisibleEntry != null)
            {
                return Entry == VisibleEntry;
            }

            if (!ShowsBox)
            {
                return true;
            }

            int EntryFrame = EntryTrack.GetFrame(Entry);
            if (EntryFrame >= RangeStart)
            {
                return EntryFrame < RangeStart + RangeLength;
            }

            return !EntryTrack.UsesNumberedMarkers && EntryFrame + EntryTrack.GetDuration(Entry) > RangeStart;
        }

        /// <summary>
        /// The frame an entry is drawn on: where it would go while it is dragged.
        /// </summary>
        private int GetShownFrame(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            int EntryFrame = EntryTrack.GetFrame(Entry);
            if (PressedAction == PressedActions.DragSelection && DraggedSelection.Contains(Entry))
            {
                EntryFrame += DragFrame - DragStartFrame;
            }

            return EntryFrame;
        }

        private Rectangle GetEntryBounds(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY)
        {
            int Start = GetShownFrame(EntryTrack, Entry);
            int X = GetX(Start);
            if (EntryTrack.UsesNumberedMarkers)
            {
                int MarkerWidth = 24;
                foreach (object Dialogue in EntryTrack.ListEntry)
                {
                    if (Dialogue != Entry && IsShown(EntryTrack, Dialogue))
                    {
                        int Distance = GetX(GetShownFrame(EntryTrack, Dialogue)) - X;
                        if (Distance > 0)
                        {
                            MarkerWidth = Math.Min(MarkerWidth, Math.Max(1, Distance - 2));
                        }
                    }
                }

                if (ShowsBox)
                {
                    // The dialogue that ends the box is on its last frame.
                    X = Math.Min(X, GetX(RangeStart + RangeLength) - MarkerWidth);
                }

                return new Rectangle(X, LaneY + 4, MarkerWidth, LaneHeight - 8);
            }

            return new Rectangle(X, LaneY + 5, Math.Max(5, GetX(Start + EntryTrack.GetDuration(Entry)) - X), LaneHeight - 10);
        }

        private int TimeWidth()
        {
            return Math.Max(1, Width - LabelWidth - 6);
        }

        private int GetX(int TimelineFrame)
        {
            double ShownFrame = Math.Clamp(TimelineFrame, 0, SceneLength) - FirstFrame;
            return LabelWidth + Convert.ToInt32(Math.Floor(ShownFrame * TimeWidth() * Zoom / RangeLength));
        }

        public int GetCameraMenuFrame(int X)
        {
            if (X < LabelWidth)
            {
                return _Frame;
            }

            int ClickedFrame = GetFrameAt(X);
            foreach (SceneWorkbenchTrack TimelineTrack in ListTrack)
            {
                if (TimelineTrack.IsCameraChangeTrack)
                {
                    foreach (object CameraChange in TimelineTrack.ListEntry)
                    {
                        int ChangeFrame = TimelineTrack.GetFrame(CameraChange);
                        if (GetX(ChangeFrame) == X)
                        {
                            ClickedFrame = ChangeFrame;
                        }
                    }

                    break;
                }
            }

            return ClickedFrame;
        }

        private int GetFrameAt(int X)
        {
            double ClickedFrame = FirstFrame + (X - LabelWidth) * Convert.ToDouble(RangeLength) / (TimeWidth() * Zoom);
            return Math.Clamp(Convert.ToInt32(Math.Floor(ClickedFrame)), RangeStart, RangeStart + RangeLength - 1);
        }

        private void Scrub(int TimelineFrame)
        {
            ShowFrame(TimelineFrame, SceneLength);
            if (FrameChanged != null)
            {
                FrameChanged(this, EventArgs.Empty);
            }
        }

        private void NotifyEdit()
        {
            Invalidate();
            if (TimelineEdited != null)
            {
                TimelineEdited(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                AddEntryMenuItem.Dispose();
                SmoothMenuItem.Dispose();
                TrackMenu.Dispose();
                FrameScroll.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
