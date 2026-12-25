using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using Vector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A ball under the two lights of a cue, seen as the scene is: where a handle is on the ball, its light strikes it in full. In the ring around the ball, the light comes from behind,
    /// the farther out the more so. The mouse moves the handles.
    /// </summary>
    public sealed class SceneLightBall : Control
    {
        public const int LightCount = 2;
        private const int BallRadius = 54;
        private const int RingWidth = 24;
        private const int HandleRadius = 9;
        // The grey of the ball, for a light above 1 to still show.
        private const float BallShade = 0.8f;
        // A light of the scene player lights a surface that faces it with this share of its color.
        private const float FacingShare = 0.70710678f;

        // Where each light comes from, seen from the camera: X to the right, Y up, Z toward the viewer.
        private readonly Vector3[] ArrayDirection;
        private readonly Vector3[] ArrayColor;
        private readonly Bitmap BallPicture;
        private Vector3 Ambient;
        private int HeldLight;

        // Whether the mouse holds a handle.
        public bool Holding { get; private set; }
        public int SelectedLight { get; private set; }
        public event EventHandler LightMoved;
        public event EventHandler LightPlaced;

        public SceneLightBall()
        {
            ArrayDirection = new Vector3[] { Vector3.Backward, Vector3.Backward };
            ArrayColor = new Vector3[LightCount];
            BallPicture = new Bitmap(BallRadius * 2, BallRadius * 2, PixelFormat.Format32bppArgb);
            Size = new Size((BallRadius + RingWidth + 2) * 2, (BallRadius + RingWidth + 2) * 2);
            DoubleBuffered = true;
            HeldLight = -1;
        }

        public Vector3 GetDirection(int LightIndex)
        {
            return ArrayDirection[LightIndex];
        }

        public void ShowLights(Vector3 Ambient, Vector3[] ArrayShownDirection, Vector3[] ArrayShownColor)
        {
            this.Ambient = Ambient;
            Array.Copy(ArrayShownDirection, ArrayDirection, LightCount);
            Array.Copy(ArrayShownColor, ArrayColor, LightCount);
            DrawBall();
            Invalidate();
        }

        /// <summary>
        /// Where the handle of a light is, from the middle of the ball.
        /// </summary>
        public static Vector2 GetHandlePoint(Vector3 Direction)
        {
            Vector2 Side = new Vector2(Direction.X, -Direction.Y);
            float SideLength = Side.Length();
            if (SideLength < 0.0001f)
            {
                if (Direction.Z >= 0)
                {
                    return Vector2.Zero;
                }

                return new Vector2(0, -(BallRadius + RingWidth));
            }

            Side /= SideLength;
            if (Direction.Z >= 0)
            {
                return Side * SideLength * BallRadius;
            }

            float BehindShare = MathF.Atan2(-Direction.Z, SideLength) / (MathF.PI / 2);
            return Side * (BallRadius + BehindShare * RingWidth);
        }

        /// <summary>
        /// Where the light of a handle comes from. A point past the ring counts as its outer edge.
        /// </summary>
        public static Vector3 GetHandleDirection(Vector2 HandlePoint)
        {
            float Reach = HandlePoint.Length();
            if (Reach <= BallRadius)
            {
                Vector2 Facing = HandlePoint / BallRadius;
                return new Vector3(Facing.X, -Facing.Y, MathF.Sqrt(MathF.Max(0, 1 - Facing.LengthSquared())));
            }

            float BehindAngle = MathF.Min(1, (Reach - BallRadius) / RingWidth) * MathF.PI / 2;
            Vector2 Side = HandlePoint / Reach * MathF.Cos(BehindAngle);
            return new Vector3(Side.X, -Side.Y, -MathF.Sin(BehindAngle));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            // The handle under the mouse, or else the one moved last comes to it.
            Vector2 MousePoint = GetBallPoint(e.Location);
            HeldLight = SelectedLight;
            float ClosestDistance = HandleRadius + 3;
            for (int L = 0; L < LightCount; L++)
            {
                float HandleDistance = Vector2.Distance(MousePoint, GetHandlePoint(ArrayDirection[L]));
                if (HandleDistance < ClosestDistance)
                {
                    ClosestDistance = HandleDistance;
                    HeldLight = L;
                    Holding = true;
                }
            }

            SelectedLight = HeldLight;
            if (!Holding)
            {
                Holding = true;
                MoveHeldLight(e.Location);
            }

            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Holding)
            {
                MoveHeldLight(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            EndHold();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            EndHold();
        }

        private void EndHold()
        {
            if (Holding)
            {
                Holding = false;
                LightPlaced(this, EventArgs.Empty);
            }
        }

        private void MoveHeldLight(Point MouseLocation)
        {
            ArrayDirection[HeldLight] = GetHandleDirection(GetBallPoint(MouseLocation));
            DrawBall();
            Invalidate();
            LightMoved(this, EventArgs.Empty);
        }

        private Vector2 GetBallPoint(Point Location)
        {
            return new Vector2(Location.X - Width / 2, Location.Y - Height / 2);
        }

        private void DrawBall()
        {
            int Side = BallPicture.Width;
            int[] ArrayPixel = new int[Side * Side];
            for (int Y = 0; Y < Side; Y++)
            {
                for (int X = 0; X < Side; X++)
                {
                    Vector2 BallPoint = new Vector2(X + 0.5f - BallRadius, Y + 0.5f - BallRadius);
                    if (BallPoint.Length() < BallRadius)
                    {
                        ArrayPixel[Y * Side + X] = GetLitColor(GetHandleDirection(BallPoint)).ToArgb();
                    }
                }
            }

            BitmapData PictureData = BallPicture.LockBits(new Rectangle(0, 0, Side, Side), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(ArrayPixel, 0, PictureData.Scan0, ArrayPixel.Length);
            BallPicture.UnlockBits(PictureData);
        }

        private Color GetLitColor(Vector3 Normal)
        {
            Vector3 Light = Ambient;
            for (int L = 0; L < LightCount; L++)
            {
                Light += ArrayColor[L] * MathF.Max(0, Vector3.Dot(Normal, ArrayDirection[L])) * FacingShare;
            }

            return SceneLightColor.GetScreenColor(Light * BallShade);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics Canvas = e.Graphics;
            Canvas.SmoothingMode = SmoothingMode.AntiAlias;
            Point Middle = new Point(Width / 2, Height / 2);
            int OuterRadius = BallRadius + RingWidth;
            using SolidBrush RingBrush = new SolidBrush(Color.FromArgb(52, 56, 62));
            Canvas.FillEllipse(RingBrush, Middle.X - OuterRadius, Middle.Y - OuterRadius, OuterRadius * 2, OuterRadius * 2);
            Canvas.DrawImage(BallPicture, Middle.X - BallRadius, Middle.Y - BallRadius, BallRadius * 2, BallRadius * 2);
            using Pen EdgePen = new Pen(Color.FromArgb(120, 126, 134));
            Canvas.DrawEllipse(EdgePen, Middle.X - BallRadius, Middle.Y - BallRadius, BallRadius * 2, BallRadius * 2);
            using StringFormat Centered = new StringFormat();
            Centered.Alignment = StringAlignment.Center;
            Centered.LineAlignment = StringAlignment.Center;
            using Font NumberFont = new Font(Font.FontFamily, 8.25f, FontStyle.Bold);
            for (int L = LightCount - 1; L >= 0; L--)
            {
                Vector2 HandlePoint = GetHandlePoint(ArrayDirection[L]);
                RectangleF HandleBounds = new RectangleF(Middle.X + HandlePoint.X - HandleRadius, Middle.Y + HandlePoint.Y - HandleRadius, HandleRadius * 2, HandleRadius * 2);
                using SolidBrush HandleBrush = new SolidBrush(SceneLightColor.GetScreenColor(SceneLightColor.GetHue(ArrayColor[L])));
                Canvas.FillEllipse(HandleBrush, HandleBounds);
                Pen OutlinePen = Pens.Black;
                if (L == SelectedLight)
                {
                    OutlinePen = Pens.Red;
                }

                Canvas.DrawEllipse(OutlinePen, HandleBounds);
                Canvas.DrawString(Convert.ToString(L + 1), NumberFont, Brushes.Black, HandleBounds, Centered);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                BallPicture.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
