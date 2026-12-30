using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // The length of an animation from left to right, with the moments of a gesture on it. The mouse drags the moments, or shows the animation where it is pressed.
    public sealed class GestureTimeline : Control
    {
        private enum Moments { None, Shown, Start, Contact, End }

        private const int SideMargin = 14;
        private const int BarTop = 20;
        private const int BarHeight = 26;
        // How near a moment the mouse takes hold of it, in pixels.
        private const int GripWidth = 6;

        private static readonly Color WindupColor = Color.FromArgb(255, 214, 150);
        private static readonly Color FollowColor = Color.FromArgb(170, 200, 240);

        public event EventHandler SecondsPicked;
        public event EventHandler MomentMoved;

        private Moments DraggedMoment;
        private float _Length;
        private float _ShownSeconds;
        private float _StartSeconds;
        private float _ContactSeconds;
        private float _EndSeconds;

        public float ShownSeconds
        {
            get
            {
                return _ShownSeconds;
            }
        }

        public float StartSeconds
        {
            get
            {
                return _StartSeconds;
            }
        }

        public float ContactSeconds
        {
            get
            {
                return _ContactSeconds;
            }
        }

        // 0 when the animation plays to its end.
        public float EndSeconds
        {
            get
            {
                return _EndSeconds;
            }
        }

        public GestureTimeline()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public void ShowMoments(float Length, float StartSeconds, float ContactSeconds, float EndSeconds)
        {
            _Length = Length;
            _StartSeconds = StartSeconds;
            _ContactSeconds = ContactSeconds;
            _EndSeconds = EndSeconds;
            Invalidate();
        }

        public void ShowSeconds(float ShownSeconds)
        {
            _ShownSeconds = ShownSeconds;
            Invalidate();
        }

        public float GetShownEnd()
        {
            if (_EndSeconds > 0f)
            {
                return Math.Min(_EndSeconds, _Length);
            }

            return _Length;
        }

        private int GetX(float Seconds)
        {
            return SideMargin + Convert.ToInt32(Math.Min(Seconds, _Length) / _Length * (ClientSize.Width - SideMargin * 2));
        }

        // The hundredth of a second under the mouse.
        private float GetSeconds(int X)
        {
            float Share = Math.Clamp((X - SideMargin) / (float)Math.Max(1, ClientSize.Width - SideMargin * 2), 0f, 1f);
            return MathF.Round(Share * _Length, 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Rectangle Bar = new Rectangle(SideMargin, BarTop, ClientSize.Width - SideMargin * 2, BarHeight);
            g.FillRectangle(Brushes.White, Bar);
            if (_Length > 0f)
            {
                FillSpan(g, WindupColor, _StartSeconds, _ContactSeconds);
                FillSpan(g, FollowColor, _ContactSeconds, GetShownEnd());
                DrawTicks(g);
            }

            g.DrawRectangle(Pens.Black, Bar);
            if (_Length > 0f)
            {
                DrawMoment(g, "Start", _StartSeconds, Pens.DarkGreen, Brushes.DarkGreen);
                DrawMoment(g, "End", GetShownEnd(), Pens.Navy, Brushes.Navy);
                DrawMoment(g, "Contact", _ContactSeconds, Pens.Firebrick, Brushes.Firebrick);
                using Pen ShownPen = new Pen(Color.Black, 2f);
                g.DrawLine(ShownPen, GetX(_ShownSeconds), BarTop - 2, GetX(_ShownSeconds), BarTop + BarHeight + 2);
            }
        }

        private void FillSpan(Graphics g, Color SpanColor, float FirstSeconds, float LastSeconds)
        {
            int First = GetX(FirstSeconds);
            int Last = GetX(LastSeconds);
            if (Last > First)
            {
                using SolidBrush SpanBrush = new SolidBrush(SpanColor);
                g.FillRectangle(SpanBrush, First, BarTop, Last - First, BarHeight);
            }
        }

        // A tick every tenth of a second, a long one with its time every half second.
        private void DrawTicks(Graphics g)
        {
            for (int T = 0; T * .1f <= _Length + .001f; T++)
            {
                int X = GetX(T * .1f);
                int TickHeight = 4;
                if (T % 5 == 0)
                {
                    TickHeight = 9;
                    DrawText(g, (T * .1f).ToString("0.0"), Brushes.DimGray, X, BarTop + BarHeight + 3);
                }

                g.DrawLine(Pens.Gray, X, BarTop + BarHeight - TickHeight, X, BarTop + BarHeight);
            }
        }

        private void DrawMoment(Graphics g, string Name, float Seconds, Pen MomentPen, Brush MomentBrush)
        {
            int X = GetX(Seconds);
            g.DrawLine(MomentPen, X, BarTop - 4, X, BarTop + BarHeight);
            g.FillPolygon(MomentBrush, new Point[] { new Point(X - 5, BarTop - 5), new Point(X + 5, BarTop - 5), new Point(X, BarTop + 3) });
            DrawText(g, Name, MomentBrush, X, 0);
        }

        private void DrawText(Graphics g, string Text, Brush TextBrush, int CenterX, int Top)
        {
            float Width = g.MeasureString(Text, Font).Width;
            float Left = Math.Clamp(CenterX - Width * .5f, 0f, Math.Max(0f, ClientSize.Width - Width));
            g.DrawString(Text, Font, TextBrush, Left, Top);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_Length > 0f)
            {
                DraggedMoment = GetMomentAt(e.X, e.Y);
                Drag(e.X);
            }
        }

        // The moments are held by what stands over the bar. The bar itself shows the animation there.
        private Moments GetMomentAt(int X, int Y)
        {
            if (Y > BarTop + 3)
            {
                return Moments.Shown;
            }

            if (Math.Abs(X - GetX(_ContactSeconds)) <= GripWidth)
            {
                return Moments.Contact;
            }

            if (Math.Abs(X - GetX(_StartSeconds)) <= GripWidth)
            {
                return Moments.Start;
            }

            if (Math.Abs(X - GetX(GetShownEnd())) <= GripWidth)
            {
                return Moments.End;
            }

            return Moments.Shown;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button == MouseButtons.None && _Length > 0f)
            {
                Cursor = Cursors.Default;
                if (GetMomentAt(e.X, e.Y) != Moments.Shown)
                {
                    Cursor = Cursors.SizeWE;
                }
            }
            else
            {
                Drag(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            DraggedMoment = Moments.None;
        }

        private void Drag(int X)
        {
            if (DraggedMoment != Moments.None)
            {
                // The body shows the moment that moves.
                ShowSeconds(GetSeconds(X));
                Mark(DraggedMoment);
                SecondsPicked(this, EventArgs.Empty);
            }
        }

        // The moments stay in order: the one that moves pushes the others.
        private void Mark(Moments MarkedMoment)
        {
            switch (MarkedMoment)
            {
                case Moments.Start:
                    _StartSeconds = _ShownSeconds;
                    _ContactSeconds = Math.Max(_ContactSeconds, _StartSeconds);
                    PushEnd();
                    break;

                case Moments.Contact:
                    _ContactSeconds = _ShownSeconds;
                    _StartSeconds = Math.Min(_StartSeconds, _ContactSeconds);
                    PushEnd();
                    break;

                case Moments.End:
                    _EndSeconds = _ShownSeconds;
                    if (_EndSeconds >= _Length - .005f)
                    {
                        _EndSeconds = 0f;
                    }

                    _ContactSeconds = Math.Min(_ContactSeconds, GetShownEnd());
                    _StartSeconds = Math.Min(_StartSeconds, _ContactSeconds);
                    break;

                default:
                    return;
            }

            MomentMoved(this, EventArgs.Empty);
        }

        private void PushEnd()
        {
            if (_EndSeconds > 0f)
            {
                _EndSeconds = Math.Max(_EndSeconds, _ContactSeconds);
            }
        }

        public void MarkStart()
        {
            Mark(Moments.Start);
        }

        public void MarkContact()
        {
            Mark(Moments.Contact);
        }

        public void MarkEnd()
        {
            Mark(Moments.End);
        }
    }
}
