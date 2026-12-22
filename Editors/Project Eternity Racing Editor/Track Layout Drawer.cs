using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Draws a track's links as lines: each link's center line with an arrow toward its end, and the trapezoid its four widths make.
    /// The links the bots' choices name are drawn in green, jumps in red and the selected link in yellow.
    /// </summary>
    public class TrackLayoutDrawer
    {
        /// <summary>
        /// Length of each side of a link's arrow, in simulation units.
        /// </summary>
        private const float ArrowLength = 600f;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly BasicEffect LineEffect;
        private readonly List<VertexPositionColor> ListLineVertex;

        public TrackLayoutDrawer(GraphicsDevice GraphicsDevice)
        {
            this.GraphicsDevice = GraphicsDevice;

            LineEffect = new BasicEffect(GraphicsDevice);
            LineEffect.VertexColorEnabled = true;
            LineEffect.World = Matrix.Identity;
            ListLineVertex = new List<VertexPositionColor>();
        }

        public void Draw(RaceTrackLayout Layout, RaceTrackLink SelectedLink, Matrix View, Matrix Projection)
        {
            ListLineVertex.Clear();
            foreach (RaceTrackObject StartObject in Layout.GetAllObjects())
            {
                foreach (RaceTrackLink ActiveLink in StartObject.ListLink)
                {
                    AddLink(ActiveLink, GetLinkColor(ActiveLink, SelectedLink));
                }
            }

            if (ListLineVertex.Count == 0)
            {
                return;
            }

            LineEffect.View = View;
            LineEffect.Projection = Projection;
            LineEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.LineList, ListLineVertex.ToArray(), 0, ListLineVertex.Count / 2);
        }

        private static Color GetLinkColor(RaceTrackLink ActiveLink, RaceTrackLink SelectedLink)
        {
            if (ActiveLink == SelectedLink)
            {
                return Color.Yellow;
            }

            foreach (RaceTrackChoice ActiveChoice in ActiveLink.StartObject.ListChoice)
            {
                if (ActiveChoice.Destination != ActiveLink.EndObject)
                {
                    continue;
                }

                if (ActiveChoice.IsJump)
                {
                    return Color.Red;
                }

                return Color.LightGreen;
            }

            return Color.White;
        }

        private void AddLink(RaceTrackLink ActiveLink, Color LinkColor)
        {
            System.Numerics.Vector3 StartLocation = ActiveLink.StartObject.Location;
            System.Numerics.Vector3 EndLocation = ActiveLink.EndObject.Location;
            System.Numerics.Vector3 Span = EndLocation - StartLocation;
            if (Span.LengthSquared() == 0f)
            {
                return;
            }

            System.Numerics.Vector3 Perpendicular = ActiveLink.GetPerpendicular();
            System.Numerics.Vector3 StartLeft = StartLocation + Perpendicular * ActiveLink.StartLeftWidth;
            System.Numerics.Vector3 StartRight = StartLocation - Perpendicular * ActiveLink.StartRightWidth;
            System.Numerics.Vector3 EndLeft = EndLocation + Perpendicular * ActiveLink.EndLeftWidth;
            System.Numerics.Vector3 EndRight = EndLocation - Perpendicular * ActiveLink.EndRightWidth;
            Color EdgeColor = Color.Lerp(LinkColor, Color.Black, 0.4f);

            AddLine(StartLocation, EndLocation, LinkColor);
            AddLine(StartLeft, EndLeft, EdgeColor);
            AddLine(StartRight, EndRight, EdgeColor);
            AddLine(StartLeft, StartRight, EdgeColor);
            AddLine(EndLeft, EndRight, EdgeColor);

            System.Numerics.Vector3 Direction = System.Numerics.Vector3.Normalize(Span);
            System.Numerics.Vector3 ArrowTip = StartLocation + Span * 0.75f;
            AddLine(ArrowTip, ArrowTip - Direction * ArrowLength + Perpendicular * ArrowLength * 0.5f, LinkColor);
            AddLine(ArrowTip, ArrowTip - Direction * ArrowLength - Perpendicular * ArrowLength * 0.5f, LinkColor);
        }

        private void AddLine(System.Numerics.Vector3 SimulationStart, System.Numerics.Vector3 SimulationEnd, Color LineColor)
        {
            ListLineVertex.Add(new VertexPositionColor(TrackEditorSpace.ToWorldUnits(SimulationStart), LineColor));
            ListLineVertex.Add(new VertexPositionColor(TrackEditorSpace.ToWorldUnits(SimulationEnd), LineColor));
        }
    }
}
