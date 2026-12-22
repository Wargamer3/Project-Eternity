using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The main timeline: the boxes of a scene one after the other, on as many rows as they need.
    /// </summary>
    public sealed class SceneBoxView : Control
    {
        private const int BoxMargin = 12;
        private const int BoxGap = 4;
        private const int BoxHeight = 68;
        private const int StopWidth = 142;
        private const int ShortestWidth = 124;
        private const int LongestWidth = 260;
        private const int EdgeWidth = 7;
        private static readonly Color AnimationColor = Color.FromArgb(63, 72, 204);
        private static readonly Color DialogueColor = Color.FromArgb(34, 140, 66);
        private static readonly Color SignalColor = Color.FromArgb(178, 98, 24);
        private readonly List<SceneBox> ListBox;
        private readonly List<Rectangle> ListBounds;
        private readonly Panel ScrollPanel;
        private readonly Font TitleFont;
        private readonly ToolTip CrossingTip;
        private SceneBox _SelectedBox;
        private int _Frame;
        private SceneBox ShownBox;
        // The box whose end the mouse holds, and its length while it does.
        private SceneBox StretchedBox;
        private int StretchStartX;
        private int StretchLength;
        private SceneBox ScrubbedBox;

        public event EventHandler BoxSelected;
        public event EventHandler BoxOpened;
        public event EventHandler FrameChanged;
        public event EventHandler BoxStretched;
        public event MouseEventHandler MenuRequested;

        public SceneBox SelectedBox
        {
            get
            {
                return _SelectedBox;
            }
            set
            {
                _SelectedBox = value;
                Invalidate();
            }
        }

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
                return StretchLength;
            }
        }

        public SceneBoxView(Panel ScrollPanel)
        {
            this.ScrollPanel = ScrollPanel;
            ListBox = new List<SceneBox>();
            ListBounds = new List<Rectangle>();
            TitleFont = new Font(Font, FontStyle.Bold);
            CrossingTip = new ToolTip();
            Dock = DockStyle.Top;
            DoubleBuffered = true;
            ForeColor = Color.White;
            BackColor = Color.FromArgb(25, 33, 39);
        }

        public void ShowBoxes(SceneBoxes Boxes)
        {
            ListBox.Clear();
            foreach (SceneBox Box in Boxes.ListBox)
            {
                if (!Box.Hidden)
                {
                    ListBox.Add(Box);
                }
            }

            if (!ListBox.Contains(_SelectedBox))
            {
                _SelectedBox = null;
            }

            ShownBox = Boxes.GetShownBox(_Frame);
            PlaceBoxes();
        }

        public void ShowFrame(int Frame, SceneBoxes Boxes)
        {
            _Frame = Frame;
            ShownBox = Boxes.GetShownBox(Frame);
            Invalidate();
        }

        /// <summary>
        /// A longer part gets a wider box, within limits: a short one keeps its name readable and a long one leaves room for the others.
        /// </summary>
        private int GetBoxWidth(SceneBox Box)
        {
            if (Box.Stop != null)
            {
                return StopWidth;
            }

            return Math.Clamp(ShortestWidth + Box.Length / 4, ShortestWidth, LongestWidth);
        }

        private void PlaceBoxes()
        {
            ListBounds.Clear();
            int X = BoxMargin;
            int Y = BoxMargin;
            foreach (SceneBox Box in ListBox)
            {
                int BoxWidth = GetBoxWidth(Box);
                if (X > BoxMargin && X + BoxWidth > Width - BoxMargin)
                {
                    X = BoxMargin;
                    Y += BoxHeight + BoxMargin;
                }

                if (Box == StretchedBox)
                {
                    // The box stays on its row while its end follows the mouse.
                    BoxWidth = Math.Max(ShortestWidth / 2, BoxWidth + StretchLength - Box.Length);
                }

                ListBounds.Add(new Rectangle(X, Y, BoxWidth, BoxHeight));
                X += BoxWidth + BoxGap;
            }

            Height = Y + BoxHeight + BoxMargin;
            ScrollPanel.AutoScrollMinSize = new Size(0, Height);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceBoxes();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            for (int B = 0; B < ListBox.Count; B++)
            {
                if (ListBounds[B].IntersectsWith(e.ClipRectangle))
                {
                    DrawBox(e.Graphics, ListBox[B], ListBounds[B]);
                }
            }
        }

        private void DrawBox(Graphics Canvas, SceneBox Box, Rectangle Bounds)
        {
            const TextFormatFlags TextFormat = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Color BoxColor = AnimationColor;
            string Detail = Box.Detail;
            string Duration = string.Empty;
            if (Box.Stop is Core.Scene.SceneDialogue)
            {
                BoxColor = DialogueColor;
            }
            else if (Box.Stop != null)
            {
                BoxColor = SignalColor;
            }
            else
            {
                int Length = Box.Length;
                if (Box == StretchedBox)
                {
                    Length = StretchLength;
                    Detail = Box.Length + " → " + Length + " frames";
                }

                Duration = (Length / Timeline.FramesPerSeconds).ToString("0.0", CultureInfo.CurrentCulture) + " s";
            }

            SolidBrush BoxBrush = new SolidBrush(BoxColor);
            Canvas.FillRectangle(BoxBrush, Bounds);
            BoxBrush.Dispose();
            int TextWidth = Bounds.Width - 16;
            TextRenderer.DrawText(Canvas, Box.Title, TitleFont, new Rectangle(Bounds.X + 8, Bounds.Y + 8, TextWidth, 18), ForeColor, TextFormat);
            TextRenderer.DrawText(Canvas, Detail, Font, new Rectangle(Bounds.X + 8, Bounds.Y + 27, TextWidth, 16), ForeColor, TextFormat);
            TextRenderer.DrawText(Canvas, Duration, Font, new Rectangle(Bounds.X + 8, Bounds.Y + 44, TextWidth, 16), ForeColor, TextFormat);
            if (Box.ListCrossing.Count > 0)
            {
                TextRenderer.DrawText(Canvas, "continues ▸", Font, new Rectangle(Bounds.X + 8, Bounds.Y + 44, TextWidth, 16), Color.Gold, TextFormat | TextFormatFlags.Right);
            }

            if (Box == ShownBox)
            {
                int PlayheadX = Bounds.X;
                if (Box.Stop == null)
                {
                    PlayheadX += (_Frame - Box.FirstFrame) * Bounds.Width / Math.Max(1, Box.GetLastFrame() - Box.FirstFrame + 1);
                }

                Canvas.FillRectangle(Brushes.White, PlayheadX, Bounds.Y - 5, 2, Bounds.Height + 10);
            }

            if (Box == _SelectedBox)
            {
                Pen SelectionPen = new Pen(Color.White, 2);
                Canvas.DrawRectangle(SelectionPen, Bounds.X + 1, Bounds.Y + 1, Bounds.Width - 2, Bounds.Height - 2);
                SelectionPen.Dispose();
            }
        }

        private int GetBoxIndexAt(Point Location)
        {
            for (int B = 0; B < ListBounds.Count; B++)
            {
                if (ListBounds[B].Contains(Location))
                {
                    return B;
                }
            }

            return -1;
        }

        private bool IsOnEnd(int BoxIndex, int X)
        {
            return ListBox[BoxIndex].Stop == null && X >= ListBounds[BoxIndex].Right - EdgeWidth;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int BoxIndex = GetBoxIndexAt(e.Location);
            if (BoxIndex < 0)
            {
                return;
            }

            SceneBox PressedBox = ListBox[BoxIndex];
            SelectedBox = PressedBox;
            BoxSelected(this, EventArgs.Empty);
            if (e.Button == MouseButtons.Left && IsOnEnd(BoxIndex, e.X))
            {
                StretchedBox = PressedBox;
                StretchStartX = e.X;
                StretchLength = PressedBox.Length;
                Capture = true;
                return;
            }

            ScrubBox(PressedBox, e.X);
            if (e.Button == MouseButtons.Left)
            {
                ScrubbedBox = PressedBox;
                Capture = true;
            }
            else if (e.Button == MouseButtons.Right)
            {
                MenuRequested(this, e);
            }
        }

        /// <summary>
        /// Shows the frame at that place of a box. The dialogue that ends a box has its own box.
        /// </summary>
        private void ScrubBox(SceneBox Box, int X)
        {
            int BoxFrame = Box.Start;
            int BoxIndex = ListBox.IndexOf(Box);
            if (Box.Stop == null && BoxIndex >= 0)
            {
                Rectangle Bounds = ListBounds[BoxIndex];
                int Part = (X - Bounds.X) * (Box.GetLastFrame() - Box.FirstFrame + 1) / Bounds.Width;
                BoxFrame = Math.Clamp(Box.FirstFrame + Part, Box.FirstFrame, Math.Max(Box.FirstFrame, Box.End - 1));
            }

            _Frame = BoxFrame;
            FrameChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (StretchedBox != null)
            {
                StretchLength = Math.Max(1, StretchedBox.Length + e.X - StretchStartX);
                PlaceBoxes();
                return;
            }

            if (ScrubbedBox != null)
            {
                ScrubBox(ScrubbedBox, e.X);
                return;
            }

            int BoxIndex = GetBoxIndexAt(e.Location);
            Cursor = Cursors.Default;
            string Tip = string.Empty;
            if (BoxIndex >= 0)
            {
                if (IsOnEnd(BoxIndex, e.X))
                {
                    Cursor = Cursors.SizeWE;
                }

                if (ListBox[BoxIndex].Stop != null)
                {
                    Tip = ListBox[BoxIndex].Detail;
                }
                else if (ListBox[BoxIndex].ListCrossing.Count > 0)
                {
                    Tip = "Not finished at the end of this box: " + string.Join(", ", ListBox[BoxIndex].ListCrossing);
                }
            }

            if (CrossingTip.GetToolTip(this) != Tip)
            {
                CrossingTip.SetToolTip(this, Tip);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            ScrubbedBox = null;
            if (StretchedBox != null)
            {
                bool Stretched = StretchLength != StretchedBox.Length;
                StretchedBox = null;
                PlaceBoxes();
                if (Stretched)
                {
                    BoxStretched(this, EventArgs.Empty);
                }
            }

            Capture = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                ScrubbedBox = null;
                if (StretchedBox != null)
                {
                    StretchedBox = null;
                    PlaceBoxes();
                }
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && GetBoxIndexAt(e.Location) >= 0)
            {
                BoxOpened(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                TitleFont.Dispose();
                CrossingTip.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
