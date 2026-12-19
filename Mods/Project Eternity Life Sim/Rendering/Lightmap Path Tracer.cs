using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Runs LightmapTrace.hlsl over a lightmap atlas: paths from every surface texel, a few per texel at a time, until each texel has
    // its share; then the denoise passes and the dilation. Dispatches are sized from how long the last ones took, so a frame keeps
    // a small slice of GPU time and no dispatch runs long enough for the driver to reset the device.
    public sealed class LightmapPathTracer : IDisposable
    {
        // The cbuffer of LightmapTrace.hlsl. Its counts are uint there, with the same bytes as these ints.
        [StructLayout(LayoutKind.Sequential)]
        struct LightmapFrame
        {
            public int AtlasSize;
            public int Start;
            public int Count;
            public int Seed;
            public int LampCount;
            public int MaxBounces;
            public float RayBias;
            public float LampRadius;
            public float SampleScale;
            public int Step;
            public float TexelWorld;
            public int PathsPerTexel;
            public float BuriedScale;
            public Vector3 Pad0;
            public Vector4 SunDirection0;
            public Vector4 SunDirection1;
            public Vector4 SunDirection2;
            public Vector4 SunDirection3;
        }

        enum Stages { Trace, Denoise, Dilate, Done, }

        // Paths each texel gets per dispatch.
        const int PathsPerDispatch = 4;
        const int MaxBounces = 6;
        const int DenoisePasses = 3;
        // A bulb is a small sphere, as in the traced volume bakes.
        const float LampRadius = 4f;
        // How far a ray starts off its surface, in world units.
        const float RayBias = 0.05f;
        const double MillisecondsPerAdvance = 24d;
        const double SlowDispatchMilliseconds = 20d;
        const double FastDispatchMilliseconds = 6d;
        const int SmallestChunk = 1024;

        readonly GraphicsDevice Device;
        readonly ComputeShader TraceShader;
        readonly ComputeShader DenoiseShader;
        readonly ComputeShader DilateShader;
        readonly ComputeBuffer Constants;
        readonly LightmapFrame[] ArrayFrame;
        readonly float[] ArraySync;

        Texture2D TexelPosition;
        Texture2D TexelFace;
        Texture2D TexelNormal;
        Texture2D TexelAlbedo;
        ComputeBuffer Nodes;
        ComputeBuffer Triangles;
        ComputeBuffer Lamps;
        ComputeBuffer Texels;
        ComputeBuffer LightA;
        ComputeBuffer SunA;
        ComputeBuffer TintA;
        ComputeBuffer LightB;
        ComputeBuffer SunB;
        ComputeBuffer TintB;
        ComputeBuffer Buried;
        int Resolution;
        int TexelCount;
        int PassCount;
        int PassIndex;
        int NextTexel;
        int ChunkTexels;
        int DenoiseIndex;
        float TexelWorld;
        int LampCount;
        bool Underground;
        Stages Stage;

        public LightmapPathTracer(GraphicsDevice Device)
        {
            this.Device = Device;
            TraceShader = new ComputeShader(Device, ShaderBytes("LightmapTrace.cso"));
            DenoiseShader = new ComputeShader(Device, ShaderBytes("LightmapDenoise.cso"));
            DilateShader = new ComputeShader(Device, ShaderBytes("LightmapDilate.cso"));
            Constants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, Marshal.SizeOf(typeof(LightmapFrame)));
            ArrayFrame = new LightmapFrame[1];
            ArraySync = new float[1];
            Stage = Stages.Done;
        }

        // The texel maps come from Lightmap Texels.fx. ListTexel holds the index of every texel with a surface, row by row.
        // ArrayLamp holds each baked lamp's bulb and reach, ArrayLampColor its color times its intensity. Every texel gets at least PathCount paths.
        public void Start(Texture2D TexelPosition, Texture2D TexelFace, Texture2D TexelNormal, Texture2D TexelAlbedo, int Resolution, float TexelWorld, List<int> ListTexel, LightmapBvh Bvh,
            Vector4[] ArrayLamp, Vector3[] ArrayLampColor, int LampCount, bool Underground, int PathCount)
        {
            ReleaseJob();
            this.Underground = Underground;
            this.TexelPosition = TexelPosition;
            this.TexelFace = TexelFace;
            this.TexelNormal = TexelNormal;
            this.TexelAlbedo = TexelAlbedo;
            this.Resolution = Resolution;
            this.TexelWorld = TexelWorld;
            this.LampCount = LampCount;
            TexelCount = ListTexel.Count;
            PassCount = Math.Max(1, (PathCount + PathsPerDispatch - 1) / PathsPerDispatch);
            int AtlasTexels = Resolution * Resolution;
            Nodes = new ComputeBuffer(Device, ComputeBufferKind.Structured, Bvh.ListNode.Count, Marshal.SizeOf(typeof(LightmapBvhNode)));
            Nodes.SetData(Bvh.ListNode.ToArray());
            Triangles = new ComputeBuffer(Device, ComputeBufferKind.Structured, Math.Max(1, Bvh.ListTriangle.Count), Marshal.SizeOf(typeof(LightmapBvhTriangle)));
            if (Bvh.ListTriangle.Count > 0)
            {
                Triangles.SetData(Bvh.ListTriangle.ToArray());
            }

            Lamps = BakedLampBuffer.Create(Device, LampCount);
            BakedLampBuffer.Upload(Lamps, ArrayLamp, ArrayLampColor, LampCount);

            Texels = new ComputeBuffer(Device, ComputeBufferKind.Structured, Math.Max(1, TexelCount), 4);
            if (TexelCount > 0)
            {
                Texels.SetData(ListTexel.ToArray());
            }

            LightA = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            SunA = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            TintA = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            LightB = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            SunB = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            TintB = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 16);
            Buried = new ComputeBuffer(Device, ComputeBufferKind.Structured, AtlasTexels, 4);
            LightA.SetData(new Vector4[AtlasTexels]);
            SunA.SetData(new Vector4[AtlasTexels]);
            TintA.SetData(new Vector4[AtlasTexels]);
            Buried.SetData(new float[AtlasTexels]);
            PassIndex = 0;
            NextTexel = 0;
            DenoiseIndex = 0;
            ChunkTexels = Math.Min(Math.Max(TexelCount, 1), 16384);
            Stage = Stages.Trace;
            if (TexelCount == 0)
            {
                Stage = Stages.Denoise;
            }
        }

        // The rays a lightmap trace casts, from the paths of every texel and a shadow ray toward each lamp at each of their stops.
        // Like LightVolumeTracer.EstimateRays, it only sizes a trace against others.
        public static double EstimateRays(double TexelCount, int LampCount, int PathCount)
        {
            return TexelCount * PathCount * (MaxBounces + 1) * (1 + LampCount);
        }

        public bool IsTracing()
        {
            return Stage != Stages.Done;
        }

        // The share of the paths traced so far, from 0 to 1.
        public float Progress()
        {
            if (Stage != Stages.Trace)
            {
                return 1f;
            }

            return (PassIndex + NextTexel / Math.Max(1f, TexelCount)) / PassCount;
        }

        // Runs the next slice of work. Returns true once the lightmap is ready to read.
        public bool Advance()
        {
            Stopwatch AdvanceTime = Stopwatch.StartNew();
            while (Stage == Stages.Trace && (AdvanceTime.Elapsed.TotalMilliseconds < MillisecondsPerAdvance || (PassIndex == 0 && NextTexel == 0)))
            {
                TraceChunk();
            }

            if (Stage == Stages.Denoise)
            {
                for (; DenoiseIndex < DenoisePasses; DenoiseIndex++)
                {
                    DenoisePass(DenoiseIndex);
                }

                Stage = Stages.Dilate;
            }
            else if (Stage == Stages.Dilate)
            {
                // The third and last denoise pass wrote B, so the dilation writes the final values back into A.
                RunAtlas(DilateShader, 1f, 1, LightB, SunB, TintB, LightA, SunA, TintA);
                Stage = Stages.Done;
            }

            return Stage == Stages.Done;
        }

        void TraceChunk()
        {
            int Count = Math.Min(ChunkTexels, TexelCount - NextTexel);
            LightmapFrame Frame = BaseFrame();
            Frame.Start = NextTexel;
            Frame.Count = Count;
            Frame.Seed = PassIndex;
            ArrayFrame[0] = Frame;
            Constants.SetData(ArrayFrame);
            Stopwatch DispatchTime = Stopwatch.StartNew();
            Device.SetComputeShader(TraceShader);
            Device.SetComputeConstantBuffer(0, Constants);
            Device.SetComputeTexture(0, TexelPosition);
            Device.SetComputeTexture(1, TexelFace);
            Device.SetComputeTexture(2, TexelNormal);
            Device.SetComputeTexture(3, TexelAlbedo);
            Device.SetComputeResource(4, Nodes);
            Device.SetComputeResource(5, Triangles);
            Device.SetComputeResource(6, Lamps);
            Device.SetComputeResource(7, Texels);
            Device.SetComputeUnorderedAccess(0, LightA);
            Device.SetComputeUnorderedAccess(1, SunA);
            Device.SetComputeUnorderedAccess(2, Buried);
            Device.SetComputeUnorderedAccess(3, TintA);
            Device.DispatchCompute((Count + 63) / 64, 1, 1);
            Device.UnbindCompute();
            // Reading one value waits for the dispatch, so its time is known.
            Buried.GetData(0, ArraySync, 0, 1);
            double Milliseconds = DispatchTime.Elapsed.TotalMilliseconds;
            if (Milliseconds > SlowDispatchMilliseconds)
            {
                ChunkTexels = Math.Max(SmallestChunk, ChunkTexels / 2);
            }
            else if (Milliseconds < FastDispatchMilliseconds)
            {
                ChunkTexels = Math.Min(Math.Max(TexelCount, 1), ChunkTexels * 2);
            }

            NextTexel += Count;
            if (NextTexel >= TexelCount)
            {
                NextTexel = 0;
                PassIndex++;
                if (PassIndex >= PassCount)
                {
                    Stage = Stages.Denoise;
                }
            }
        }

        // The first pass reads the sums in A and scales them to means. Passes then alternate between A and B.
        void DenoisePass(int Pass)
        {
            ComputeBuffer SourceLight = LightA;
            ComputeBuffer SourceSun = SunA;
            ComputeBuffer SourceTint = TintA;
            float SampleScale = 1f;
            if (Pass == 0)
            {
                SampleScale = 1f / (PassCount * PathsPerDispatch);
            }
            else if (Pass % 2 == 1)
            {
                SourceLight = LightB;
                SourceSun = SunB;
                SourceTint = TintB;
            }

            RunAtlas(DenoiseShader, SampleScale, 1 << Pass, SourceLight, SourceSun, SourceTint, OtherOf(SourceLight, LightA, LightB), OtherOf(SourceSun, SunA, SunB),
                OtherOf(SourceTint, TintA, TintB));
        }

        static ComputeBuffer OtherOf(ComputeBuffer Source, ComputeBuffer First, ComputeBuffer Second)
        {
            if (Source == First)
            {
                return Second;
            }

            return First;
        }

        void RunAtlas(ComputeShader Shader, float SampleScale, int Step, ComputeBuffer SourceLight, ComputeBuffer SourceSun, ComputeBuffer SourceTint, ComputeBuffer TargetLight,
            ComputeBuffer TargetSun, ComputeBuffer TargetTint)
        {
            LightmapFrame Frame = BaseFrame();
            Frame.SampleScale = SampleScale;
            Frame.Step = Step;
            ArrayFrame[0] = Frame;
            Constants.SetData(ArrayFrame);
            Device.SetComputeShader(Shader);
            Device.SetComputeConstantBuffer(0, Constants);
            Device.SetComputeTexture(0, TexelPosition);
            Device.SetComputeTexture(1, TexelFace);
            Device.SetComputeTexture(2, TexelNormal);
            Device.SetComputeResource(8, SourceLight);
            Device.SetComputeResource(9, SourceSun);
            Device.SetComputeResource(10, Buried);
            Device.SetComputeResource(11, SourceTint);
            Device.SetComputeUnorderedAccess(0, TargetLight);
            Device.SetComputeUnorderedAccess(1, TargetSun);
            Device.SetComputeUnorderedAccess(2, TargetTint);
            // The trace leaves its tint bound at 3, which would unbind it as a source here.
            Device.SetComputeUnorderedAccess(3, null);
            Device.DispatchCompute((Resolution + 7) / 8, (Resolution + 7) / 8, 1);
            Device.UnbindCompute();
        }

        LightmapFrame BaseFrame()
        {
            LightmapFrame Frame = new LightmapFrame();
            Frame.AtlasSize = Resolution;
            Frame.LampCount = LampCount;
            Frame.MaxBounces = MaxBounces;
            Frame.RayBias = RayBias;
            Frame.LampRadius = LampRadius;
            Frame.SampleScale = 1f;
            Frame.Step = 1;
            Frame.TexelWorld = TexelWorld;
            Frame.PathsPerTexel = PathsPerDispatch;
            Frame.BuriedScale = 1f / (PassCount * PathsPerDispatch);
            // Underground, the sun never bounces in: a zero direction lights no surface.
            if (!Underground)
            {
                Frame.SunDirection0 = new Vector4(BakedSun.KeyDirection(0), 0f);
                Frame.SunDirection1 = new Vector4(BakedSun.KeyDirection(1), 0f);
                Frame.SunDirection2 = new Vector4(BakedSun.KeyDirection(2), 0f);
                Frame.SunDirection3 = new Vector4(BakedSun.KeyDirection(3), 0f);
            }

            return Frame;
        }

        // Lamp light in rgb and the sky share in alpha, the sun's bounce at BakedSun's hours, and the red and blue of the sky's light and of
        // the sun's bounce, row by row over the atlas. Underground, the sky share is a white 1 everywhere, as the light volumes keep it there.
        public void Read(Vector4[] ArrayLight, Vector4[] ArraySun, Vector4[] ArrayTint)
        {
            LightA.GetData(ArrayLight);
            SunA.GetData(ArraySun);
            TintA.GetData(ArrayTint);
            if (Underground)
            {
                for (int T = 0; T < ArrayLight.Length; T++)
                {
                    ArrayLight[T].W = 1f;
                    ArrayTint[T].X = 1f;
                    ArrayTint[T].Y = 1f;
                }
            }

            ReleaseJob();
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Source = typeof(LightmapPathTracer).Assembly.GetManifestResourceStream(Name))
            {
                byte[] ArrayData = new byte[Source.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    Read += Source.Read(ArrayData, Read, ArrayData.Length - Read);
                }

                return ArrayData;
            }
        }

        void ReleaseJob()
        {
            if (Nodes == null)
            {
                return;
            }

            Nodes.Dispose();
            Triangles.Dispose();
            Lamps.Dispose();
            Texels.Dispose();
            LightA.Dispose();
            SunA.Dispose();
            TintA.Dispose();
            LightB.Dispose();
            SunB.Dispose();
            TintB.Dispose();
            Buried.Dispose();
            Nodes = null;
            TexelPosition = null;
            TexelFace = null;
            TexelNormal = null;
            TexelAlbedo = null;
            Stage = Stages.Done;
        }

        public void Dispose()
        {
            ReleaseJob();
            TraceShader.Dispose();
            DenoiseShader.Dispose();
            DilateShader.Dispose();
            Constants.Dispose();
        }
    }
}
