using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A part of the ground the scene colors this frame, such as the area of a breath about to come: faint at first, it fills from its origin. The points are in absolute
    // world space.
    public sealed class GroundArea
    {
        // The ground under it is read this often.
        private const float StepUnits = 24f;
        private const float EdgeThickness = 3f;
        private const float FaintOpacity = .16f;
        private const float FilledOpacity = .34f;

        public readonly Vector3 Origin;
        // Its outline, whose last point goes back to the first one.
        private readonly List<Vector3> ListEdge;
        private readonly float FilledShare;
        private readonly Color AreaColor;

        public GroundArea(Vector3 Origin, List<Vector3> ListEdge, float FilledShare, Color AreaColor)
        {
            this.Origin = Origin;
            this.ListEdge = ListEdge;
            this.FilledShare = FilledShare;
            this.AreaColor = AreaColor;
        }

        // Fills the vertices around its origin, each lifted onto the ground under it.
        public void Build(List<VertexPositionColor> ListVertex)
        {
            ListVertex.Clear();
            for (int E = 0; E < ListEdge.Count; E++)
            {
                Vector3 From = ListEdge[E] - Origin;
                Vector3 To = ListEdge[(E + 1) % ListEdge.Count] - Origin;
                float Reach = Math.Max(From.Length(), To.Length());
                if (Reach < 1f)
                {
                    continue;
                }

                AddSlice(ListVertex, From, To, 0f, 1f, Reach, FaintOpacity);
                AddSlice(ListVertex, From, To, 0f, FilledShare, Reach, FilledOpacity);
                AddSlice(ListVertex, From, To, 1f - EdgeThickness / Reach, 1f, Reach, 1f);
            }
        }

        // The part of the slice from the origin to one side of the outline that lies between two shares of the way there.
        private void AddSlice(List<VertexPositionColor> ListVertex, Vector3 From, Vector3 To, float FirstShare, float LastShare, float Reach, float Opacity)
        {
            Color SliceColor = new Color(AreaColor.R, AreaColor.G, AreaColor.B, Convert.ToByte(AreaColor.A * Opacity));
            int StepCount = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Reach * (LastShare - FirstShare) / StepUnits)));
            for (int S = 0; S < StepCount; S++)
            {
                float Near = MathHelper.Lerp(FirstShare, LastShare, S / Convert.ToSingle(StepCount));
                float Far = MathHelper.Lerp(FirstShare, LastShare, (S + 1) / Convert.ToSingle(StepCount));
                VertexPositionColor NearFrom = CreateVertex(From * Near, SliceColor);
                VertexPositionColor NearTo = CreateVertex(To * Near, SliceColor);
                VertexPositionColor FarFrom = CreateVertex(From * Far, SliceColor);
                VertexPositionColor FarTo = CreateVertex(To * Far, SliceColor);
                ListVertex.Add(NearFrom);
                ListVertex.Add(FarFrom);
                ListVertex.Add(FarTo);
                ListVertex.Add(NearFrom);
                ListVertex.Add(FarTo);
                ListVertex.Add(NearTo);
            }
        }

        private VertexPositionColor CreateVertex(Vector3 Offset, Color VertexColor)
        {
            Vector3 Point = Origin + Offset;
            return new VertexPositionColor(new Vector3(Offset.X, NavMapGameManager.GetGroundHeight(Point) - Origin.Y, Offset.Z), VertexColor);
        }
    }
}
