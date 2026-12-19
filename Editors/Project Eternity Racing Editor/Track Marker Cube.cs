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
