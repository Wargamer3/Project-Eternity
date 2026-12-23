using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SceneShade
    {
        static Effect Effect;
        static RenderTarget2D Scene;
        static RenderTarget2D Depth;
        static RenderTarget2D Occlusion;
        static RenderTarget2D Soft;
        // The light shafts, blurred along the lines through the sun.
        static RenderTarget2D Rays;
        // The scene's depth at full size, copied for the passes that read what is already drawn, such as the decals.
        static RenderTarget2D SurfaceDepth;
        static ComputeShader CopyDepthShader;
        static ComputeShader CopyDepthSamplesShader;
        // The depth the horizon drew, copied before the scene clears it, and the projection it was drawn with.
        static RenderTarget2D SheetDepthCopy;
        static bool HasSheetDepth;
        public static Matrix SheetProjection { get; private set; }

        public static Texture2D SheetDepth
        {
            get
            {
                if (!HasSheetDepth)
                {
                    return null;
                }

                return SheetDepthCopy;
            }
        }
        static VertexPositionTexture[] Quad;
        static bool Failed;
        // Writes the depth of the quad's shader everywhere and leaves the picture alone.
        static readonly BlendState KeepPicture = new BlendState { ColorWriteChannels = ColorWriteChannels.None };
        static readonly DepthStencilState ReplaceDepth = new DepthStencilState { DepthBufferFunction = CompareFunction.Always };
        static int SceneSampleRequest = -1;
        static Viewport Full;
        static RenderTargetBinding[] Output;
        static SpriteBatch Copy;

        public static void Begin(GraphicsDevice Device)
        {
            if (Device == null)
            {
                return;
            }

            Full = Device.Viewport;
            Output = Device.GetRenderTargets();
            Ensure(Device);
            if (Scene == null)
            {
                return;
            }

            HasSheetDepth = false;
            Device.SetRenderTarget(Scene);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, new Color(SkyDraw.FogColor), 1f, 0);
        }

        public static void Present(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World, System.Collections.Generic.IList<MapInfo> Terrain, Action<GraphicsDevice, Matrix,
            Matrix> DrawDepth = null, Matrix? SceneProjection = null, bool Indoor = false)
        {
            if (Device == null || Scene == null)
            {
                return;
            }
        
        
            Viewport Pane = new Viewport(0, 0, Math.Max(1, Scene.Width / 2), Math.Max(1, Scene.Height / 2));
            Matrix View;
            float FieldOfView;
            if (Camera != null)
            {
                View = Camera.View;
                FieldOfView = Camera.FieldOfView;
            }
            else
            {
                View = Matrix.Identity;
                FieldOfView = Camera3D.DefaultFieldOfView;
            }
            float Aspect;
            if (Scene.Height > 0)
            {
                Aspect = Scene.Width / (float)Scene.Height;
            }
            else
            {
                Aspect = 1.6f;
            }
            Matrix Projection;

            if (SceneProjection != null)
            {
                Projection = SceneProjection.Value;
            }
            else
            {
                Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, Aspect, 1f, 10000f);
            }
            float NearClip = Projection.M43 / Projection.M33;
            float FarClip = Projection.M43 / (Projection.M33 + 1f);
            if (!PictureOptions.Shade || Failed || Effect == null)
            {
                if (!Indoor)
                {
                    VoxelGi.Apply(Device, World, Terrain, View, Projection, null, null);
                }
        
                Device.SetRenderTargets(Output);
                Device.Viewport = Full;
                Copy.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
                Copy.Draw(Scene, new Rectangle(0, 0, Full.Width, Full.Height), Color.White);
                Copy.End();
                return;
            }
        
            Device.SetRenderTarget(Depth);
            Device.Viewport = Pane;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            if (DrawDepth != null)
            {
                DrawDepth(Device, View, Projection);
            }
            else if (Camera != null && Terrain != null)
            {
                if (!HeightDraw.DrawDepthLoaded(Device, View, Projection))
                {
                    for (int T = 0; T < Terrain.Count; T++)
                    {
                        HeightDraw.DrawDepth(Device, Terrain[T], View, Projection);
                    }
                }
        
        
                LifeSimRenderResources.Get(Device).Shadows.FillView(Device, World, Terrain, View, Projection);
            }
        
        
            // Composite indirect light into the preserved scene, before the final
            // pane is presented. No target switches may erase an earlier pane.
            Device.SetRenderTarget(Scene);
            if (!Indoor)
            {
                VoxelGi.Apply(Device, World, Terrain, View, Projection, Depth, Scene);
            }
        
        
            float Tan = 1f / Math.Max(Projection.M22, 0.001f);
            Vector2 UvPer = new Vector2(0.5f / (Aspect * Tan), 0.5f / Tan);
            Effect.Parameters["Near"].SetValue(NearClip);
            Effect.Parameters["Far"].SetValue(FarClip);
            Effect.Parameters["Radius"].SetValue(28f);
            Effect.Parameters["UvPerUnit"].SetValue(UvPer);
            Effect.Parameters["Pixel"].SetValue(new Vector2(1f / Pane.Width, 1f / Pane.Height));
            Effect.Parameters["DepthMap"].SetValue(Depth);
            Effect.CurrentTechnique = Effect.Techniques["Occlude"];
            Device.SetRenderTarget(Occlusion);
            Device.Clear(Color.White);
            DrawQuad(Device);
        
            Effect.Parameters["AoMap"].SetValue(Occlusion);
            Effect.Parameters["Direction"].SetValue(Vector2.UnitX);
            Effect.CurrentTechnique = Effect.Techniques["Blur"];
            Device.SetRenderTarget(Soft);
            Device.Clear(Color.White);
            DrawQuad(Device);
        
            Effect.Parameters["AoMap"].SetValue(Soft);
            Effect.Parameters["Direction"].SetValue(Vector2.UnitY);
            Device.SetRenderTarget(Occlusion);
            Device.Clear(Color.White);
            DrawQuad(Device);
        
            Vector2 SunUv = new Vector2(0.5f, 0.3f);
            float Shaft = 0f;
            if (!Indoor && Camera != null)
            {
                Vector3 Eye = Matrix.Invert(View).Translation;
                Vector3 Far = Eye + SkyDraw.SunDirection * 4000f;
                Vector4 Clip = Vector4.Transform(new Vector4(Far, 1f), View * Projection);
                if (Clip.W > 0.01f && SkyDraw.SunDirection.Y > 0.02f)
                {
                    SunUv = new Vector2(Clip.X / Clip.W * 0.5f + 0.5f, Clip.Y / Clip.W * -0.5f + 0.5f);
                    float Low = MathHelper.Clamp(1f - SkyDraw.SunDirection.Y * 1.2f, 0.35f, 1f);
                    if (PictureOptions.Shafts)
                    {
                        Shaft = Low * (1f - SkyDraw.Cover * 0.85f) * 0.8f;
                    }
                    else
                    {
                        Shaft = 0f;
                    }
                }
            }
        
        
            Effect.Parameters["SunUv"].SetValue(SunUv);
            Effect.Parameters["Aspect"].SetValue(Aspect);
            Effect.Parameters["DepthMap"].SetValue(Depth);
            Effect.CurrentTechnique = Effect.Techniques["Shafts"];
            Device.SetRenderTarget(Soft);
            Device.Viewport = Pane;
            Device.Clear(Color.Black);
            if (Shaft > 0.001f)
            {
                DrawQuad(Device);
            }

            Effect.Parameters["ShaftMap"].SetValue(Soft);
            Effect.CurrentTechnique = Effect.Techniques["ShaftBlur"];
            Device.SetRenderTarget(Rays);
            Device.Clear(Color.Black);
            if (Shaft > 0.001f)
            {
                DrawQuad(Device);
            }
        
        
            Effect.Parameters["SceneMap"].SetValue(Scene);
            Effect.Parameters["AoMap"].SetValue(Occlusion);
            Effect.Parameters["ShaftMap"].SetValue(Rays);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.SunTint);
            Effect.Parameters["Shaft"].SetValue(Shaft);
            Effect.CurrentTechnique = Effect.Techniques["Present"];
            Device.SetRenderTargets(Output);
            Device.Viewport = Full;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            DrawQuad(Device);
            Device.DepthStencilState = DepthStencilState.Default;
        }

        // Gives the target the scene was presented on the depth the scene was drawn with, so the world hides what is drawn behind it afterwards.
        public static void PresentDepth(GraphicsDevice Device)
        {
            if (Failed || Effect == null)
            {
                return;
            }

            Texture2D WorldDepth = CopySurfaceDepth(Device);
            Device.SetRenderTargets(Output);
            Device.Viewport = Full;
            Device.BlendState = KeepPicture;
            Device.DepthStencilState = ReplaceDepth;
            Device.RasterizerState = RasterizerState.CullNone;
            Effect.Parameters["DepthMap"].SetValue(WorldDepth);
            Effect.CurrentTechnique = Effect.Techniques["PresentDepth"];
            DrawQuad(Device);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
        }

        static void DrawQuad(GraphicsDevice Device)
        {
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
            }
        }

        // Copies the depth drawn so far into a float texture and returns it, or null outside the scene. The scene target is set
        // again afterwards; its colour and depth are kept.
        public static Texture2D CopySurfaceDepth(GraphicsDevice Device)
        {
            if (Scene == null || Scene.IsDisposed || Scene.GraphicsDevice != Device)
            {
                return null;
            }

            SurfaceDepth = PrepareDepthCopy(Device, SurfaceDepth);
            CopyDepth(Device, SurfaceDepth);
            return SurfaceDepth;
        }

        // Keeps the depth the horizon drew, before the scene clears it, with the projection it was drawn with.
        public static void CopySheetDepth(GraphicsDevice Device, Matrix Projection)
        {
            if (Scene == null || Scene.IsDisposed || Scene.GraphicsDevice != Device)
            {
                return;
            }

            SheetDepthCopy = PrepareDepthCopy(Device, SheetDepthCopy);
            CopyDepth(Device, SheetDepthCopy);
            SheetProjection = Projection;
            HasSheetDepth = true;
        }

        static RenderTarget2D PrepareDepthCopy(GraphicsDevice Device, RenderTarget2D Copy)
        {
            if (CopyDepthShader == null || CopyDepthShader.GraphicsDevice != Device)
            {
                CopyDepthShader = new ComputeShader(Device, ShaderBytes("SceneDepthCopy.cso"));
                CopyDepthSamplesShader = new ComputeShader(Device, ShaderBytes("SceneDepthCopySamples.cso"));
            }

            if (Copy != null && !Copy.IsDisposed && Copy.GraphicsDevice == Device && Copy.Width == Scene.Width && Copy.Height == Scene.Height)
            {
                return Copy;
            }

            Dispose(Copy);
            return RenderTarget2D.CreateUnordered(Device, Scene.Width, Scene.Height, SurfaceFormat.Single);
        }

        static void CopyDepth(GraphicsDevice Device, RenderTarget2D Copy)
        {
            // The depth cannot be read while it is bound for writing.
            Device.SetRenderTarget(null);
            if (Scene.MultiSampleCount > 1)
            {
                Device.SetComputeShader(CopyDepthSamplesShader);
                Device.SetComputeDepthTexture(1, Scene);
            }
            else
            {
                Device.SetComputeShader(CopyDepthShader);
                Device.SetComputeDepthTexture(0, Scene);
            }

            Device.SetComputeUnorderedTexture(0, Copy);
            Device.DispatchCompute((Scene.Width + 7) / 8, (Scene.Height + 7) / 8, 1);
            Device.UnbindCompute();
            Device.SetRenderTarget(Scene);
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Source = typeof(SceneShade).Assembly.GetManifestResourceStream(Name))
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

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        static void Ensure(GraphicsDevice Device)
        {
            int Width = Math.Max(1, Device.Viewport.Width);
            int Height = Math.Max(1, Device.Viewport.Height);
            int Samples;
            if (PictureOptions.Msaa)
            {
                Samples = 4;
            }
            else
            {
                Samples = 0;
            }
            if (Scene != null && !Scene.IsDisposed && Scene.GraphicsDevice == Device && Scene.Width == Width && Scene.Height == Height && SceneSampleRequest == Samples)
            {
                return;
            }
        
        
            if (Effect == null && !Failed)
            {
                try
                {
                    string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "SceneShade.mgfx");
                    if (!File.Exists(PathName))
                    {
                        throw new FileNotFoundException("Soft shade shader was not found.", PathName);
                    }
        
        
                    Effect = new Effect(Device, File.ReadAllBytes(PathName));
                    Quad = new[]
                    {
                        new VertexPositionTexture(new Vector3(-1f, 1f, 0f), new Vector2(0f, 0f)),
                        new VertexPositionTexture(new Vector3(1f, 1f, 0f), new Vector2(1f, 0f)),
                        new VertexPositionTexture(new Vector3(-1f, -1f, 0f), new Vector2(0f, 1f)),
                        new VertexPositionTexture(new Vector3(1f, -1f, 0f), new Vector2(1f, 1f)),
                    };
                }
                catch (Exception Ex)
                {
                    ReportFailure("Soft shade", Ex);
                }
            }
        
        
            if (Copy == null || Copy.GraphicsDevice != Device)
            {
                Copy = new SpriteBatch(Device);
            }
        
        
            Dispose(Scene);
            Dispose(Depth);
            Dispose(Occlusion);
            Dispose(Soft);
            Dispose(Rays);
            int HalfW = Math.Max(1, Width / 2);
            int HalfH = Math.Max(1, Height / 2);
            try
            {
                Scene = RenderTarget2D.CreateReadableDepth(Device, Width, Height, SurfaceFormat.Color, DepthFormat.Depth24, Samples, RenderTargetUsage.PreserveContents);
            }
            catch (Exception Ex)
            {
                Trace.TraceWarning("Life Sim renderer: MSAA scene target creation failed; using a non-MSAA target. " + Ex);
                PictureOptions.RenderDiagnostic = "MSAA unavailable; using a non-MSAA scene target.";
                Scene = RenderTarget2D.CreateReadableDepth(Device, Width, Height, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            }
        
        
            SceneSampleRequest = Samples;
        
            // Device depth approaches 1 at distance; half floats collapse distant
            // surfaces to the far plane and break AO and world reconstruction.
            Depth = new RenderTarget2D(Device, HalfW, HalfH, false, SurfaceFormat.Vector4, DepthFormat.Depth24);
            Occlusion = new RenderTarget2D(Device, HalfW, HalfH, false, SurfaceFormat.Color, DepthFormat.None);
            Soft = new RenderTarget2D(Device, HalfW, HalfH, false, SurfaceFormat.Color, DepthFormat.None);
            Rays = new RenderTarget2D(Device, HalfW, HalfH, false, SurfaceFormat.Color, DepthFormat.None);
        }

        static void Dispose(RenderTarget2D Target)
        {
            if (Target != null && !Target.IsDisposed)
            {
                Target.Dispose();
            }
        }

        static void ReportFailure(string Feature, Exception Ex)
        {
            Failed = true;
            PictureOptions.RenderDiagnostic = Feature + " failed: " + Ex.Message;
            Trace.TraceError("Life Sim renderer: " + Feature + " failed and was disabled. " + Ex);
            Trace.Flush();
        }
    }
}
