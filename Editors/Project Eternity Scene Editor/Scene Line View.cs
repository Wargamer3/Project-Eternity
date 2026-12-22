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
    }
}
