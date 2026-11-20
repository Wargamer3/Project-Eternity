using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class VoxelGi
    {
        const int Resolution = 64;
        const int MaxEmitters = 8192;
        const float VoxelSize = 16f;

        [StructLayout(LayoutKind.Sequential)]
        struct Emitter
        {
            public Vector4 Place;
            public Vector4 Color;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Frame
        {
            public Matrix InverseView;
            public Vector3 Origin;
            public float Voxel;
            public Vector3 SkyColor;
            public float Strength;
            public uint EmitterCount;
            public uint Width;
            public uint Height;
            public uint Volume;
            public Vector2 DepthSize;
            public float Tan;
            public float Aspect;
            public float Near;
            public float Far;
            public float HasScene;
            public float Pad0;
            public Vector2 SceneSize;
            public Vector2 Pad1;
        }

        static readonly BlendState AddLight;

        static ComputeShader ClearShader;
        static ComputeShader SplatShader;
        static ComputeShader GatherShader;
        static ComputeBuffer Constants;
        static ComputeBuffer Grid;
        static ComputeBuffer Emitters;
        static RenderTarget2D Light;
        static RenderTarget2D OwnDepth;
        static Texture2D Black;
        static SpriteBatch Ink;
        static readonly Emitter[] Batch;
        static readonly Frame[] One;
        static bool Failed;

        static VoxelGi()
        {
            AddLight = new BlendState
            {
                ColorSourceBlend = Blend.One,
                ColorDestinationBlend = Blend.One,
                AlphaSourceBlend = Blend.One,
                AlphaDestinationBlend = Blend.One
            };
            Batch = new Emitter[MaxEmitters];
            One = new Frame[1];
        }


        public static void Apply(GraphicsDevice Device, NavMapGameManager World, IList<MapInfo> Terrain, Matrix View, Matrix Projection, RenderTarget2D Depth, RenderTarget2D Scene)
        {
            if (!PictureOptions.Voxel || Device == null || Failed || Terrain == null)
            {
                return;
            }

            RenderTargetBinding[] ArrayOutput = Device.GetRenderTargets();
            Viewport Full = Device.Viewport;
            try
            {
                Ensure(Device);
                if (Failed)
                {
                    return;
                }

                RenderTarget2D DepthMap = Depth;
                if (DepthMap == null)
                {
                    int HalfW = Math.Max(1, Full.Width / 2);
                    int HalfH = Math.Max(1, Full.Height / 2);
                    if (OwnDepth == null || OwnDepth.IsDisposed || OwnDepth.Width != HalfW || OwnDepth.Height != HalfH)
                    {
                        if (OwnDepth != null && !OwnDepth.IsDisposed)
                        {
                            OwnDepth.Dispose();
                        }

                        OwnDepth = new RenderTarget2D(Device, HalfW, HalfH, false, SurfaceFormat.Vector4, DepthFormat.Depth24);
                    }

                    Device.SetRenderTarget(OwnDepth);
                    Device.Viewport = new Viewport(0, 0, HalfW, HalfH);
                    Device.BlendState = BlendState.Opaque;
                    Device.DepthStencilState = DepthStencilState.Default;
                    Device.RasterizerState = RasterizerState.CullNone;
                    Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                    if (!HeightDraw.DrawDepthLoaded(Device, View, Projection))
                    {
                        for (int T = 0; T < Terrain.Count; T++)
                        {
                            HeightDraw.DrawDepth(Device, Terrain[T], View, Projection);
                        }
                    }

                    LifeSimRenderResources.Get(Device).Shadows.FillView(Device, World, Terrain, View, Projection);
                    Device.SetRenderTarget(null);
                    DepthMap = OwnDepth;
                }

                int Width = DepthMap.Width;
                int Height = DepthMap.Height;
                if (Light == null || Light.IsDisposed || Light.Width != Width || Light.Height != Height)
                {
                    if (Light != null && !Light.IsDisposed)
                    {
                        Light.Dispose();
                    }

                    Light = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.HalfVector4);
                }

                Device.SetRenderTarget(Light);
                Device.Clear(Color.Black);
                Device.SetRenderTarget(null);
                Device.Viewport = Full;

                Vector3 Eye = Matrix.Invert(View).Translation;
                float Span = Resolution * VoxelSize;
                Vector3 Origin = Eye - new Vector3(Span * 0.5f, Span * 0.35f, Span * 0.5f);
                Origin.X = (float)Math.Floor(Origin.X / VoxelSize) * VoxelSize;
                Origin.Y = (float)Math.Floor(Origin.Y / VoxelSize) * VoxelSize;
                Origin.Z = (float)Math.Floor(Origin.Z / VoxelSize) * VoxelSize;
                int Count = Fill(Terrain, Origin);
                if (Count > 0)
                {
                    Emitters.SetData(0, Batch, 0, Count);
                }

                float Tan;
                if (Math.Abs(Projection.M22) > 0.0001f)
                {
                    Tan = 1f / Projection.M22;
                }
                else
                {
                    Tan = (float)Math.Tan(MathHelper.PiOver4 * 0.5f);
                }
                float Aspect;
                if (Math.Abs(Projection.M11) > 0.0001f)
                {
                    Aspect = Projection.M22 / Projection.M11;
                }
                else
                {
                    Aspect = 1.6f;
                }
                if (Aspect < 0f)
                {
                    Aspect = -Aspect;
                }

                Frame Ready = new Frame();
                Ready.InverseView = Matrix.Invert(View);
                Ready.Origin = Origin;
                Ready.Voxel = VoxelSize;
                Ready.SkyColor = Vector3.Zero;
                Ready.Strength = 1f;
                Ready.EmitterCount = (uint)Count;
                Ready.Width = (uint)Width;
                Ready.Height = (uint)Height;
                Ready.Volume = Resolution;
                Ready.DepthSize = new Vector2(Width, Height);
                Ready.Tan = Tan;
                Ready.Aspect = Aspect;
                Ready.Near = 1f;
                Ready.Far = 10000f;
                if (Scene != null)
                {
                    Ready.HasScene = 1f;
                }
                else
                {
                    Ready.HasScene = 0f;
                }
                if (Scene != null)
                {
                    Ready.SceneSize = new Vector2(Scene.Width, Scene.Height);
                }
                else
                {
                    Ready.SceneSize = Vector2.One;
                }
                One[0] = Ready;
                Constants.SetData(One);

                Device.SetComputeConstantBuffer(0, Constants);
                Device.SetComputeUnorderedTexture(0, null);
                Device.SetComputeTexture(0, null);
                Device.SetComputeTexture(2, null);
                Device.SetComputeResource(0, null);
                Device.SetComputeResource(1, null);
                Device.SetComputeShader(ClearShader);
                Device.SetComputeUnorderedAccess(0, Grid);
                Device.DispatchCompute((Resolution * Resolution * Resolution + 63) / 64, 1, 1);

                if (Count > 0)
                {
                    Device.SetComputeShader(SplatShader);
                    Device.SetComputeResource(0, Emitters);
                    Device.SetComputeUnorderedAccess(0, Grid);
                    Device.DispatchCompute((Count + 63) / 64, 1, 1);
                }

                Device.SetComputeShader(GatherShader);
                Device.SetComputeResource(0, null);
                Device.SetComputeResource(1, Grid);
                Device.SetComputeUnorderedAccess(0, null);
                Device.SetComputeTexture(0, DepthMap);
                Texture2D Selectedtexture;

                if (Scene != null)
                {
                    Selectedtexture = Scene;
                }
                else
                {
                    Selectedtexture = Black;
                }

                Device.SetComputeTexture(2, Selectedtexture);
                Device.SetComputeUnorderedTexture(0, Light);
                Device.DispatchCompute((Width + 7) / 8, (Height + 7) / 8, 1);
                Device.UnbindCompute();

                Device.SetRenderTargets(ArrayOutput);
                Device.Viewport = Full;
                Device.BlendState = AddLight;
                Device.DepthStencilState = DepthStencilState.None;
                Device.RasterizerState = RasterizerState.CullNone;
                Ink.Begin(SpriteSortMode.Immediate, AddLight, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
                Ink.Draw(Light, new Rectangle(0, 0, Full.Width, Full.Height), Color.White);
                Ink.End();
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
            }
            catch (Exception Ex)
            {
                Failed = true;
                PictureOptions.RenderDiagnostic = "Voxel GI failed: " + Ex.Message;
                Trace.TraceError("Life Sim renderer: Voxel GI failed and was disabled. " + Ex);
                Trace.Flush();
                if (Device != null)
                {
                    Device.UnbindCompute();
                    Device.SetRenderTargets(ArrayOutput);
                    Device.Viewport = Full;
                }
            }
        }

        static int Fill(IList<MapInfo> Terrain, Vector3 Origin)
        {
            int Count = 0;
            float Day = MathHelper.Clamp(SkyDraw.SunDirection.Y * 1.4f, 0.08f, 1f);
            Vector3 Sun = SkyDraw.SunTint * Day;
            Vector3 Leaf = new Vector3(0.32f, 0.62f, 0.18f) * Sun;
            Vector3 Soil = new Vector3(0.55f, 0.38f, 0.18f) * Sun;
            float Limit = Resolution * VoxelSize;
            for (int T = 0; T < Terrain.Count && Count < MaxEmitters; T++)
            {
                MapInfo Info = Terrain[T];
                if (Info == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                if (Info.Scatter != null)
                {
                    for (int S = 0; S < Info.Scatter.Count && Count < MaxEmitters; S++)
                    {
                        ScatterSpot Spot = Info.Scatter[S];
                        float Height;
                        if (Spot.Height > 0.5f)
                        {
                            Height = Spot.Height;
                        }
                        else
                        {
                            Height = 4f;
                        }
                        Vector3 Feet = ChunkOrigin.ModelWorld(Spot.Position, Shift);
                        Vector3 Crown = Feet + new Vector3(0f, Height * 0.55f, 0f);
                        if (!Inside(Crown, Origin, Limit))
                        {
                            continue;
                        }

                        Batch[Count].Place = new Vector4(Crown, Math.Max(2.2f, Height * 0.42f));
                        Batch[Count].Color = new Vector4(Leaf, 1f);
                        Count++;
                    }
                }

                HeightField Field = Info.Heights;
                if (Field == null || Field.Spacing <= 0.01f)
                {
                    continue;
                }

                float SpanX = (Field.SamplesX - 1) * Field.Spacing;
                float SpanZ = (Field.SamplesZ - 1) * Field.Spacing;
                float Step = Math.Max(Field.Spacing * 4f, 8f);
                float StartX = Math.Max(0f, Origin.X - Shift.X);
                float StartZ = Math.Max(0f, Origin.Z - Shift.Z);
                float EndX = Math.Min(SpanX, Origin.X + Limit - Shift.X);
                float EndZ = Math.Min(SpanZ, Origin.Z + Limit - Shift.Z);
                for (float X = StartX; X <= EndX && Count < MaxEmitters; X += Step)
                {
                    for (float Z = StartZ; Z <= EndZ && Count < MaxEmitters; Z += Step)
                    {
                        float Height;
                        float SlopeX;
                        float SlopeY;
                        if (!Field.Sample(X, Z, out Height, out SlopeX, out SlopeY))
                        {
                            continue;
                        }

                        Vector3 Point = Shift + new Vector3(X, Height, Z);
                        if (!Inside(Point, Origin, Limit))
                        {
                            continue;
                        }

                        Vector3 Normal = new Vector3(-SlopeX, 1f, -SlopeY);
                        float Along = Normal.LengthSquared();
                        if (Along > 0.0001f)
                        {
                            Normal /= (float)Math.Sqrt(Along);
                        }

                        float Lit = MathHelper.Clamp(Vector3.Dot(Normal, SkyDraw.SunDirection), 0.15f, 1f);
                        Batch[Count].Place = new Vector4(Point, Math.Max(Step * 0.75f, 5f));
                        Batch[Count].Color = new Vector4(Soil * Lit, 1f);
                        Count++;
                    }
                }
            }

            return Count;
        }

        static bool Inside(Vector3 Point, Vector3 Origin, float Limit)
        {
            Vector3 Local = Point - Origin;
            return Local.X >= 0f && Local.Y >= 0f && Local.Z >= 0f && Local.X < Limit && Local.Y < Limit && Local.Z < Limit;
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (ClearShader != null)
            {
                return;
            }

            int Words = Resolution * Resolution * Resolution * 4;
            if (Marshal.SizeOf(typeof(Frame)) != 160 || Marshal.SizeOf(typeof(Emitter)) != 32)
            {
                throw new InvalidOperationException("Voxel GI constants do not match the shader.");
            }

            ClearShader = new ComputeShader(Device, ShaderBytes("VoxelClear.cso"));
            SplatShader = new ComputeShader(Device, ShaderBytes("VoxelSplat.cso"));
            GatherShader = new ComputeShader(Device, ShaderBytes("VoxelGather.cso"));
            Constants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, 160);
            Grid = new ComputeBuffer(Device, ComputeBufferKind.Raw, Words, 4);
            Emitters = new ComputeBuffer(Device, ComputeBufferKind.Structured, MaxEmitters, 32);
            Black = new Texture2D(Device, 1, 1, false, SurfaceFormat.Color);
            Black.SetData(new[] { Color.Black });
            Ink = new SpriteBatch(Device);
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Stream = typeof(VoxelGi).Assembly.GetManifestResourceStream(Name))
            {
                if (Stream == null)
                {
                    throw new InvalidOperationException("Missing voxel shader " + Name + ".");
                }

                byte[] ArrayData = new byte[Stream.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    int Step = Stream.Read(ArrayData, Read, ArrayData.Length - Read);
                    if (Step <= 0)
                    {
                        break;
                    }

                    Read += Step;
                }

                return ArrayData;
            }
        }
    }
}
