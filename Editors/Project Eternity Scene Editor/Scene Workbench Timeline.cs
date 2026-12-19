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
                    if (Equals(GroupNameProperty.GetValue(SceneEntry), GroupName))
                    {
                        ListEntry.Add(SceneEntry);
                    }
                }
            }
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

        public void MoveTo(object Entry, int Frame, int SceneLength)
        {
            int PreviousFrame = GetFrame(Entry);
            if (HasEndFrame)
            {
                int EndFrame = Convert.ToInt32(LengthProperty.GetValue(Entry));
                if (EndFrame > PreviousFrame)
                {
                    int Duration = EndFrame - PreviousFrame;
                    Frame = Math.Min(Frame, Math.Max(0, SceneLength - Duration));
                    LengthProperty.SetValue(Entry, Frame + Duration);
                }
            }

            FrameProperty.SetValue(Entry, Frame);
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

        public void DeleteEntry(object Entry)
        {
            if (GroupNameProperty != null)
            {
                ListEntry.Remove(Entry);
            }

            ListSceneEntry.Remove(Entry);
        }
    }

    public sealed class SceneWorkbenchTimeline : Control
    {
        private const int LabelWidth = 124;
        private const int RulerHeight = 26;
        private const int LaneHeight = 25;
        private readonly List<SceneWorkbenchTrack> ListTrack;
        private readonly List<SceneWorkbenchTrack> ListVisibleTrack;
        private readonly HashSet<string> SetExpandedCamera;
        private readonly HashSet<string> SetExpandedStageObject;
        private readonly object VisibleEntry;
        private readonly Panel ScrollPanel;
        private readonly ContextMenuStrip TrackMenu;
        private readonly ToolStripMenuItem AddEntryMenuItem;
        private SceneWorkbenchTrack MenuTrack;
        private int MenuFrame;
        private int SceneLength;
        private int DragStartX;
        private int DragStartFrame;
        private int DragFrame;
        private bool Dragging;
        private SceneWorkbenchTrack _SelectedTrack;
        private object _SelectedEntry;
        private int _Frame;

        public event EventHandler SelectionChanged;
        public event EventHandler FrameChanged;
        public event EventHandler TimelineEdited;
        public event MouseEventHandler CameraMenuRequested;

        public SceneWorkbenchTrack SelectedTrack
        {
            get
            {
                return _SelectedTrack;
            }
        }

        public object SelectedEntry
        {
            get
            {
                return _SelectedEntry;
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
            this.VisibleEntry = VisibleEntry;
            this.ScrollPanel = ScrollPanel;
            ListVisibleTrack = new List<SceneWorkbenchTrack>();
            SetExpandedCamera = new HashSet<string>(StringComparer.Ordinal);
            SetExpandedStageObject = new HashSet<string>(StringComparer.Ordinal);
            TrackMenu = new ContextMenuStrip();
            TrackMenu.ItemClicked += SelectTrackMenuItem;
            AddEntryMenuItem = new ToolStripMenuItem();
            Dock = DockStyle.Top;
            DoubleBuffered = true;
            ForeColor = Color.FromArgb(226, 233, 237);
            BackColor = Color.FromArgb(25, 33, 39);
            UpdateVisibleTracks();
        }

        public void ShowFrame(int Frame, int SceneLength)
        {
            _Frame = Frame;
            this.SceneLength = SceneLength;
            Invalidate();
        }

        public void ReplaceTracks(List<SceneWorkbenchTrack> ListSceneTrack)
        {
            ListTrack.Clear();
            ListTrack.AddRange(ListSceneTrack);
            UpdateVisibleTracks();
            if (_SelectedEntry != null)
            {
                foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
                {
                    if (SceneTrack.ListEntry.Contains(_SelectedEntry))
                    {
                        SelectEntry(SceneTrack, _SelectedEntry);
                        return;
                    }
                }

                SelectEntry(null, null);
                return;
            }

            _SelectedTrack = null;
            Invalidate();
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
            _SelectedTrack = EntryTrack;
            _SelectedEntry = Entry;
            Invalidate();
            if (SelectionChanged != null)
            {
                SelectionChanged(this, EventArgs.Empty);
            }
        }

        public void DeleteSelection()
        {
            if (_SelectedEntry != null)
            {
                _SelectedTrack.DeleteEntry(_SelectedEntry);
                SelectEntry(_SelectedTrack, null);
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
                int TickFrame = T * SceneLength / 5;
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

                    TextRenderer.DrawText(Canvas, Arrow, Font, new Point(8, Y + 4), ForeColor);
                    TextRenderer.DrawText(Canvas, VisibleTrack.Name, Font, new Point(26, Y + 4), ForeColor);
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
                foreach (object Entry in VisibleTrack.ListEntry)
                {
                    if (VisibleEntry != null && VisibleEntry != Entry)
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

                    if (Entry == _SelectedEntry)
                    {
                        Canvas.DrawRectangle(Pens.White, Bounds.X, Bounds.Y, Bounds.Width - 1, Bounds.Height - 1);
                    }
                }

                EntryBrush.Dispose();
            }

            int PlayheadX = GetX(_Frame);
            Canvas.DrawLine(Pens.White, PlayheadX, 0, PlayheadX, Height);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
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
                if ((VisibleEntry == null || Entry == VisibleEntry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(e.Location))
                {
                    int Distance = Math.Abs(GetX(ClickedTrack.GetFrame(Entry)) - e.X);
                    if (Distance < NearestStart)
                    {
                        ClickedEntry = Entry;
                        NearestStart = Distance;
                    }
                }
            }

            SelectEntry(ClickedTrack, ClickedEntry);
            if (ClickedEntry == null)
            {
                Scrub(FrameAtMouse);
                return;
            }

            DragStartX = e.X;
            DragStartFrame = ClickedTrack.GetFrame(ClickedEntry);
            DragFrame = DragStartFrame;
            Dragging = true;
            Capture = true;
            Scrub(DragStartFrame);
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

            foreach (object Entry in ClickedTrack.ListEntry)
            {
                if ((VisibleEntry == null || Entry == VisibleEntry) && GetEntryBounds(ClickedTrack, Entry, LaneY).Contains(MouseLocation))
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
            else
            {
                SelectEntry(MenuTrack, e.ClickedItem.Tag);
                Scrub(MenuTrack.GetFrame(e.ClickedItem.Tag));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Dragging)
            {
                int Delta = Convert.ToInt32((e.X - DragStartX) * Convert.ToDouble(SceneLength) / TimeWidth());
                DragFrame = Math.Clamp(DragStartFrame + Delta, 0, SceneLength - 1);
                Scrub(DragFrame);
            }
            else if (e.Button == MouseButtons.Left && e.X >= LabelWidth)
            {
                Scrub(GetFrameAt(e.X));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (Dragging && e.Button == MouseButtons.Left)
            {
                Dragging = false;
                Capture = false;
                if (DragFrame != DragStartFrame)
                {
                    _SelectedTrack.MoveTo(_SelectedEntry, DragFrame, SceneLength);
                    NotifyEdit();
                    Scrub(_SelectedTrack.GetFrame(_SelectedEntry));
                }
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && Dragging)
            {
                Dragging = false;
                Invalidate();
            }
        }

        private Rectangle GetEntryBounds(SceneWorkbenchTrack EntryTrack, object Entry, int LaneY)
        {
            int Start = EntryTrack.GetFrame(Entry);
            if (Dragging && Entry == _SelectedEntry)
            {
                Start = DragFrame;
            }

            int X = GetX(Start);
            if (EntryTrack.UsesNumberedMarkers)
            {
                int MarkerWidth = 24;
                foreach (object Dialogue in EntryTrack.ListEntry)
                {
                    if (Dialogue != Entry)
                    {
                        int Distance = GetX(EntryTrack.GetFrame(Dialogue)) - X;
                        if (Distance > 0)
                        {
                            MarkerWidth = Math.Min(MarkerWidth, Math.Max(1, Distance - 2));
                        }
                    }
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
            return LabelWidth + Math.Clamp(TimelineFrame, 0, SceneLength) * TimeWidth() / SceneLength;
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
            return Math.Clamp((X - LabelWidth) * SceneLength / TimeWidth(), 0, SceneLength - 1);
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
                TrackMenu.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
