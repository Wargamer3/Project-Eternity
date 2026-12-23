using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Draws the tree of answers and lights the path the scene is shown through.
    /// </summary>
    public sealed class SceneChoiceView : Control
    {
        private static readonly Color ConditionColor = Color.FromArgb(235, 190, 70);
        private readonly SceneChoiceTree Tree;
        private readonly Font TitleFont;
        private SceneDialogue SelectedQuestion;
        private SceneAnswer _SelectedAnswer;

        public event EventHandler SelectionChanged;
        public event EventHandler SelectionOpened;

        public SceneAnswer SelectedAnswer
        {
            get
            {
                return _SelectedAnswer;
            }
        }

        public SceneChoiceView(SceneShownPath ShownPath)
        {
            Tree = new SceneChoiceTree(ShownPath);
            TitleFont = new Font(Font, FontStyle.Bold);
            DoubleBuffered = true;
            ForeColor = Color.White;
            BackColor = Color.FromArgb(25, 33, 39);
        }

        public void ShowScene(CinematicScene Scene)
        {
            Tree.Read(Scene);
            Size = Tree.GetSize();
            Invalidate();
        }

        private bool IsSelected(SceneChoiceBox Box)
        {
            if (Box.Question != null)
            {
                return Box.Question == SelectedQuestion;
            }

            return Box.Answer != null && Box.Answer == _SelectedAnswer;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            DrawLinks(e.Graphics, false, Color.FromArgb(91, 106, 116));
            DrawLinks(e.Graphics, true, Color.White);
            e.Graphics.SmoothingMode = SmoothingMode.None;
            foreach (SceneChoiceBox Box in Tree.ListBox)
            {
                DrawBox(e.Graphics, Box);
            }
        }

        private void DrawLinks(Graphics Canvas, bool OnPath, Color LinkColor)
        {
            Pen LinkPen = new Pen(LinkColor, 2);
            foreach (SceneChoiceBox Box in Tree.ListBox)
            {
                foreach (SceneChoiceBox NextBox in Box.ListNextBox)
                {
                    if (Tree.IsOnPath(Box, NextBox) != OnPath)
                    {
                        continue;
                    }

                    // The link turns just before the box it leads to, so the lines of a long one don't cross other boxes sideways.
                    Point Start = new Point(Box.Bounds.Right, Box.Bounds.Y + Box.Bounds.Height / 2);
                    Point End = new Point(NextBox.Bounds.X, NextBox.Bounds.Y + NextBox.Bounds.Height / 2);
                    int TurnX = End.X - 18;
                    int RowY = Start.Y;
                    if (Box.Question != null && NextBox.Answer == null)
                    {
                        // The scene goes on without an answer: the link leaves the question by the bottom and passes under the answers.
                        RowY = Box.PassY;
                        Start = new Point(Box.Bounds.X + 18, Box.Bounds.Bottom);
                    }

                    Canvas.DrawLines(LinkPen, new Point[] { Start, new Point(Start.X, RowY), new Point(TurnX, RowY), new Point(TurnX, End.Y), End });
                }
            }

            LinkPen.Dispose();
        }

        private void DrawBox(Graphics Canvas, SceneChoiceBox Box)
        {
            const TextFormatFlags TextFormat = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Color BoxColor = Box.Color;
            Color TextColor = ForeColor;
            Color BandColor = ConditionColor;
            if (Tree.IsClosed(Box))
            {
                BoxColor = Darken(BoxColor);
                TextColor = Color.LightSlateGray;
                BandColor = Darken(BandColor);
            }

            SolidBrush BoxBrush = new SolidBrush(BoxColor);
            Canvas.FillRectangle(BoxBrush, Box.Bounds);
            BoxBrush.Dispose();
            int TextWidth = Box.Bounds.Width - 14;
            int TextY = Box.Bounds.Y;
            if (Box.Condition.Length > 0)
            {
                SolidBrush BandBrush = new SolidBrush(BandColor);
                Canvas.FillRectangle(BandBrush, Box.Bounds.X, Box.Bounds.Y, Box.Bounds.Width, SceneChoiceTree.ConditionHeight);
                BandBrush.Dispose();
                TextRenderer.DrawText(Canvas, Box.Condition, Font, new Rectangle(Box.Bounds.X + 7, TextY + 1, TextWidth, SceneChoiceTree.ConditionHeight), Color.Black, TextFormat);
                TextY += SceneChoiceTree.ConditionHeight;
            }

            TextRenderer.DrawText(Canvas, Box.Title, TitleFont, new Rectangle(Box.Bounds.X + 7, TextY + 5, TextWidth, 18), TextColor, TextFormat);
            TextRenderer.DrawText(Canvas, Box.Detail, Font, new Rectangle(Box.Bounds.X + 7, TextY + 23, TextWidth, 16), TextColor, TextFormat);
            if (Box.Answer != null && _SelectedAnswer != null && SceneShownPath.AreLinked(Box.Answer, _SelectedAnswer))
            {
                Pen LinkedPen = new Pen(ConditionColor, 2);
                Canvas.DrawRectangle(LinkedPen, Box.Bounds.X - 3, Box.Bounds.Y - 3, Box.Bounds.Width + 6, Box.Bounds.Height + 6);
                LinkedPen.Dispose();
            }

            if (IsSelected(Box))
            {
                Pen SelectionPen = new Pen(Color.White, 2);
                Canvas.DrawRectangle(SelectionPen, Box.Bounds.X + 1, Box.Bounds.Y + 1, Box.Bounds.Width - 2, Box.Bounds.Height - 2);
                SelectionPen.Dispose();
            }
        }

        /// <summary>
        /// The colour of a box the shown path can't go through.
        /// </summary>
        private Color Darken(Color BoxColor)
        {
            return Color.FromArgb((BoxColor.R + BackColor.R * 2) / 3, (BoxColor.G + BackColor.G * 2) / 3, (BoxColor.B + BackColor.B * 2) / 3);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            SceneChoiceBox PressedBox = Tree.GetBoxAt(e.Location);
            if (PressedBox == null || (PressedBox.Question == null && PressedBox.Answer == null))
            {
                return;
            }

            SelectedQuestion = PressedBox.Question;
            _SelectedAnswer = PressedBox.Answer;
            Invalidate();
            SelectionChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            SceneChoiceBox PressedBox = Tree.GetBoxAt(e.Location);
            if (PressedBox != null && PressedBox.Answer != null && e.Button == MouseButtons.Left)
            {
                SelectionOpened(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                TitleFont.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
