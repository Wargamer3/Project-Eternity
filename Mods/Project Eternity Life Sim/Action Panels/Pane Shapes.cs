using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Flat shapes in the pixels of a player's pane, gathered then drawn at once. The edges of the lines are softened.
    public sealed class PaneShapes
    {
        // How many pixels a line takes to fade out on each side.
        private const float SoftWidth = 1f;
        private const float LongestMiter = 2f;

        private static BasicEffect ShapeEffect;

        private readonly List<VertexPositionColor> ListVertex;

        public PaneShapes()
        {
            ListVertex = new List<VertexPositionColor>();
        }

        private void AddVertex(Vector2 Point, Color PointColor)
        {
            ListVertex.Add(new VertexPositionColor(new Vector3(Point, 0f), PointColor));
        }

        public void AddTriangle(Vector2 First, Vector2 Second, Vector2 Third, Color FillColor)
        {
            AddVertex(First, FillColor);
            AddVertex(Second, FillColor);
            AddVertex(Third, FillColor);
        }

        // Between two lines of as many points that run side by side.
        public void AddBand(List<Vector2> ListInnerPoint, List<Vector2> ListOuterPoint, Color FillColor)
        {
            for (int P = 1; P < ListInnerPoint.Count; P++)
            {
                AddTriangle(ListInnerPoint[P - 1], ListOuterPoint[P - 1], ListOuterPoint[P], FillColor);
                AddTriangle(ListInnerPoint[P - 1], ListOuterPoint[P], ListInnerPoint[P], FillColor);
            }
        }

        public void AddDisc(Vector2 Center, List<Vector2> ListEdgePoint, Color FillColor)
        {
            for (int P = 0; P < ListEdgePoint.Count; P++)
            {
                AddTriangle(Center, ListEdgePoint[P], ListEdgePoint[(P + 1) % ListEdgePoint.Count], FillColor);
            }
        }

        // The line around a shape, from its last point back to its first one.
        public void AddOutline(List<Vector2> ListPoint, float Width, Color LineColor)
        {
            List<Vector2> ListSide = new List<Vector2>();
            for (int P = 0; P < ListPoint.Count; P++)
            {
                ListSide.Add(GetSide(ListPoint[(P + ListPoint.Count - 1) % ListPoint.Count], ListPoint[P], ListPoint[(P + 1) % ListPoint.Count]));
            }

            Color FadedColor = new Color(LineColor.R, LineColor.G, LineColor.B, byte.MinValue);
            float HalfWidth = Width / 2f;
            for (int P = 0; P < ListPoint.Count; P++)
            {
                int NextPoint = (P + 1) % ListPoint.Count;
                AddLinePart(ListPoint[P], ListSide[P], ListPoint[NextPoint], ListSide[NextPoint], -HalfWidth - SoftWidth, FadedColor, -HalfWidth, LineColor);
                AddLinePart(ListPoint[P], ListSide[P], ListPoint[NextPoint], ListSide[NextPoint], -HalfWidth, LineColor, HalfWidth, LineColor);
                AddLinePart(ListPoint[P], ListSide[P], ListPoint[NextPoint], ListSide[NextPoint], HalfWidth, LineColor, HalfWidth + SoftWidth, FadedColor);
            }
        }

        // What goes one pixel away from both lines that meet at the point.
        private static Vector2 GetSide(Vector2 PreviousPoint, Vector2 Point, Vector2 NextPoint)
        {
            Vector2 Before = Vector2.Normalize(Point - PreviousPoint);
            Vector2 After = Vector2.Normalize(NextPoint - Point);
            Vector2 BeforeSide = new Vector2(-Before.Y, Before.X);
            Vector2 Side = Vector2.Normalize(BeforeSide + new Vector2(-After.Y, After.X));
            return Side * Math.Min(LongestMiter, 1f / Vector2.Dot(Side, BeforeSide));
        }

        private void AddLinePart(Vector2 Start, Vector2 StartSide, Vector2 End, Vector2 EndSide, float NearOffset, Color NearColor, float FarOffset, Color FarColor)
        {
            AddVertex(Start + StartSide * NearOffset, NearColor);
            AddVertex(Start + StartSide * FarOffset, FarColor);
            AddVertex(End + EndSide * FarOffset, FarColor);
            AddVertex(Start + StartSide * NearOffset, NearColor);
            AddVertex(End + EndSide * FarOffset, FarColor);
            AddVertex(End + EndSide * NearOffset, NearColor);
        }

        // Over what the batch was already asked to draw, and under what it is asked next.
        public void Draw(CustomSpriteBatch g)
        {
            GraphicsDevice Device = g.GraphicsDevice;
            if (ShapeEffect == null || ShapeEffect.GraphicsDevice != Device)
            {
                ShapeEffect = new BasicEffect(Device);
                ShapeEffect.VertexColorEnabled = true;
            }

            Viewport Pane = Device.Viewport;
            ShapeEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, Pane.Width, Pane.Height, 0f, 0f, 1f);
            g.End();
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass ShapePass in ShapeEffect.CurrentTechnique.Passes)
            {
                ShapePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ListVertex.ToArray(), 0, ListVertex.Count / 3);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            g.Begin();
        }
    }
}
