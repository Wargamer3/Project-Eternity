using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The boundary of a world-space zone, drawn along the terrain. Weather zones and logic areas use it. A ring around a point keeps
    // the point's own height, so it marks spots on upper floors.
    static class GroundOutline
    {
        // WorldPoint is world X, height, world Y.
        internal static void DrawRing(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, Vector3 WorldPoint, float Radius, Color Tint)
        {
            const int Steps = 24;
            Vector3 Previous = Vector3.Zero;
            for (int S = 0; S <= Steps; S++)
            {
                float Angle = MathHelper.TwoPi * S / Steps;
                Vector3 Point = WorldPoint + new Vector3(MathF.Cos(Angle) * Radius, .5f, MathF.Sin(Angle) * Radius);
                Vector3 Pixel = Pane.Project(WorldAnchor.Render(Point), Lens, View, Matrix.Identity);
                if (S > 0)
                {
                    SceneLots.Line(Batch, Previous, Pixel, Tint);
                }
                Previous = Pixel;
            }
        }

        internal static void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, ZoneShape Shape, float GroundHeight, Color Tint)
        {
            const int Steps = 48;
            Vector3 Previous = Vector3.Zero;
            for (int S = 0; S <= Steps; S++)
            {
                Vector2 Point = Shape.Position;
                if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
                {
                    float Angle = MathHelper.TwoPi * S / Steps;
                    Point += new Vector2(MathF.Cos(Angle), MathF.Sin(Angle)) * Shape.Radius;
                }
                else
                {
                    float T = (S % 12) / 12f;
                    switch ((S / 12) % 4)
                    {
                        case 0:
                            Point.X += Shape.Size.X * T;
                            break;

                        case 1:
                            Point += new Vector2(Shape.Size.X, Shape.Size.Y * T);
                            break;

                        case 2:
                            Point += new Vector2(Shape.Size.X * (1f - T), Shape.Size.Y);
                            break;

                        case 3:
                            Point.Y += Shape.Size.Y * (1f - T);
                            break;
                    }
                }
                float Height = GroundHeight;
                MapInfo Chunk = ChunkCross.At(Point.X, Point.Y);
                if (Chunk != null && Chunk.Heights != null)
                {
                    Height = HeightField.Feet(Chunk, Point.X - Chunk.MapMapContainer.OffsetX, Point.Y - Chunk.MapMapContainer.OffsetY);
                }
                Vector3 Pixel = Pane.Project(WorldAnchor.Render(new Vector3(Point.X, Height + 1f, Point.Y)), Lens, View, Matrix.Identity);
                if (S > 0)
                {
                    SceneLots.Line(Batch, Previous, Pixel, Tint);
                }
                Previous = Pixel;
            }
        }
    }
}
