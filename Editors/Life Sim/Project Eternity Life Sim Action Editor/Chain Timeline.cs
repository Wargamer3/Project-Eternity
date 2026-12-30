using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // The blows of a chain from left to right, each as long as it takes in a fight. The mouse shows the chain where it is pressed, and chooses the blow there.
    public sealed class ChainTimeline : Control
    {
        private const int SideMargin = 14;
        private const int BarTop = 18;
        private const int BarHeight = 34;
        // Gestures without any moment written yet have no length.
        private const double ShortestSeconds = .01d;

        private static readonly Color WindupColor = Color.FromArgb(255, 214, 150);
        private static readonly Color RecoveryColor = Color.FromArgb(170, 200, 240);

        public event EventHandler SecondsPicked;

        private ChainSchedule Schedule;
        private double _ShownSeconds;
        private int SelectedIndex;

        public double ShownSeconds
        {
            get
            {
                return _ShownSeconds;
            }
        }

        public ChainTimeline()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Schedule = new ChainSchedule();
        }

        public void ShowSchedule(ChainSchedule Schedule)
        {
            this.Schedule = Schedule;
            Invalidate();
        }

        public void ShowSeconds(double ShownSeconds)
        {
            _ShownSeconds = ShownSeconds;
            Invalidate();
        }

        public void SelectBlow(int SelectedIndex)
        {
            this.SelectedIndex = SelectedIndex;
            Invalidate();
        }

        private int GetX(double Seconds)
        {
            return SideMargin + Convert.ToInt32(Math.Min(1d, Seconds / Math.Max(ShortestSeconds, Schedule.GetLength())) * (ClientSize.Width - SideMargin * 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Rectangle Bar = new Rectangle(SideMargin, BarTop, ClientSize.Width - SideMargin * 2, BarHeight);
            g.FillRectangle(Brushes.White, Bar);
            for (int B = 0; B < Schedule.ListBlow.Count; B++)
            {
                DrawBlow(g, Schedule.ListBlow[B], B == SelectedIndex);
            }

            g.DrawRectangle(Pens.Black, Bar);
            if (Schedule.ListBlow.Count > 0)
            {
                DrawTicks(g);
                using Pen ShownPen = new Pen(Color.Black, 2f);
                g.DrawLine(ShownPen, GetX(_ShownSeconds), BarTop - 3, GetX(_ShownSeconds), BarTop + BarHeight + 3);
            }
        }

        private void DrawBlow(Graphics g, ScheduledBlow DrawnBlow, bool IsSelected)
        {
            int First = GetX(DrawnBlow.FirstSecond);
            int Contact = GetX(DrawnBlow.ContactSecond);
            int Last = GetX(DrawnBlow.LastSecond);
            using SolidBrush WindupBrush = new SolidBrush(WindupColor);
            using SolidBrush RecoveryBrush = new SolidBrush(RecoveryColor);
            g.FillRectangle(WindupBrush, First, BarTop, Contact - First, BarHeight);
            g.FillRectangle(RecoveryBrush, Contact, BarTop, Last - Contact, BarHeight);
            g.DrawLine(Pens.Firebrick, Contact, BarTop - 4, Contact, BarTop + BarHeight);
            g.FillPolygon(Brushes.Firebrick, new Point[] { new Point(Contact - 5, BarTop - 5), new Point(Contact + 5, BarTop - 5), new Point(Contact, BarTop + 3) });
            g.DrawLine(Pens.Black, Last, BarTop, Last, BarTop + BarHeight);
            RectangleF NamePlace = new RectangleF(First + 3, BarTop + 10, Math.Max(1, Last - First - 5), Font.Height);
            using StringFormat NameFormat = new StringFormat(StringFormatFlags.NoWrap);
            NameFormat.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(DrawnBlow.Blow.GestureName, Font, Brushes.Black, NamePlace, NameFormat);
            if (IsSelected)
            {
                using Pen SelectionPen = new Pen(Color.RoyalBlue, 3f);
                g.DrawRectangle(SelectionPen, First + 1, BarTop + 1, Math.Max(1, Last - First - 2), BarHeight - 2);
            }
        }

        // The second at which each blow lands, over its mark, and the length of the chain at its end.
        private void DrawTicks(Graphics g)
        {
            foreach (ScheduledBlow MarkedBlow in Schedule.ListBlow)
            {
                DrawText(g, MarkedBlow.ContactSecond, Brushes.Firebrick, 0);
            }

            DrawText(g, Schedule.GetLength(), Brushes.DimGray, BarTop + BarHeight + 2);
        }

        private void DrawText(Graphics g, double Seconds, Brush TextBrush, int Top)
        {
            string Text = Seconds.ToString("0.00");
            float Width = g.MeasureString(Text, Font).Width;
            g.DrawString(Text, Font, TextBrush, Math.Clamp(GetX(Seconds) - Width * .5f, 0f, Math.Max(0f, ClientSize.Width - Width)), Top);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Pick(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Pick(e);
        }

        private void Pick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.None && Schedule.ListBlow.Count > 0)
            {
                double Share = Math.Clamp((e.X - SideMargin) / (double)Math.Max(1, ClientSize.Width - SideMargin * 2), 0d, 1d);
                ShowSeconds(Share * Schedule.GetLength());
                SecondsPicked(this, EventArgs.Empty);
            }
        }
    }
}
