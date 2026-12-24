using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Lines of the scene's space as the preview shows them.
    /// </summary>
    public sealed class SceneLineView
    {
        private const float NearDistance = 0.02f;
        // How thick a body is around its bones, for its height, and never less than these pixels.
        private const float BodyThickness = 0.07f;
        private const float ThinnestBody = 6;
        private readonly Viewport Canvas;
        private readonly Matrix View;
        private readonly Matrix Projection;
        // The two ends of each visible line, one after the other, in pixels of the canvas.
        public readonly List<Vector2> ListLinePoint;

        public SceneLineView(Rectangle Canvas, Matrix View, Matrix Projection)
        {
            this.Canvas = new Viewport(Canvas);
            this.View = View;
            this.Projection = Projection;
            ListLinePoint = new List<Vector2>();
        }

        /// <summary>
        /// Adds the part of a line in front of the camera.
        /// </summary>
        public void AddLine(Vector3 Start, Vector3 End)
        {
            float StartDepth = -Vector3.Transform(Start, View).Z;
            float EndDepth = -Vector3.Transform(End, View).Z;
            if (StartDepth < NearDistance && EndDepth < NearDistance)
            {
                return;
            }

            if (StartDepth < NearDistance)
            {
                Start = Vector3.Lerp(Start, End, (NearDistance - StartDepth) / (EndDepth - StartDepth));
            }
            else if (EndDepth < NearDistance)
            {
                End = Vector3.Lerp(End, Start, (NearDistance - EndDepth) / (StartDepth - EndDepth));
            }

            Vector3 ScreenStart = Canvas.Project(Start, Projection, View, Matrix.Identity);
            Vector3 ScreenEnd = Canvas.Project(End, Projection, View, Matrix.Identity);
            ListLinePoint.Add(new Vector2(ScreenStart.X, ScreenStart.Y));
            ListLinePoint.Add(new Vector2(ScreenEnd.X, ScreenEnd.Y));
        }

        /// <summary>
        /// How far a point is from the body whose bones are these lines: 0 on a bone and 1 where the body ends.
        /// </summary>
        public float GetBodyDistance(Vector2 CanvasPoint)
        {
            float Top = float.MaxValue;
            float Bottom = float.MinValue;
            float BoneDistance = float.MaxValue;
            for (int P = 0; P < ListLinePoint.Count; P += 2)
            {
                Vector2 Start = ListLinePoint[P];
                Vector2 End = ListLinePoint[P + 1];
                Top = Math.Min(Top, Math.Min(Start.Y, End.Y));
                Bottom = Math.Max(Bottom, Math.Max(Start.Y, End.Y));
                BoneDistance = Math.Min(BoneDistance, GetLineDistance(CanvasPoint, Start, End));
            }

            return BoneDistance / Math.Max(ThinnestBody, (Bottom - Top) * BodyThickness);
        }

        private static float GetLineDistance(Vector2 CanvasPoint, Vector2 Start, Vector2 End)
        {
            Vector2 Line = End - Start;
            float PointShare = 0;
            if (Line.LengthSquared() > 0)
            {
                PointShare = Math.Clamp(Vector2.Dot(CanvasPoint - Start, Line) / Line.LengthSquared(), 0, 1);
            }

            return Vector2.Distance(CanvasPoint, Start + Line * PointShare);
        }
    }
}
