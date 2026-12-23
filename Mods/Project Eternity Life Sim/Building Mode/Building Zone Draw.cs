using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The part of a lot inside one loaded chunk, as a chunk-local box. A cache rebuilt from the lot, never saved.
    /// </summary>
    public static class BuildingZoneDraw
    {
        static BasicEffect Effect;

        public static void All(GraphicsDevice Device, Camera3D Camera, IList<MapInfo> Maps, IReadOnlyList<BuildingZone> Zones, ZoneDraft Draft)
        {
            if (Device == null || Camera == null || Maps == null)
            {
                return;
            }

            bool AnyZone = Zones != null && Zones.Count > 0;
            bool Ghost = Draft != null && (Draft.Rectangles.Count > 0 || Draft.ShowMarker || Draft.ShowPreviewRectangle || Draft.ShowEntry);
            if (!AnyZone && !Ghost)
            {
                return;
            }

            List<VertexPositionColor> ListVertices = new List<VertexPositionColor>();
            Color Placed = new Color(80, 200, 120) * 0.35f;
            Color Live = new Color(80, 160, 255) * 0.45f;
            Color Mark = new Color(255, 220, 80) * 0.8f;
            if (AnyZone)
            {
                for (int Z = 0; Z < Zones.Count; Z++)
                {
                    BuildingZone Zone = Zones[Z];
                    if (Zone == null)
                    {
                        continue;
                    }

                    for (int F = 0; F < Zone.Footprints.Count; F++)
                    {
                        AddFoot(ListVertices, Zone.Footprints[F], Placed);
                    }

                    if (Zone.EntryChunk != null)
                    {
                        AddLocal(ListVertices, Zone.EntryChunk, Zone.Entry.X, Zone.Entry.Y, Mark);
                    }
                }
            }

            if (Ghost)
            {
                foreach (LotRect ActiveRectangle in Draft.Rectangles)
                {
                    AddDraftRectangle(ListVertices, Maps, ActiveRectangle, Live);
                }

                if (Draft.ShowPreviewRectangle)
                {
                    AddDraftRectangle(ListVertices, Maps, Draft.PreviewRectangle, Live);
                }

                if (Draft.ShowMarker)
                {
                    AddMark(ListVertices, ChunkCross.At(Draft.Marker.X, Draft.Marker.Y), Draft.Marker.X, Draft.Marker.Y, Live);
                }
            }

            if (Draft != null && Draft.ShowEntry)
            {
                AddMark(ListVertices, ChunkCross.At(Draft.Entry.X, Draft.Entry.Y), Draft.Entry.X, Draft.Entry.Y, Mark);
            }

            if (ListVertices.Count == 0)
            {
                return;
            }

            if (Effect == null || Effect.GraphicsDevice != Device)
            {
                Effect = new BasicEffect(Device);
                Effect.VertexColorEnabled = true;
                Effect.LightingEnabled = false;
                Effect.TextureEnabled = false;
            }

            Viewport Pane = Device.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1f;
            }
            Effect.View = Camera.View;
            Effect.Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Effect.World = Matrix.Identity;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ListVertices.ToArray(), 0, ListVertices.Count / 3);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
        }

        static void AddFoot(List<VertexPositionColor> Vertices, ZoneFootprint Foot, Color Color)
        {
            if (Foot == null || Foot.Chunk == null)
            {
                return;
            }

            Sheet(Vertices, Foot.Chunk, Foot.Min.X, Foot.Min.Y, Foot.Max.X, Foot.Max.Y, Color, Foot.Lot);
        }

        static void AddDraftRectangle(List<VertexPositionColor> Vertices, IList<MapInfo> Maps, LotRect Rectangle, Color Color)
        {
            float RectMinX;
            float RectMinY;
            float RectMaxX;
            float RectMaxY;
            Rectangle.Bounds(out RectMinX, out RectMinY, out RectMaxX, out RectMaxY);
            foreach (MapInfo ActiveMap in Maps)
            {
                if (ActiveMap == null || ActiveMap.MapMapContainer == null)
                {
                    continue;
                }

                float OffsetX = ActiveMap.MapMapContainer.OffsetX;
                float OffsetY = ActiveMap.MapMapContainer.OffsetY;
                float MinX = Math.Max(0f, RectMinX - OffsetX);
                float MinY = Math.Max(0f, RectMinY - OffsetY);
                float MaxX = Math.Min(ActiveMap.MapMapContainer.SpanX, RectMaxX - OffsetX);
                float MaxY = Math.Min(ActiveMap.MapMapContainer.SpanY, RectMaxY - OffsetY);
                if (MaxX <= MinX || MaxY <= MinY)
                {
                    continue;
                }

                HeightField Field = ActiveMap.Heights;
                float Step;
                if (Field != null && Field.Spacing > 1f)
                {
                    Step = Field.Spacing;
                }
                else
                {
                    Step = Math.Max(MaxX - MinX, 1f);
                }
                Vector3 Shift = ChunkOrigin.Near(ActiveMap);
                for (float Y = MinY; Y < MaxY - 0.01f; Y += Step)
                {
                    float Y1 = Math.Min(Y + Step, MaxY);
                    for (float X = MinX; X < MaxX - 0.01f; X += Step)
                    {
                        float X1 = Math.Min(X + Step, MaxX);
                        if (!Rectangle.Contains(OffsetX + (X + X1) * 0.5f, OffsetY + (Y + Y1) * 0.5f))
                        {
                            continue;
                        }

                        Quad(Vertices, Shift, X, Y, X1, Y1, Lift(Field, X, Y), Lift(Field, X1, Y), Lift(Field, X1, Y1), Lift(Field, X, Y1), Color);
                    }
                }
            }
        }

        static void AddMark(List<VertexPositionColor> Vertices, MapInfo Chunk, float WorldX, float WorldY, Color Color)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return;
            }

            AddLocal(Vertices, Chunk, WorldX - Chunk.MapMapContainer.OffsetX, WorldY - Chunk.MapMapContainer.OffsetY, Color);
        }

        static void AddLocal(List<VertexPositionColor> Vertices, MapInfo Chunk, float LocalX, float LocalY, Color Color)
        {
            if (Chunk == null)
            {
                return;
            }

            Sheet(Vertices, Chunk, LocalX - 6f, LocalY - 6f, LocalX + 6f, LocalY + 6f, Color, null);
        }

        static void Sheet(List<VertexPositionColor> Vertices, MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, Color Color, BuildingZone Lot)
        {
            if (MaxX < MinX || MaxY < MinY)
            {
                return;
            }

            HeightField Field = Chunk.Heights;
            float Step;
            if (Field != null && Field.Spacing > 1f)
            {
                Step = Field.Spacing;
            }
            else
            {
                Step = Math.Max(MaxX - MinX, 1f);
            }
            Vector3 Shift = ChunkOrigin.Near(Chunk);
            for (float Y = MinY; Y < MaxY - 0.01f; Y += Step)
            {
                float Y1 = Math.Min(Y + Step, MaxY);
                for (float X = MinX; X < MaxX - 0.01f; X += Step)
                {
                    float X1 = Math.Min(X + Step, MaxX);
                    if (Lot != null && !Lot.Contains(Chunk, (X + X1) * 0.5f, (Y + Y1) * 0.5f))
                    {
                        continue;
                    }

                    Quad(Vertices, Shift, X, Y, X1, Y1, Lift(Field, X, Y), Lift(Field, X1, Y), Lift(Field, X1, Y1), Lift(Field, X, Y1), Color);
                }
            }
        }

        static float Lift(HeightField Field, float LocalX, float LocalY)
        {
            float Height;
            float SlopeX;
            float SlopeY;
            if (Field != null && Field.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
            {
                return Height + 0.35f;
            }

            return 1.5f;
        }

        static void Quad(List<VertexPositionColor> Vertices, Vector3 Shift, float MinX, float MinY, float MaxX, float MaxY, float AHeight, float BHeight, float CHeight, float DHeight, Color Color)
        {
            Vector3 A = new Vector3(MinX + Shift.X, AHeight, MinY + Shift.Z);
            Vector3 B = new Vector3(MaxX + Shift.X, BHeight, MinY + Shift.Z);
            Vector3 C = new Vector3(MaxX + Shift.X, CHeight, MaxY + Shift.Z);
            Vector3 D = new Vector3(MinX + Shift.X, DHeight, MaxY + Shift.Z);
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(B, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(D, Color));
        }
    }
}
