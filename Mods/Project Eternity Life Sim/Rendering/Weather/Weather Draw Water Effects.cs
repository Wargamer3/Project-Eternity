using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.LightningSystem;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class WeatherDraw
    {

        static VertexPositionColor[] RingCorners;
        static void Splash(float X, float Y, float Z)
        {
            Ring Made = new Ring
            {
                At = new Vector3(X, Y + 0.18f, Z),
                Age = 0f,
                Live = true,
            };
            for (int R = 0; R < Rings.Count; R++)
            {
                if (!Rings[R].Live)
                {
                    Rings[R] = Made;
                    return;
                }
            }

            if (Rings.Count < RingCap)
            {
                Rings.Add(Made);
                return;
            }

            int Oldest = 0;
            for (int R = 1; R < Rings.Count; R++)
            {
                if (Rings[R].Age > Rings[Oldest].Age)
                {
                    Oldest = R;
                }
            }

            Rings[Oldest] = Made;
        }

        static void AgeRings(float Step)
        {
            if (Step < 0f)
            {
                Step = 0f;
            }

            for (int R = 0; R < Rings.Count; R++)
            {
                Ring Ring = Rings[R];
                if (!Ring.Live)
                {
                    continue;
                }

                Ring.Age += Step;
                if (Ring.Age >= RingLife)
                {
                    Ring.Live = false;
                }

                Rings[R] = Ring;
            }
        }

        static bool RingReady()
        {
            for (int R = 0; R < Rings.Count; R++)
            {
                if (Rings[R].Live)
                {
                    return true;
                }
            }

            return false;
        }

        static void DrawRings(GraphicsDevice Device, Camera3D Camera, Matrix Projection)
        {
            if (!RingReady())
            {
                return;
            }

            const int Seg = 8;
            const int VerticesPerRing = Seg * 6;
            if (RingCorners == null || RingCorners.Length < RingCap * VerticesPerRing)
            {
                RingCorners = new VertexPositionColor[RingCap * VerticesPerRing];
            }

            VertexPositionColor[] ArrayCorners = RingCorners;
            int Count = 0;
            for (int R = 0; R < Rings.Count && Count + VerticesPerRing <= ArrayCorners.Length; R++)
            {
                Ring Ring = Rings[R];
                if (!Ring.Live)
                {
                    continue;
                }

                Vector3 At = WorldAnchor.Render(Ring.At);
                float Grow = MathHelper.Clamp(Ring.Age / RingLife, 0f, 1f);
                float Radius = MathHelper.Lerp(0.35f, 2.2f, Grow);
                int Alpha = (int)(160f * (1f - Grow));
                Color Ink = Color.FromNonPremultiplied(190, 210, 220, Alpha);
                float Inner = Radius * 0.62f;
                for (int S = 0; S < Seg; S++)
                {
                    float A0 = S / (float)Seg * MathHelper.TwoPi;
                    float A1 = (S + 1) / (float)Seg * MathHelper.TwoPi;
                    Vector3 Inner0 = At + new Vector3((float)Math.Cos(A0) * Inner, 0f, (float)Math.Sin(A0) * Inner);
                    Vector3 Outer0 = At + new Vector3((float)Math.Cos(A0) * Radius, 0f, (float)Math.Sin(A0) * Radius);
                    Vector3 Outer1 = At + new Vector3((float)Math.Cos(A1) * Radius, 0f, (float)Math.Sin(A1) * Radius);
                    Vector3 Inner1 = At + new Vector3((float)Math.Cos(A1) * Inner, 0f, (float)Math.Sin(A1) * Inner);
                    ArrayCorners[Count++] = new VertexPositionColor(Inner0, Ink);
                    ArrayCorners[Count++] = new VertexPositionColor(Outer0, Ink);
                    ArrayCorners[Count++] = new VertexPositionColor(Outer1, Ink);
                    ArrayCorners[Count++] = new VertexPositionColor(Inner0, Ink);
                    ArrayCorners[Count++] = new VertexPositionColor(Outer1, Ink);
                    ArrayCorners[Count++] = new VertexPositionColor(Inner1, Ink);
                }
            }

            if (Count < 3)
            {
                return;
            }

            BasicEffect Flat = FlatEffect(Device);
            Flat.View = Camera.View;
            Flat.Projection = Projection;
            Flat.World = Matrix.Identity;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = DecalRaster();
            foreach (EffectPass Pass in Flat.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayCorners, 0, Count / 3);
            }
        }

        static bool Dry(float WorldX, float WorldZ)
        {
            MapInfo Chunk = ChunkCross.At(WorldX, WorldZ);
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            return Motives.Sheltered(Chunk, WorldX - Chunk.MapMapContainer.OffsetX, WorldZ - Chunk.MapMapContainer.OffsetY, 0);
        }

        static float GroundAt(float WorldX, float WorldZ)
        {
            MapInfo Chunk = ChunkCross.At(WorldX, WorldZ);
            if (Chunk != null && Chunk.Heights != null && Chunk.MapMapContainer != null)
            {
                float Height;
                float SlopeX;
                float SlopeY;
                float LocalX = WorldX - Chunk.MapMapContainer.OffsetX;
                float LocalY = WorldZ - Chunk.MapMapContainer.OffsetY;
                if (Chunk.Heights.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
                {
                    return Height;
                }
            }

            return Surface(WorldX, WorldZ);
        }

        static float Surface(float WorldX, float WorldZ)
        {
            MapInfo Chunk = ChunkCross.At(WorldX, WorldZ);
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return 0f;
            }

            LifeSimMap Map = Chunk.MapMapContainer.ActiveMap as LifeSimMap;
            if (Map == null || Map.LayerManager == null || Map.LayerManager.ListLayer == null || Map.LayerManager.ListLayer.Count == 0 || Map.TileSize.X <= 0)
            {
                return 0f;
            }

            MapLayer Ground = Map.LayerManager.ListLayer[0];
            if (Ground.ArrayTerrain == null)
            {
                return 0f;
            }

            int X = (int)((WorldX - Chunk.MapMapContainer.OffsetX) / Map.TileSize.X);
            int Y = (int)((WorldZ - Chunk.MapMapContainer.OffsetY) / Map.TileSize.Y);
            if (X < 0 || Y < 0 || X >= Ground.ArrayTerrain.GetLength(0) || Y >= Ground.ArrayTerrain.GetLength(1))
            {
                return 0f;
            }

            return Ground.ArrayTerrain[X, Y].WorldPosition.Z;
        }

        static BasicEffect TextureEffect(GraphicsDevice Device)
        {
            if (Textured == null || Textured.GraphicsDevice != Device)
            {
                Textured = new BasicEffect(Device);
                Textured.VertexColorEnabled = true;
                Textured.LightingEnabled = false;
                Textured.TextureEnabled = true;
            }

            return Textured;
        }

        static BasicEffect FlatEffect(GraphicsDevice Device)
        {
            if (ColorEffect == null || ColorEffect.GraphicsDevice != Device)
            {
                ColorEffect = new BasicEffect(Device);
                ColorEffect.VertexColorEnabled = true;
                ColorEffect.LightingEnabled = false;
                ColorEffect.TextureEnabled = false;
            }

            return ColorEffect;
        }

        static void Horizontal(List<VertexPositionColorTexture> Vertices, float X, float Z, float Height, float Half, float U, float V, float Scale, Color Color)
        {
            Vector3 A = new Vector3(X - Half, Height, Z - Half);
            Vector3 B = new Vector3(X + Half, Height, Z - Half);
            Vector3 C = new Vector3(X + Half, Height, Z + Half);
            Vector3 D = new Vector3(X - Half, Height, Z + Half);
            Quad(Vertices, A, B, C, D, new Vector2(U, V), new Vector2(U + Scale, V), new Vector2(U + Scale, V + Scale), new Vector2(U, V + Scale), Color);
        }

        static void Horizontal(List<VertexPositionColor> Vertices, float X, float Z, float Height, float Half, Color Color)
        {
            Vector3 A = new Vector3(X - Half, Height, Z - Half);
            Vector3 B = new Vector3(X + Half, Height, Z - Half);
            Vector3 C = new Vector3(X + Half, Height, Z + Half);
            Vector3 D = new Vector3(X - Half, Height, Z + Half);
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(B, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(D, Color));
        }

        static void Quad(List<VertexPositionColor> Vertices, Vector3 A, Vector3 B, Vector3 C, Vector3 D, Color Color)
        {
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(B, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(A, Color));
            Vertices.Add(new VertexPositionColor(C, Color));
            Vertices.Add(new VertexPositionColor(D, Color));
        }

        static void Quad(List<VertexPositionColorTexture> Vertices, Vector3 A, Vector3 B, Vector3 C, Vector3 D, Vector2 UA, Vector2 UB, Vector2 UC, Vector2 UD, Color Color)
        {
            Vertices.Add(new VertexPositionColorTexture(A, Color, UA));
            Vertices.Add(new VertexPositionColorTexture(B, Color, UB));
            Vertices.Add(new VertexPositionColorTexture(C, Color, UC));
            Vertices.Add(new VertexPositionColorTexture(A, Color, UA));
            Vertices.Add(new VertexPositionColorTexture(C, Color, UC));
            Vertices.Add(new VertexPositionColorTexture(D, Color, UD));
        }
    }
}
