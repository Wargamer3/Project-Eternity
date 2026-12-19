using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WorldMoveHandles
    {
        readonly Vector3[] ArrayAxis;
        readonly Color[] ArrayColor;
        readonly Vector2[] ArrayPixel;
        readonly string[] ArrayLabel;
        Vector2 Origin;
        float Length;
        bool Visible;
        int Active = -1;
        Vector2 Start;

        internal WorldMoveHandles()
        {
            ArrayAxis = new Vector3[] { Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY };
            ArrayColor = new Color[] { new Color(255, 134, 112), new Color(125, 187, 255), new Color(130, 232, 158) };
            ArrayLabel = new string[] { "X", "Z", "Y" };
            ArrayPixel = new Vector2[ArrayAxis.Length];
        }

        internal void Project(Viewport Pane, Rectangle View, Vector3 Pivot, Matrix Lens, Matrix Camera)
        {
            Vector3 At = Pane.Project(Pivot, Lens, Camera, Matrix.Identity);
            Origin = new Vector2(At.X, At.Y);
            Visible = At.Z > 0f && At.Z < 1f && View.Contains(Origin);
            // A constant screen length makes the handles usable at either room or village scale.
            Length = Math.Max(1f, -Vector3.Transform(Pivot, Camera).Z * 95f / (Pane.Height * Lens.M22));
            for (int A = 0; A < ArrayAxis.Length; A++)
            {
                Vector3 End = Pane.Project(Pivot + ArrayAxis[A] * Length, Lens, Camera, Matrix.Identity);
                ArrayPixel[A] = new Vector2(End.X, End.Y) - Origin;
            }
        }

        internal bool Grab(Point Pointer)
        {
            Active = -1;
            if (!Visible)
            {
                return false;
            }
            Start = Pointer.ToVector2();
            float Best = 36f;
            for (int A = 0; A < ArrayPixel.Length; A++)
            {
                Vector2 Axis = ArrayPixel[A];
                float Span = Axis.LengthSquared();
                if (Span < 64f)
                {
                    continue;
                }
                float Along = Math.Clamp(Vector2.Dot(Start - Origin, Axis) / Span, .24f, 1f);
                float Distance = Vector2.DistanceSquared(Start, Origin + Along * Axis);
                if (Distance < Best)
                {
                    Active = A;
                    Best = Distance;
                }
            }
            return Active >= 0;
        }

        internal Vector3 Offset(Point Pointer, bool Grid, float GridSpacing)
        {
            Vector2 Axis = ArrayPixel[Active];
            float Distance = Vector2.Dot(Pointer.ToVector2() - Start, Axis) * Length / Axis.LengthSquared();
            if (Grid)
            {
                Distance = BuildFloor.SnapToStep(Distance, GridSpacing);
            }
            Vector3 World = ArrayAxis[Active] * Distance;
            return new Vector3(World.X, World.Z, World.Y);
        }

        internal void Draw(CustomSpriteBatch Batch, Rectangle View, Vector3 Preview, Viewport Pane, Matrix Lens, Matrix Camera)
        {
            if (!Visible)
            {
                return;
            }
            Vector3 Projected = Pane.Project(Preview, Lens, Camera, Matrix.Identity);
            Vector2 At = new Vector2(Projected.X, Projected.Y);
            for (int A = 0; A < ArrayPixel.Length; A++)
            {
                Vector2 Delta = ArrayPixel[A];
                Vector2 End = At + Delta;
                if (!View.Contains(End) || !View.Contains(At))
                {
                    continue;
                }
                Color Ink = ArrayColor[A];
                float Angle = MathF.Atan2(Delta.Y, Delta.X);
                Batch.Draw(GameScreen.sprPixel, At, null, Color.Black, Angle, Vector2.Zero, new Vector2(Delta.Length(), 4f), SpriteEffects.None, 0f);
                Batch.Draw(GameScreen.sprPixel, At, null, Ink, Angle, Vector2.Zero, new Vector2(Delta.Length(), 2f), SpriteEffects.None, 0f);
                int X = Convert.ToInt32(End.X);
                int Y = Convert.ToInt32(End.Y);
                WorldEditorUI.Fill(Batch, new Rectangle(X - 3, Y - 3, 7, 7), Ink);
                WorldEditorUI.Label(Batch, ArrayLabel[A], X + 5, Y - 9, 20, Ink);
            }
        }
    }
}
