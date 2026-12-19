using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Fills the texels of charted triangles with traced light. Lightmap Texels.fx draws every mapped triangle into the atlas, which
    // gives each texel its surface point, normals, and albedo. The mapped triangles and the blockers go into a bounding volume
    // hierarchy built on the CPU, which LightmapPathTracer walks on the GPU from every texel. Each step is small enough to run in a frame.
    public sealed class LightmapTexelBaker : IDisposable
    {
        enum Stages { Vertices, Texels, Bvh, Trace, Done, }

        // How long a step of the preparation runs in a frame.
        const double MillisecondsPerAdvance = 30d;

        // The texel shifts of the rasterization passes. The last pass, unshifted, writes over the others where it covers a texel center.
        static readonly Vector2[] ArrayJitter;

        readonly GraphicsDevice Device;
        readonly Effect TexelEffect;
        readonly LightmapPathTracer Tracer;
        // What the hierarchy holds: the mapped triangles, then the blockers.
        readonly List<Vector3> ListBvhCorner;
        readonly List<Vector4> ListBvhChart;
        readonly List<float> ListBvhCover;
        readonly List<bool> ListBvhFixture;
        readonly List<int> ListTexel;

        LightmapTriangles Triangles;
        int Resolution;
        float TexelWorld;
        Vector4[] ArrayLamp;
        Vector3[] ArrayLampColor;
        int LampCount;
        bool Underground;
        int PathCount;
        Stages Stage;
        RenderTarget2D TexelPosition;
        RenderTarget2D TexelFace;
        RenderTarget2D TexelNormal;
        RenderTarget2D TexelAlbedo;
        LightmapTexelVertex[] ArrayTexelVertex;
        int NextTexelTriangle;
        int NextTexelVertex;
        VertexBuffer TexelVertices;
        int NextJitter;
        LightmapBvh Bvh;

        static LightmapTexelBaker()
        {
            ArrayJitter = new Vector2[]
            {
                new Vector2(-0.49f, -0.49f), new Vector2(0.49f, -0.49f), new Vector2(-0.49f, 0.49f), new Vector2(0.49f, 0.49f),
                new Vector2(-0.49f, 0f), new Vector2(0.49f, 0f), new Vector2(0f, -0.49f), new Vector2(0f, 0.49f), Vector2.Zero,
            };
        }

        public LightmapTexelBaker(GraphicsDevice Device)
        {
            this.Device = Device;
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            TexelEffect = new Effect(Device, System.IO.File.ReadAllBytes(System.IO.Path.Combine(Resources.Content.RootDirectory, "Life Sim", "Shaders", "LightmapTexels.mgfx")));
            Tracer = new LightmapPathTracer(Device);
            ListBvhCorner = new List<Vector3>();
            ListBvhChart = new List<Vector4>();
            ListBvhCover = new List<float>();
            ListBvhFixture = new List<bool>();
            ListTexel = new List<int>();
            Stage = Stages.Done;
        }

        // The triangles are read until the hierarchy is built. Resolution is the side of the atlas in texels and TexelWorld the world size
        // of a texel. ArrayLamp holds the bulb and reach of each lamp, in the triangles' frame, and ArrayLampColor its color times its
        // intensity. Underground, no sky or sun reaches the texels and the sky share stays 1. Every texel gets at least PathCount paths.
        public void Start(LightmapTriangles Triangles, int Resolution, float TexelWorld, Vector4[] ArrayLamp, Vector3[] ArrayLampColor, int LampCount, bool Underground, int PathCount)
        {
            ReleaseJob();
            this.Triangles = Triangles;
            this.Resolution = Resolution;
            this.TexelWorld = TexelWorld;
            this.ArrayLamp = ArrayLamp;
            this.ArrayLampColor = ArrayLampColor;
            this.LampCount = LampCount;
            this.Underground = Underground;
            this.PathCount = PathCount;
            int MappedCount = 0;
            foreach (bool Mapped in Triangles.ListTriangleMapped)
            {
                if (Mapped)
                {
                    MappedCount++;
                }
            }

            TexelPosition = new RenderTarget2D(Device, Resolution, Resolution, false, SurfaceFormat.Vector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            TexelFace = new RenderTarget2D(Device, Resolution, Resolution, false, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            TexelNormal = new RenderTarget2D(Device, Resolution, Resolution, false, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            TexelAlbedo = new RenderTarget2D(Device, Resolution, Resolution, false, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            ArrayTexelVertex = new LightmapTexelVertex[MappedCount * 3];
            NextTexelTriangle = 0;
            NextTexelVertex = 0;
            Stage = Stages.Vertices;
        }

        // Runs the next step. Returns true once the texels are traced and Read can copy them.
        public bool Advance()
        {
            switch (Stage)
            {
                case Stages.Vertices:
                    BuildTexelVertices();
                    break;

                case Stages.Texels:
                    DrawTexelPass();
                    break;

                case Stages.Bvh:
                    if (Bvh.Build(MillisecondsPerAdvance))
                    {
                        Tracer.Start(TexelPosition, TexelFace, TexelNormal, TexelAlbedo, Resolution, TexelWorld, ListTexel, Bvh, ArrayLamp, ArrayLampColor, LampCount, Underground, PathCount);
                        Bvh = null;
                        Stage = Stages.Trace;
                    }
                    break;

                case Stages.Trace:
                    if (Tracer.Advance())
                    {
                        Stage = Stages.Done;
                    }
                    break;
            }

            return Stage == Stages.Done;
        }

        // The share of the tracing done, from 0 to 1.
        public float Progress()
        {
            if (Stage == Stages.Trace)
            {
                return Tracer.Progress();
            }

            if (Stage == Stages.Done)
            {
                return 1f;
            }

            return 0f;
        }

        // Lamp light in rgb and the sky share in alpha, the sun's bounce at BakedSun's hours, and the tint of the sky and the sun's bounce,
        // row by row over the atlas, as LightmapPathTracer.Read gives them.
        public void Read(Vector4[] ArrayLight, Vector4[] ArraySun, Vector4[] ArrayTint)
        {
            Tracer.Read(ArrayLight, ArraySun, ArrayTint);
            ReleaseJob();
        }

        // Gives the mapped triangles their texel corners, a slice per frame, then uploads them for the texel passes.
        void BuildTexelVertices()
        {
            Stopwatch BuildTime = Stopwatch.StartNew();
            for (; NextTexelTriangle < Triangles.ListTriangleMapped.Count; NextTexelTriangle++)
            {
                int T = NextTexelTriangle;
                if ((T & 1023) == 0 && BuildTime.Elapsed.TotalMilliseconds >= MillisecondsPerAdvance)
                {
                    return;
                }

                if (!Triangles.ListTriangleMapped[T])
                {
                    continue;
                }

                Vector3 A = Triangles.ListCorner[T * 3];
                Vector3 Face = Vector3.Cross(Triangles.ListCorner[T * 3 + 1] - A, Triangles.ListCorner[T * 3 + 2] - A);
                if (Face.LengthSquared() > 0f)
                {
                    Face.Normalize();
                }

                for (int V = 0; V < 3; V++)
                {
                    LightmapTexelVertex Corner = new LightmapTexelVertex();
                    Corner.Position = Triangles.ListCorner[T * 3 + V];
                    Corner.Normal = Triangles.ListCornerNormal[T * 3 + V];
                    Corner.Uv = Triangles.ListCornerUv[T * 3 + V];
                    Corner.Texel = LightmapCharts.TexelAt(Corner.Position, Triangles.ListChart[T]);
                    Corner.Face = Face;
                    Corner.Color = Triangles.ListCornerColor[T * 3 + V];
                    ArrayTexelVertex[NextTexelVertex] = Corner;
                    NextTexelVertex++;
                }
            }

            if (ArrayTexelVertex.Length > 0)
            {
                TexelVertices = new VertexBuffer(Device, LightmapTexelVertex.Declaration, ArrayTexelVertex.Length, BufferUsage.WriteOnly);
                TexelVertices.SetData(ArrayTexelVertex);
            }

            ArrayTexelVertex = null;
            NextJitter = 0;
            Stage = Stages.Texels;
        }

        // One jitter pass per frame into the texel maps. The first pass clears them.
        void DrawTexelPass()
        {
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.SetRenderTargets(TexelPosition, TexelFace, TexelNormal, TexelAlbedo);
            if (NextJitter == 0)
            {
                Device.Clear(ClearOptions.Target, Vector4.Zero, 1f, 0);
            }

            if (TexelVertices != null)
            {
                Device.SetVertexBuffer(TexelVertices);
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.None;
                Device.RasterizerState = RasterizerState.CullNone;
                TexelEffect.Parameters["AtlasSize"].SetValue(Convert.ToSingle(Resolution));
                TexelEffect.Parameters["Jitter"].SetValue(ArrayJitter[NextJitter]);
                DrawTexelRuns();
                Device.SetVertexBuffer(null);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            NextJitter++;
            if (NextJitter < ArrayJitter.Length)
            {
                return;
            }

            if (TexelVertices != null)
            {
                TexelVertices.Dispose();
                TexelVertices = null;
            }

            StartBvh();
            Stage = Stages.Bvh;
        }

        // Draws the mapped triangles in runs that share a color map.
        void DrawTexelRuns()
        {
            int RunStart = 0;
            int Drawn = 0;
            Texture2D RunMap = null;
            for (int T = 0; T < Triangles.ListTriangleMapped.Count; T++)
            {
                if (!Triangles.ListTriangleMapped[T])
                {
                    continue;
                }

                if (Drawn > RunStart && Triangles.ListTriangleMap[T] != RunMap)
                {
                    DrawTexelRun(RunMap, RunStart, Drawn - RunStart);
                    RunStart = Drawn;
                }

                RunMap = Triangles.ListTriangleMap[T];
                Drawn++;
            }

            if (Drawn > RunStart)
            {
                DrawTexelRun(RunMap, RunStart, Drawn - RunStart);
            }
        }

        void DrawTexelRun(Texture2D Map, int FirstTriangle, int TriangleCount)
        {
            TexelEffect.Parameters["Textured"].SetValue(Convert.ToSingle(Map != null));
            TexelEffect.Parameters["ColorMap"].SetValue(Map);
            foreach (EffectPass Pass in TexelEffect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawPrimitives(PrimitiveType.TriangleList, FirstTriangle * 3, TriangleCount);
            }
        }

        // The texels to trace, and the hierarchy Build then splits over the next frames.
        void StartBvh()
        {
            Vector4[] ArrayPosition = new Vector4[Resolution * Resolution];
            TexelPosition.GetData(ArrayPosition);
            for (int T = 0; T < ArrayPosition.Length; T++)
            {
                if (ArrayPosition[T].W > 0.5f)
                {
                    ListTexel.Add(T);
                }
            }

            for (int T = 0; T < Triangles.ListTriangleMapped.Count; T++)
            {
                if (Triangles.ListTriangleMapped[T])
                {
                    ListBvhCorner.Add(Triangles.ListCorner[T * 3]);
                    ListBvhCorner.Add(Triangles.ListCorner[T * 3 + 1]);
                    ListBvhCorner.Add(Triangles.ListCorner[T * 3 + 2]);
                    ListBvhChart.Add(Triangles.ListChart[T]);
                    ListBvhCover.Add(1f);
                    ListBvhFixture.Add(Triangles.ListTriangleFixture[T]);
                }
            }

            // A blocker's chart has no axis and carries its albedo instead, as LightmapTrace.hlsl reads it.
            ListBvhCorner.AddRange(Triangles.ListBlockerCorner);
            for (int B = 0; B < Triangles.ListBlockerAlbedo.Count; B++)
            {
                Vector3 BlockerAlbedo = Triangles.ListBlockerAlbedo[B];
                ListBvhChart.Add(new Vector4(-1f, BlockerAlbedo.X, BlockerAlbedo.Y, BlockerAlbedo.Z));
                ListBvhCover.Add(Triangles.ListBlockerCover[B]);
                ListBvhFixture.Add(Triangles.ListBlockerFixture[B]);
            }

            Bvh = new LightmapBvh(ListBvhCorner, ListBvhChart, ListBvhCover, ListBvhFixture);
        }

        void ReleaseJob()
        {
            if (TexelVertices != null)
            {
                TexelVertices.Dispose();
                TexelVertices = null;
            }

            ArrayTexelVertex = null;
            Bvh = null;
            Triangles = null;
            if (TexelPosition != null)
            {
                TexelPosition.Dispose();
                TexelFace.Dispose();
                TexelNormal.Dispose();
                TexelAlbedo.Dispose();
                TexelPosition = null;
            }

            ListBvhCorner.Clear();
            ListBvhChart.Clear();
            ListBvhCover.Clear();
            ListBvhFixture.Clear();
            ListTexel.Clear();
            Stage = Stages.Done;
        }

        public void Dispose()
        {
            ReleaseJob();
            Tracer.Dispose();
            TexelEffect.Dispose();
        }
    }
}
