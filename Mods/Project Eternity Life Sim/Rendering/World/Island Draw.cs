using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Draws the islands of a floor in the open sky: the rock and the rim of each, and their ground past the loaded chunks.
    public sealed class IslandDraw
    {
        // How far each level of detail of the rock goes, in units.
        static readonly float[] ArrayLevelReach = new float[] { 45f * PracticeMath.UnitsPerMeter, 110f * PracticeMath.UnitsPerMeter };

        const int ShadowLevel = 1;
        // The part of the light they get that the clouds send back up, with their gaps.
        const float CloudAlbedo = 0.34f;

        readonly List<IslandRock> ListRock;
        // Their ground, with nothing in the open sky.
        public readonly FarGround Tops;
        readonly Vector2 FloorOrigin;
        readonly List<VertexBuffer> ListVertices;
        readonly List<IndexBuffer> ListIndices;

        public IslandDraw(List<IslandRock> ListRock, FarGround Tops, Vector2 FloorOrigin)
        {
            this.ListRock = ListRock;
            this.Tops = Tops;
            this.FloorOrigin = FloorOrigin;
            ListVertices = new List<VertexBuffer>();
            ListIndices = new List<IndexBuffer>();
        }

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            Vector3 Anchor = new Vector3(Convert.ToSingle(WorldAnchor.X), 0f, Convert.ToSingle(WorldAnchor.Z));
            Tops.Draw(Device, View, Projection, -Anchor, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
            if (ListVertices.Count == 0 || ListVertices[0].GraphicsDevice != Device)
            {
                CreateBuffers(Device);
            }

            Vector3 Origin = GetOrigin();
            Vector3 Eye = Matrix.Invert(View).Translation - Origin;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            for (int R = 0; R < ListRock.Count; R++)
            {
                BoundingBox Bounds = ListRock[R].Bounds;
                if (!Sight.Intersects(new BoundingBox(Bounds.Min + Origin, Bounds.Max + Origin)))
                {
                    continue;
                }

                float Distance = Vector3.Distance(Eye, Vector3.Clamp(Eye, Bounds.Min, Bounds.Max));
                int Level = 0;
                while (Level < ArrayLevelReach.Length && Distance > ArrayLevelReach[Level])
                {
                    Level++;
                }

                HeightDraw.DrawSolid(Device, View, Projection, Origin, ListVertices[R], ListIndices[R * IslandRock.LevelCount + Level], GetCloudShare());
            }
        }

        // What the clouds under the islands send back up, for each unit of the light of the sky.
        static Vector3 GetCloudShare()
        {
            Vector3 SkyLight = Vector3.Max(SkyDraw.SkyAmbient + SkyDraw.FillColor, new Vector3(0.0001f));
            return CloudAlbedo * (SkyLight + SkyDraw.KeyColor * MathF.Max(SkyDraw.KeyDirection.Y, 0f)) / SkyLight;
        }

        // The rock casts its shadow as the ground does. Seen from the sun, a coarser one has the same outline.
        public void DrawDepth(GraphicsDevice Device, Matrix LightView, Matrix LightProjection)
        {
            if (ListVertices.Count == 0 || ListVertices[0].GraphicsDevice != Device)
            {
                return;
            }

            Vector3 Origin = GetOrigin();
            BoundingFrustum LightSight = new BoundingFrustum(LightView * LightProjection);
            for (int R = 0; R < ListRock.Count; R++)
            {
                BoundingBox Bounds = ListRock[R].Bounds;
                if (LightSight.Intersects(new BoundingBox(Bounds.Min + Origin, Bounds.Max + Origin)))
                {
                    HeightDraw.DrawSolidDepth(Device, LightView, LightProjection, Origin, ListVertices[R], ListIndices[R * IslandRock.LevelCount + ShadowLevel]);
                }
            }
        }

        // The first corner of the floor in the frame of the picture.
        Vector3 GetOrigin()
        {
            return new Vector3(Convert.ToSingle(FloorOrigin.X - WorldAnchor.X), 0f, Convert.ToSingle(FloorOrigin.Y - WorldAnchor.Z));
        }

        void CreateBuffers(GraphicsDevice Device)
        {
            ReleaseBuffers();
            foreach (IslandRock Rock in ListRock)
            {
                VertexBuffer Vertices = new VertexBuffer(Device, HeightVertex.Declaration, Rock.ArrayVertex.Length, BufferUsage.WriteOnly);
                Vertices.SetData(Rock.ArrayVertex);
                ListVertices.Add(Vertices);
                foreach (int[] ArrayIndex in Rock.ListIndex)
                {
                    IndexBuffer Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
                    Indices.SetData(ArrayIndex);
                    ListIndices.Add(Indices);
                }
            }
        }

        void ReleaseBuffers()
        {
            foreach (VertexBuffer Vertices in ListVertices)
            {
                Vertices.Dispose();
            }

            foreach (IndexBuffer Indices in ListIndices)
            {
                Indices.Dispose();
            }

            ListVertices.Clear();
            ListIndices.Clear();
        }

        public void Release()
        {
            Tops.Release();
            ReleaseBuffers();
        }
    }
}
