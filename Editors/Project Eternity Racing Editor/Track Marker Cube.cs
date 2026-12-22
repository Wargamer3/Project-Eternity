using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// The cube a track marker is drawn as, from -1 to 1 on each axis like the box the viewport picks it with. Each pair of opposite faces is
    /// shaded apart so the cube reads without lighting.
    /// </summary>
    public static class TrackMarkerCube
    {
        /// <summary>
        /// How far the arrow's tip is from the cube's center, for a cube of half size 1.
        /// </summary>
        private const float ArrowLength = 2.5f;
        private const float ArrowHalfWidth = 0.35f;
        private const float ArrowHeight = 0.7f;

        public static VertexPositionColor[] CreateVertices(Color MarkerColor)
        {
            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>();
            AddFace(ListVertex, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, MarkerColor);
            AddFace(ListVertex, -Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, MarkerColor);
            AddFace(ListVertex, Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX, Color.Lerp(MarkerColor, Color.Black, 0.2f));
            AddFace(ListVertex, -Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX, Color.Lerp(MarkerColor, Color.Black, 0.2f));
            AddFace(ListVertex, Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, Color.Lerp(MarkerColor, Color.Black, 0.4f));
            AddFace(ListVertex, -Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, Color.Lerp(MarkerColor, Color.Black, 0.4f));

            return ListVertex.ToArray();
        }

        /// <summary>
        /// The cube with an arrow out of its front face, -Z. The arrow's tip is level with the object's top, which is -Y as the world's up is.
        /// </summary>
        public static VertexPositionColor[] CreateOrientedVertices(Color MarkerColor)
        {
            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>(CreateVertices(MarkerColor));
            Vector3 Tip = new Vector3(0f, -1f, -ArrowLength);
            Vector3 TopLeft = new Vector3(-ArrowHalfWidth, -1f, -1f);
            Vector3 TopRight = new Vector3(ArrowHalfWidth, -1f, -1f);
            Vector3 BottomLeft = new Vector3(-ArrowHalfWidth, -1f + ArrowHeight, -1f);
            Vector3 BottomRight = new Vector3(ArrowHalfWidth, -1f + ArrowHeight, -1f);
            AddTriangle(ListVertex, TopLeft, TopRight, Tip, Color.Lerp(MarkerColor, Color.White, 0.5f));
            AddTriangle(ListVertex, TopLeft, BottomLeft, Tip, Color.Lerp(MarkerColor, Color.Black, 0.3f));
            AddTriangle(ListVertex, TopRight, BottomRight, Tip, Color.Lerp(MarkerColor, Color.Black, 0.3f));
            AddTriangle(ListVertex, BottomLeft, BottomRight, Tip, Color.Lerp(MarkerColor, Color.Black, 0.6f));

            return ListVertex.ToArray();
        }

        private static void AddTriangle(List<VertexPositionColor> ListVertex, Vector3 Corner1, Vector3 Corner2, Vector3 Corner3, Color TriangleColor)
        {
            ListVertex.Add(new VertexPositionColor(Corner1, TriangleColor));
            ListVertex.Add(new VertexPositionColor(Corner2, TriangleColor));
            ListVertex.Add(new VertexPositionColor(Corner3, TriangleColor));
        }

        private static void AddFace(List<VertexPositionColor> ListVertex, Vector3 Normal, Vector3 AxisU, Vector3 AxisV, Color FaceColor)
        {
            Vector3 Corner00 = Normal - AxisU - AxisV;
            Vector3 Corner10 = Normal + AxisU - AxisV;
            Vector3 Corner11 = Normal + AxisU + AxisV;
            Vector3 Corner01 = Normal - AxisU + AxisV;

            ListVertex.Add(new VertexPositionColor(Corner00, FaceColor));
            ListVertex.Add(new VertexPositionColor(Corner10, FaceColor));
            ListVertex.Add(new VertexPositionColor(Corner11, FaceColor));
            ListVertex.Add(new VertexPositionColor(Corner00, FaceColor));
            ListVertex.Add(new VertexPositionColor(Corner11, FaceColor));
            ListVertex.Add(new VertexPositionColor(Corner01, FaceColor));
        }
    }
}
