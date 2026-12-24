using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the hand of the item menu points at (cur_waku0): dashes running round a cell of the bag (DrawMenuWakuRect), or a turning ring round a
    /// place of the character's panel (DrawWakuCircle).
    /// </summary>
    public class ItemMenuCursorFrame
    {
        public enum Shapes { None, Rectangle, Circle }

        private const float MoveRate = 3f;
        private const float DashStep = 0.2f;
        private const int DashWidth = 18;
        private const int DashHeight = 12;
        private const float RingStep = -MathHelper.Pi / 220f;
        private static readonly Rectangle DashSource = new Rectangle(16, 32, DashWidth, DashHeight);
        private static readonly Rectangle RingSource = new Rectangle(75, 75, 52, 52);

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;
        private Vector2 Position;
        private float DashShift;
        private float RingTurn;
        private Shapes Shape;
        private Point Size;

        public ItemMenuCursorFrame(BrightSky2Interface Interface, Texture2D Sheet)
        {
            this.Interface = Interface;
            this.Sheet = Sheet;
            Position = Vector2.Zero;
            DashShift = 0f;
            RingTurn = 0f;
            Shape = Shapes.None;
            Size = Point.Zero;
        }

        public void SetPosition(Vector2 NewPosition)
        {
            Position = NewPosition;
        }

        public void SetShape(Shapes NewShape, int Width, int Height)
        {
            Shape = NewShape;
            Size = new Point(Width, Height);
        }

        /// <summary>
        /// DrawMenuWakuStep, and the frame's way to Goal.
        /// </summary>
        public void Step(Vector2 Goal)
        {
            Position += (Goal - Position) / MoveRate;
            DashShift += DashStep;
            if (DashShift >= DashWidth)
            {
                DashShift -= DashWidth;
            }

            RingTurn += RingStep;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Sheet == null || Shape == Shapes.None)
            {
                return;
            }

            if (Shape == Shapes.Circle)
            {
                Interface.BeginMenu(g, true, Rectangle.Empty);
                Vector2 Center = new Vector2((int)Position.X + Size.X * 0.5f, (int)Position.Y + Size.Y * 0.5f);
                Interface.DrawTurned(g, Sheet, Center, Size.X, Size.Y, RingSource, RingTurn, Color.White);
                g.End();
                return;
            }

            Rectangle Outer = new Rectangle((int)Position.X, (int)Position.Y, Size.X + DashHeight, Size.Y + DashWidth);
            Interface.BeginMenu(g, true, Outer);
            int RowCount = 3 + Outer.Width / DashWidth;
            for (int D = 0; D < RowCount; ++D)
            {
                DrawDash(g, new Vector2(Outer.Right - 3 + DashWidth - DashShift - D * DashWidth, Outer.Top - 5), false);
                DrawDash(g, new Vector2(Outer.Left - DashWidth + DashShift + D * DashWidth, Outer.Bottom - 8), false);
            }

            int SideCount = 3 + Outer.Height / DashWidth;
            for (int D = 0; D < SideCount; ++D)
            {
                DrawDash(g, new Vector2(Outer.Left - 5, Outer.Top - 13 + DashShift + (D - 1) * DashWidth), true);
                DrawDash(g, new Vector2(Outer.Right - 8, Outer.Bottom - DashShift - D * DashWidth), true);
            }

            g.End();
        }

        /// <summary>
        /// A dash with its top left at Corner, standing for the sides.
        /// </summary>
        private void DrawDash(CustomSpriteBatch g, Vector2 Corner, bool IsStanding)
        {
            if (!IsStanding)
            {
                g.Draw(Sheet, Corner, DashSource, Color.White);
                return;
            }

            g.Draw(Sheet, new Vector2(Corner.X + DashHeight, Corner.Y), DashSource, Color.White, MathHelper.PiOver2, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        }
    }
}
