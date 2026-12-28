using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    public class SceneWorkbenchTrack
    {
        public enum TrackGroups { None, Camera, StageObject }

        public readonly string Name;
        public readonly IList ListEntry;
        public readonly Color Color;
        public readonly bool UsesNumberedMarkers;
        public readonly bool IsGroupHeading;
        public readonly bool IsCameraChangeTrack;
        // Whether the mouse can pull the end of its entries.
        public readonly bool IsStretchable;
        public readonly TrackGroups Group;
        public readonly string GroupName;
        // The entries of every object or camera, those of this track included.
        public readonly IList ListSceneEntry;
        private readonly PropertyDescriptor GroupNameProperty;
        private readonly Type EntryType;
        private readonly PropertyDescriptor LengthProperty;
        protected readonly bool HasEndFrame;
        // On the track of a box, the last key the object or camera had before it; null when nothing goes from there to the first key of the box.
        public SceneMovingKey KeyBefore;

        /// <summary>
        /// A track that shows the same entries as another one.
        /// </summary>
        protected SceneWorkbenchTrack(SceneWorkbenchTrack SameTrack)
        {
            Name = SameTrack.Name;
            Color = SameTrack.Color;
            UsesNumberedMarkers = SameTrack.UsesNumberedMarkers;
            IsGroupHeading = SameTrack.IsGroupHeading;
            IsCameraChangeTrack = SameTrack.IsCameraChangeTrack;
            IsStretchable = SameTrack.IsStretchable;
            Group = SameTrack.Group;
            GroupName = SameTrack.GroupName;
            GroupNameProperty = SameTrack.GroupNameProperty;
            EntryType = SameTrack.EntryType;
            LengthProperty = SameTrack.LengthProperty;
            HasEndFrame = SameTrack.HasEndFrame;
            ListSceneEntry = SameTrack.ListSceneEntry;
            ListEntry = SameTrack.ListEntry;
        }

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
            IsStretchable = EntryType == typeof(SceneButtonPrompt) || IsCameraChangeTrack;
            PropertyDescriptorCollection EntryProperties = TypeDescriptor.GetProperties(EntryType);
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

        public virtual int GetFrame(object Entry)
        {
            return ((SceneEvent)Entry).Frame;
        }

        /// <summary>
        /// The sound, the animation, the camera or the QTE of an entry; empty for one that has no name of its own.
        /// </summary>
        public static string GetEntryName(object Entry)
        {
            switch (Entry)
            {
                case SceneAudio Audio:
                    if (Audio.SoundPath.Length == 0)
                    {
                        return Audio.InstanceName;
                    }

                    return Path.GetFileNameWithoutExtension(Audio.SoundPath);

                case SceneModelClip ModelClip:
                    return ModelClip.Clip;

                case SceneGesture Gesture:
                    return Gesture.Clip;

                case SceneCameraCut CameraCut:
                    return CameraCut.CameraName;

                case SceneButtonPrompt Prompt:
                    return SceneBoxLayout.GetPromptName(Prompt);

                case SceneVideo Video:
                    return Path.GetFileNameWithoutExtension(Video.VideoPath);
            }

            return string.Empty;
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

        public virtual int GetDuration(object Entry)
        {
            if (LengthProperty == null)
            {
                return 1;
            }

            int Length = Convert.ToInt32(LengthProperty.GetValue(Entry));
            if (HasEndFrame)
            {
                Length -= ((SceneEvent)Entry).Frame;
            }

            return Math.Max(1, Length);
        }

        public void SetDuration(object Entry, int Duration)
        {
            if (IsCameraChangeTrack && Duration == 1)
            {
                // A single frame is a plain cut.
                LengthProperty.SetValue(Entry, 0);
                return;
            }

            LengthProperty.SetValue(Entry, Duration);
        }

        /// <summary>
        /// Whether the mouse can pull the end of an entry. A plain camera cut has none: it is too thin to be moved without pulling it.
        /// </summary>
        public bool CanStretch(object Entry)
        {
            SceneCameraCut CameraCut = Entry as SceneCameraCut;
            return IsStretchable && (CameraCut == null || CameraCut.DissolveFrames > 0);
        }

        /// <summary>
        /// The last frame an entry can start on. One of a box can end in the next ones; that of a page must end on its timeline.
        /// </summary>
        public int GetLastStart(object Entry, int SceneLength, bool KeepsEnd)
        {
            int KeptLength = 1;
            if (HasEndFrame && KeepsEnd)
            {
                KeptLength = GetDuration(Entry);
            }

            return Math.Max(0, SceneLength - KeptLength);
        }

        /// <summary>
        /// The length of the timeline that holds an entry: that of its box on a track that gathers those of several, or the shown one.
        /// </summary>
        public virtual int GetTimelineLength(object Entry, int ShownLength)
        {
            return ShownLength;
        }

        /// <summary>
        /// How many entries each box gives to a track that gathers those of several; none on a track of a single timeline.
        /// </summary>
        public virtual List<int> GetBoxCounts()
        {
            return new List<int>();
        }

        public virtual void MoveTo(object Entry, int Frame)
        {
            SceneEvent MovedEvent = (SceneEvent)Entry;
            int PreviousFrame = MovedEvent.Frame;
            if (HasEndFrame)
            {
                int EndFrame = Convert.ToInt32(LengthProperty.GetValue(Entry));
                if (EndFrame > PreviousFrame)
                {
                    LengthProperty.SetValue(Entry, Frame + EndFrame - PreviousFrame);
                }
            }

            MovedEvent.Frame = Frame;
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

        public virtual object AddEntry(int Frame)
        {
            object Entry = CreateEntry(Frame);
            if (GroupNameProperty != null)
            {
                ListEntry.Add(Entry);
            }

            ListSceneEntry.Add(Entry);
            return Entry;
        }

        protected object CreateEntry(int Frame)
        {
            object Entry = Activator.CreateInstance(EntryType);
            ((SceneEvent)Entry).Frame = Frame;
            TakeEntry(Entry);
            return Entry;
        }

        public virtual void DeleteEntries(HashSet<object> SetDeletedEntry)
        {
            if (GroupNameProperty != null)
            {
                DeleteEntries(ListEntry, SetDeletedEntry);
            }

            DeleteEntries(ListSceneEntry, SetDeletedEntry);
        }

        // Moves the entries that stay together instead of closing one gap at a time: captured scenes have very long lists.
        public static void DeleteEntries(IList ListKeptEntry, HashSet<object> SetDeletedEntry)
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
        private enum PressedActions { Scrub, None, DragSelection, StretchEntry, DrawArea }

        private const int LabelWidth = 124;
        private const int RulerHeight = 26;
        private const int LaneHeight = 25;
        private const int ShortestView = 20;
        private static readonly Color UnderColor = Color.FromArgb(86, 102, 106);
        private static readonly Color UnderNameColor = Color.FromArgb(172, 184, 188);
        // The end of a bar the mouse can pull, unless the bar is too short to leave it that much.
        private const int EndWidth = 6;
        private const double ZoomStep = 1.5;
        private readonly List<SceneWorkbenchTrack> ListTrack;
        private readonly List<SceneWorkbenchTrack> ListVisibleTrack;
        // What the scene plays meanwhile, drawn in gray behind the entries of a box.
        private readonly List<SceneUnderTrack> ListUnderTrack;
        private readonly HashSet<string> SetExpandedCamera;
        private readonly HashSet<string> SetExpandedStageObject;
        private readonly object VisibleEntry;
        private readonly Panel ScrollPanel;
        private readonly ContextMenuStrip TrackMenu;
        private readonly ToolStripMenuItem AddEntryMenuItem;
        private readonly ToolStripMenuItem AddLineMenuItem;
        private readonly ToolStripMenuItem SmoothMenuItem;
        private SceneWorkbenchTrack MenuTrack;
        private int MenuFrame;
        private int SceneLength;
        private PressedActions PressedAction;
        private bool KeepsSelection;
        private int DragStartX;
        private int DragStartFrame;
        private int DragFrame;
        private int FirstDragFrame;
        private int LastDragFrame;
        private bool DragStarted;
        // The length the mouse gives to the selected entry while it pulls its end.
        private int StretchedDuration;
        // The rectangle drawn to select what it touches, between the point where the mouse was pressed and where it is.
        private Point AreaStart;
        private Point AreaEnd;
        public readonly SceneTimelineSelection Selection;
        private int _Frame;
        // The part of the scene shown: its whole length at zoom 1, starting from FirstFrame.
        private double Zoom;
        private double FirstFrame;
        // Whether it is the timeline of a box: it shows what moves in the box, and which objects have nothing in it.
        public bool ShowsBox;
        // Whether a clip must end on the timeline, as on that of a page.
        public bool KeepsClipEnds;
        // The answers the scene is shown through; null on a timeline that shows only one of its own.
        private readonly SceneShownPath ShownPath;
        // Moves the shown part; only visible while zoomed.
        public readonly HScrollBar FrameScroll;

        public event EventHandler SelectionChanged;
        public event EventHandler FrameChanged;
        public event EventHandler EntryAdded;
        public event EventHandler TimelineEdited;
        public event MouseEventHandler CameraMenuRequested;

        // Whether some of what the scene plays meanwhile is shown in gray.
        public bool ShowsUnder
        {
            get
            {
                return ListUnderTrack.Count > 0;
            }
        }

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

        public SceneWorkbenchTimeline(List<SceneWorkbenchTrack> ListTrack, int SceneLength, object VisibleEntry, Panel ScrollPanel, SceneShownPath ShownPath)
        {
            this.ShownPath = ShownPath;
            this.ListTrack = ListTrack;
            this.SceneLength = SceneLength;
            this.VisibleEntry = VisibleEntry;
            this.ScrollPanel = ScrollPanel;
            ListVisibleTrack = new List<SceneWorkbenchTrack>();
            ListUnderTrack = new List<SceneUnderTrack>();
            Selection = new SceneTimelineSelection();
            SetExpandedCamera = new HashSet<string>(StringComparer.Ordinal);
            SetExpandedStageObject = new HashSet<string>(StringComparer.Ordinal);
            TrackMenu = new ContextMenuStrip();
            TrackMenu.ItemClicked += SelectTrackMenuItem;
            AddEntryMenuItem = new ToolStripMenuItem();
            AddLineMenuItem = new ToolStripMenuItem();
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
            double NextFirstFrame = FirstFrame;
            if (FrameMoved && (Frame < FirstFrame || Frame >= FirstFrame + VisibleLength()))
            {
                NextFirstFrame = Frame;
            }

            ShowFrames(Math.Min(Zoom, GetLargestZoom()), NextFirstFrame);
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
            ShowFrames(1, 0);
        }

        private double GetLargestZoom()
        {
            return Math.Max(1, SceneLength / Convert.ToDouble(ShortestView));
        }

        private double VisibleLength()
        {
            return SceneLength / Zoom;
        }

        /// <summary>
        /// Zooms while keeping the frame at that position in place.
        /// </summary>
        private void ZoomAround(int X, double Factor)
        {
            double Part = Math.Clamp((X - LabelWidth) / Convert.ToDouble(TimeWidth()), 0, 1);
            double KeptFrame = FirstFrame + Part * VisibleLength();
            double NextZoom = Math.Clamp(Zoom * Factor, 1, GetLargestZoom());
            ShowFrames(NextZoom, KeptFrame - Part * SceneLength / NextZoom);
        }

        private void ShowFrames(double NextZoom, double NextFirstFrame)
        {
            Zoom = NextZoom;
            FirstFrame = Math.Clamp(NextFirstFrame, 0, SceneLength - VisibleLength());
            FrameScroll.Visible = Zoom > 1;
            FrameScroll.Maximum = Math.Max(0, SceneLength - 1);
            FrameScroll.LargeChange = Math.Max(1, Convert.ToInt32(Math.Floor(VisibleLength())));
            FrameScroll.SmallChange = Math.Max(1, FrameScroll.LargeChange / 10);
            FrameScroll.Value = Convert.ToInt32(Math.Floor(FirstFrame));
            Invalidate();
        }

        private void ScrollFrames(object sender, ScrollEventArgs e)
        {
            FirstFrame = Math.Clamp(e.NewValue, 0, SceneLength - VisibleLength());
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

        public void ShowUnder(List<SceneUnderTrack> ListSceneTrack)
        {
            ListUnderTrack.Clear();
            ListUnderTrack.AddRange(ListSceneTrack);
            Invalidate();
        }

        /// <summary>
        /// Shows the entries on their tracks read again. The selection stays the same, and is only announced when some of its entries are gone.
        /// </summary>
        public void RefreshTracks(List<SceneWorkbenchTrack> ListSceneTrack)
        {
            SceneWorkbenchTrack PreviousTrack = Selection.MainTrack;
            int SelectedCount = Selection.Count;
            ListTrack.Clear();
            ListTrack.AddRange(ListSceneTrack);
            UpdateVisibleTracks();
            Selection.ChangeTracks(ListTrack);
            if (Selection.Count == 0 && PreviousTrack != null)
            {
                foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
                {
                    if (SceneTrack.IsSameTrack(PreviousTrack))
                    {
                        Selection.Select(SceneTrack, null);
                    }
                }
            }

            if (Selection.Count != SelectedCount)
            {
                NotifySelection();
            }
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
                if (!IsInAnswer(TickFrame))
                {
                    TextRenderer.DrawText(Canvas, GetFrameName(TickFrame), Font, new Point(Math.Min(X + 3, Width - 36), 4), ForeColor);
                }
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
                    if (ShowsBox && !HoldsEntries(VisibleTrack))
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

                List<SceneEntryName> ListName = new List<SceneEntryName>();
                DrawUnderEntries(Canvas, VisibleTrack, Y, ListName);
                foreach (object Entry in VisibleTrack.ListEntry)
                {
                    if (!IsShown(Entry))
                    {
                        continue;
                    }

                    Rectangle Bounds = GetEntryBounds(VisibleTrack, Entry, Y);
                    AddEntryName(ListName, Entry, Bounds, false);
                    Canvas.FillRectangle(EntryBrush, Bounds);
                    SceneDialogue Dialogue = Entry as SceneDialogue;
                    if (Dialogue != null && Dialogue.ListAnswer.Count > 0)
                    {
                        SolidBrush QuestionBrush = new SolidBrush(SceneBoxLayout.AnswerColor);
                        Canvas.FillRectangle(QuestionBrush, Bounds.X, Bounds.Bottom, Bounds.Width, 3);
                        QuestionBrush.Dispose();
                    }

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

                    if (IsStretched(Entry))
                    {
                        TextRenderer.DrawText(Canvas, StretchedDuration + " frames", Font, new Point(Bounds.Right + 4, Y + 4), ForeColor);
                    }
                }

                DrawEntryNames(Canvas, ListName);
                Canvas.ResetClip();
                EntryBrush.Dispose();
            }

            DrawParts(Canvas);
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

        private void DrawUnderEntries(Graphics Canvas, SceneWorkbenchTrack VisibleTrack, int LaneY, List<SceneEntryName> ListName)
        {
            foreach (SceneUnderTrack UnderTrack in ListUnderTrack)
            {
                if (!UnderTrack.IsSameTrack(VisibleTrack))
                {
                    continue;
                }

                SolidBrush UnderBrush = new SolidBrush(UnderColor);
                foreach (object Entry in UnderTrack.ListUnderEntry)
                {
                    Rectangle Bounds = GetEntryBounds(UnderTrack, Entry, LaneY);
                    AddEntryName(ListName, Entry, Bounds, true);
                    Canvas.FillRectangle(UnderBrush, Bounds);
                }

                UnderBrush.Dispose();
            }
        }

        private void AddEntryName(List<SceneEntryName> ListName, object Entry, Rectangle Bounds, bool IsUnder)
        {
            string EntryName = SceneWorkbenchTrack.GetEntryName(Entry);
            if (EntryName.Length > 0 && Bounds.Right > LabelWidth && Bounds.X < Width && !IsStretched(Entry))
            {
                ListName.Add(new SceneEntryName(EntryName, Bounds, IsUnder));
            }
        }

        /// <summary>
        /// Writes the names of the entries of a track, each on its entry or up to the next one. One without enough room isn't written.
        /// </summary>
        private void DrawEntryNames(Graphics Canvas, List<SceneEntryName> ListName)
        {
            const int ShortestName = 44;
            const TextFormatFlags NameFormat = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            ListName.Sort(SceneEntryName.CompareStarts);
            for (int N = 0; N < ListName.Count; N++)
            {
                SceneEntryName EntryName = ListName[N];
                int NextX = Width;
                if (N + 1 < ListName.Count)
                {
                    NextX = ListName[N + 1].EntryBounds.X;
                }

                int NameX = Math.Max(LabelWidth, EntryName.EntryBounds.X);
                int NameEnd = Math.Min(NextX, EntryName.EntryBounds.Right);
                Color NameColor = Color.Black;
                if (EntryName.EntryBounds.Right - NameX < ShortestName)
                {
                    NameX = EntryName.EntryBounds.Right;
                    NameEnd = NextX;
                    NameColor = ForeColor;
                }

                if (EntryName.IsUnder)
                {
                    NameColor = UnderNameColor;
                }

                if (NameEnd - NameX >= ShortestName)
                {
                    TextRenderer.DrawText(Canvas, EntryName.Name, Font, new Rectangle(NameX, EntryName.EntryBounds.Y, NameEnd - NameX, EntryName.EntryBounds.Height), NameColor, NameFormat);
                }
            }
        }

        /// <summary>
        /// Marks where each box starts, and tints the frames of the answers the scene is shown through, under their text.
        /// </summary>
        private void DrawParts(Graphics Canvas)
        {
            if (ShownPath == null)
            {
                return;
            }

            List<SceneShownPart> ListPart = SceneShownPath.GetParts(ShownPath.Route);
            for (int P = 0; P < ListPart.Count; P++)
            {
                SceneRoutePart ShownPart = ListPart[P].Part;
                int BorderX = GetX(ShownPart.Frame);
                if (P > 0 && BorderX >= LabelWidth)
                {
                    Canvas.DrawLine(Pens.SlateGray, BorderX, RulerHeight, BorderX, Height);
                }

                SceneAnswer PartAnswer = ShownPath.GetAnswer(ShownPart.Timeline);
                if (PartAnswer == null)
                {
                    continue;
                }

                int StartX = Math.Max(LabelWidth, BorderX);
                int PartWidth = Math.Min(Width, GetX(ListPart[P].EndFrame)) - StartX;
                if (PartWidth <= 0)
                {
                    continue;
                }

                Color PartColor = SceneBoxLayout.AnswerColor;
                if (PartAnswer.PlaysWithScene())
                {
                    PartColor = SceneBoxLayout.LayerColor;
                }

                SolidBrush RulerBrush = new SolidBrush(PartColor);
                Canvas.FillRectangle(RulerBrush, StartX, 0, PartWidth, RulerHeight);
                RulerBrush.Dispose();
                TextRenderer.DrawText(Canvas, PartAnswer.Text, Font, new Rectangle(StartX, 4, PartWidth, 18), Color.White, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                SolidBrush PartBrush = new SolidBrush(Color.FromArgb(45, PartColor));
                Canvas.FillRectangle(PartBrush, StartX, RulerHeight, PartWidth, Height);
                PartBrush.Dispose();
            }
        }

        private bool IsInAnswer(int TimelineFrame)
        {
            if (ShownPath == null)
            {
                return false;
            }

            foreach (SceneShownPart ShownPart in SceneShownPath.GetParts(ShownPath.Route))
            {
                if (TimelineFrame >= ShownPart.Part.Frame && TimelineFrame < ShownPart.EndFrame && ShownPath.GetAnswer(ShownPart.Part.Timeline) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The name of a frame: its number on the timeline it belongs to.
        /// </summary>
        public string GetFrameName(int TimelineFrame)
        {
            if (ShownPath == null)
            {
                return TimelineFrame.ToString();
            }

            return ShownPath.DescribeFrame(TimelineFrame);
        }

        /// <summary>
        /// Draws a line between the keys an object or a camera moves between. An arrow shows one that starts from where the box before left it.
        /// </summary>
        private void DrawMovements(Graphics Canvas, SceneWorkbenchTrack MovingTrack, int LaneY)
        {
            List<SceneMovingKey> ListKey = new List<SceneMovingKey>();
            foreach (SceneMovingKey MovingKey in MovingTrack.ListEntry)
            {
                ListKey.Add(MovingKey);
            }

            ListKey.Sort(SceneMovement.CompareFrames);
            int LineY = LaneY + LaneHeight / 2;
            Pen MovementPen = new Pen(MovingTrack.Color, 2);
            if (MovingTrack.KeyBefore != null && ListKey.Count > 0 && ListKey[0].Frame > 0 && SceneMovement.Moves(MovingTrack.KeyBefore, ListKey[0]))
            {
                Canvas.DrawLine(MovementPen, GetX(0), LineY, GetX(ListKey[0].Frame), LineY);
                TextRenderer.DrawText(Canvas, "◂", Font, new Point(LabelWidth, LaneY + 4), Color.Gold);
            }

            for (int K = 1; K < ListKey.Count; K++)
            {
                if (SceneMovement.Moves(ListKey[K - 1], ListKey[K]))
                {
                    Canvas.DrawLine(MovementPen, GetX(ListKey[K - 1].Frame), LineY, GetX(ListKey[K].Frame), LineY);
                }
            }

            MovementPen.Dispose();
        }

        private bool HoldsEntries(SceneWorkbenchTrack GroupHeading)
        {
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                if (SceneTrack.Group == GroupHeading.Group && SceneTrack.GroupName == GroupHeading.GroupName)
                {
                    if (SceneTrack.ListEntry.Count > 0)
                    {
                        return true;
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
                if (IsShown(Entry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(e.Location))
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

            if (!KeepsSelection && ClickedEntry != null && IsOnEnd(ClickedTrack, ClickedEntry, LaneY, e.X))
            {
                SelectEntry(ClickedTrack, ClickedEntry);
                DragStartX = e.X;
                StretchedDuration = ClickedTrack.GetDuration(ClickedEntry);
                PressedAction = PressedActions.StretchEntry;
                Capture = true;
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

            DragStartX = e.X;
            DragStartFrame = ClickedTrack.GetFrame(ClickedEntry);
            DragFrame = DragStartFrame;
            FirstDragFrame = DragStartFrame - Selection.GetFirstFrame();
            LastDragFrame = DragStartFrame + Math.Max(0, Selection.GetLargestMove(SceneLength, KeepsClipEnds));
            // Clicking entries one by one to select them must not move them.
            DragStarted = Selection.Count == 1;
            PressedAction = PressedActions.DragSelection;
            Capture = true;
            Scrub(DragStartFrame);
        }

        /// <summary>
        /// Whether the mouse is on the end of a bar it can pull.
        /// </summary>
        private bool IsOnEnd(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY, int X)
        {
            Rectangle Bounds = GetEntryBounds(EntryTrack, Entry, LaneY);
            return EntryTrack.CanStretch(Entry) && X >= Bounds.Right - Math.Min(EndWidth, Bounds.Width / 3);
        }

        private bool IsStretched(object Entry)
        {
            return PressedAction == PressedActions.StretchEntry && Entry == Selection.MainEntry;
        }

        // Shows which ends the mouse can pull.
        private void ShowCursor(Point Location)
        {
            Cursor = Cursors.Default;
            int TrackIndex = (Location.Y - RulerHeight) / LaneHeight;
            if (Location.Y < RulerHeight || TrackIndex >= ListVisibleTrack.Count || !ListVisibleTrack[TrackIndex].IsStretchable)
            {
                return;
            }

            SceneWorkbenchTrack HoveredTrack = ListVisibleTrack[TrackIndex];
            int LaneY = RulerHeight + TrackIndex * LaneHeight;
            foreach (object Entry in HoveredTrack.ListEntry)
            {
                if (GetEntryBounds(HoveredTrack, Entry, LaneY).Contains(Location) && IsOnEnd(HoveredTrack, Entry, LaneY, Location.X))
                {
                    Cursor = Cursors.SizeWE;
                }
            }
        }

        private Rectangle GetArea()
        {
            int X = Math.Min(AreaStart.X, AreaEnd.X);
            int Y = Math.Min(AreaStart.Y, AreaEnd.Y);
            return new Rectangle(X, Y, Math.Abs(AreaEnd.X - AreaStart.X) + 1, Math.Abs(AreaEnd.Y - AreaStart.Y) + 1);
        }

        private bool IsInArea(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY)
        {
            return IsShown(Entry) && GetEntryBounds(EntryTrack, Entry, LaneY).IntersectsWith(GetArea());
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
                AddEntryMenuItem.Text = "Add " + ClickedTrack.GetDisplayName() + " at " + GetFrameName(FrameAtMouse);
                TrackMenu.Items.Add(AddEntryMenuItem);
                if (ClickedTrack.UsesNumberedMarkers)
                {
                    AddLineMenuItem.Text = "Add line without a pause at " + GetFrameName(FrameAtMouse);
                    TrackMenu.Items.Add(AddLineMenuItem);
                }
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
                if (IsShown(Entry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(MouseLocation))
                {
                    string EntryLabel = ClickedTrack.GetDisplayName();
                    if (ClickedTrack.UsesNumberedMarkers)
                    {
                        EntryLabel += " " + ClickedTrack.GetDialogueNumber(Entry);
                    }

                    ToolStripItem SelectEntryMenuItem = TrackMenu.Items.Add("Select " + EntryLabel + " at frame " + GetFrameName(ClickedTrack.GetFrame(Entry)));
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
            if (e.ClickedItem == AddEntryMenuItem || e.ClickedItem == AddLineMenuItem)
            {
                object AddedEntry = MenuTrack.AddEntry(MenuFrame);
                if (e.ClickedItem == AddLineMenuItem)
                {
                    SceneBoxEdit.MakeLine((SceneDialogue)AddedEntry);
                }

                SelectEntry(MenuTrack, AddedEntry);
                if (EntryAdded != null)
                {
                    EntryAdded(this, EventArgs.Empty);
                }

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
            else if (PressedAction == PressedActions.StretchEntry)
            {
                int AddedFrames = Convert.ToInt32((e.X - DragStartX) * VisibleLength() / TimeWidth());
                StretchedDuration = Math.Max(1, Selection.MainTrack.GetDuration(Selection.MainEntry) + AddedFrames);
                Invalidate();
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
            else
            {
                ShowCursor(e.Location);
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
                    Selection.Move(DragFrame - DragStartFrame);
                    NotifyEdit();
                    Scrub(DragFrame);
                }
                else if (!KeepsSelection && !DragStarted)
                {
                    SelectEntry(Selection.MainTrack, Selection.MainEntry);
                }
            }
            else if (PressedAction == PressedActions.StretchEntry)
            {
                PressedAction = PressedActions.None;
                Capture = false;
                if (StretchedDuration != Selection.MainTrack.GetDuration(Selection.MainEntry))
                {
                    Selection.MainTrack.SetDuration(Selection.MainEntry, StretchedDuration);
                    NotifyEdit();
                    // The last frame of its time.
                    Scrub(Math.Min(Selection.MainTrack.GetFrame(Selection.MainEntry) + StretchedDuration, SceneLength) - 1);
                }

                Invalidate();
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
            bool HoldsEntry = PressedAction == PressedActions.DragSelection || PressedAction == PressedActions.StretchEntry;
            if (!Capture && (HoldsEntry || PressedAction == PressedActions.DrawArea))
            {
                PressedAction = PressedActions.None;
                Invalidate();
            }
        }

        // The timeline of a clip shows nothing else.
        private bool IsShown(object Entry)
        {
            return VisibleEntry == null || Entry == VisibleEntry;
        }

        /// <summary>
        /// The frame an entry is drawn on: where it would go while it is dragged.
        /// </summary>
        private int GetShownFrame(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            int EntryFrame = EntryTrack.GetFrame(Entry);
            if (PressedAction == PressedActions.DragSelection && Selection.Contains(Entry))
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
                    if (Dialogue != Entry && IsShown(Dialogue))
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
                    // A dialogue on the last frame of the box is still shown whole.
                    X = Math.Min(X, GetX(SceneLength) - MarkerWidth);
                }

                return new Rectangle(X, LaneY + 4, MarkerWidth, LaneHeight - 8);
            }

            int Duration = EntryTrack.GetDuration(Entry);
            if (IsStretched(Entry))
            {
                Duration = StretchedDuration;
            }

            return new Rectangle(X, LaneY + 5, Math.Max(5, GetX(Start + Duration) - X), LaneHeight - 10);
        }

        private int TimeWidth()
        {
            return Math.Max(1, Width - LabelWidth - 6);
        }

        private int GetX(int TimelineFrame)
        {
            double ShownFrame = Math.Clamp(TimelineFrame, 0, SceneLength) - FirstFrame;
            return LabelWidth + Convert.ToInt32(Math.Floor(ShownFrame * TimeWidth() * Zoom / SceneLength));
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
            double ClickedFrame = FirstFrame + (X - LabelWidth) * Convert.ToDouble(SceneLength) / (TimeWidth() * Zoom);
            return Math.Clamp(Convert.ToInt32(Math.Floor(ClickedFrame)), 0, SceneLength - 1);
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
                AddLineMenuItem.Dispose();
                SmoothMenuItem.Dispose();
                TrackMenu.Dispose();
                FrameScroll.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
