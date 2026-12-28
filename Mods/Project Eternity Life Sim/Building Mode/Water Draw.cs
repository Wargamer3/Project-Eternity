using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WaterDraw
    {
        public static float Time;

        static GraphicsDevice WaterDevice;
        static Effect Effect;
        static bool Failed;
        // The surface keeps its place on the screen but its depth is taken at this share of its distance, so what lies level with it does not flicker
        // through, and what stands in front of it still hides it however far they are.
        const float DepthShare = 0.998f;
        static DepthStencilState CoverDepth;
        static RasterizerState CoverRaster;
        static readonly Vector4[] RingUpload;
        static readonly ConditionalWeakTable<object, WaterCache> MeshCache;

        class WaterCache
        {
            public int Stamp;
            public HeightField Ground;
            public List<WaterSheet> Sheets;

            public void ReleaseBuffers()
            {
                foreach (WaterSheet CachedSheet in Sheets)
                {
                    CachedSheet.ReleaseBuffers();
                }
            }
        }

        static WaterDraw()
        {
            RingUpload = new Vector4[8];
            MeshCache = new ConditionalWeakTable<object, WaterCache>();
        }


        public static void AdvanceClock(float Dt)
        {
            Time += Dt;
            WaterTrails.Age(Time);
        }

        public static void All(GraphicsDevice Device, ContentManager Content, IList<WaterVolume> Volumes, WaterVolume Preview, WaterTracks Tracks, Matrix View,
            Matrix Projection, Vector3 Shift, Vector3 Eye, HeightField Ground, MapInfo Chunk = null)
        {
            if (Device == null)
            {
                return;
            }

            Ensure(Device, Content);
            if (Failed || Effect == null)
            {
                return;
            }

            LifeSimRenderResources Resources;
            if (Content == null)
            {
                Resources = LifeSimRenderResources.Get(Device);
            }
            else
            {
                Resources = LifeSimRenderResources.Get(Device, Content);
            }
            DrawList(Device, Resources, SheetsFor(Volumes, Ground, Chunk), Tracks, View, Projection, Shift, Eye, false);
            if (Preview != null)
            {
                List<WaterVolume> ListGhost = new List<WaterVolume>();
                ListGhost.Add(Preview);
                DrawList(Device, Resources, WaterMesh.Build(ListGhost, Ground), null, View, Projection, Shift, Eye, true);
            }
        }

        static void DrawList(GraphicsDevice Device, LifeSimRenderResources Resources, List<WaterSheet> Sheets, WaterTracks Tracks, Matrix View, Matrix Projection, Vector3 Shift, Vector3 Eye, bool Ghost)
        {
            if (Sheets == null || Sheets.Count == 0)
            {
                return;
            }

            Matrix World = Matrix.CreateTranslation(Shift);
            int Rings = 0;
            if (Tracks != null && !Ghost)
            {
                Rings = PackRings(Tracks);
            }

            Effect.Parameters["World"].SetValue(World);
            Effect.Parameters["WorldViewProj"].SetValue(World * View * Matrix.CreateScale(DepthShare) * Projection);
            Effect.Parameters["EyePosition"].SetValue(Matrix.Invert(View).Translation);
            if (Effect.Parameters["PatternOrigin"] != null)
            {
                Effect.Parameters["PatternOrigin"].SetValue(new Vector2(Shift.X + (float)WorldAnchor.X, Shift.Z + (float)WorldAnchor.Z));
            }
            SetColor("SunDir", SkyDraw.SunDirection);
            SetColor("NightKey", SkyDraw.NightKeyDirection);
            SetColor("SunColor", SkyDraw.SunTint);
            SetColor("FogColor", SkyDraw.FogColor);
            SetColor("Zenith", SkyDraw.ZenithColor);
            SetColor("SkyLight", SkyDraw.SkyAmbient + SkyDraw.FillColor);
            SetColor("SunLight", SkyDraw.KeyColor);
            ApplyMaterials(Effect, Resources);
            Resources.Shadows.Apply(Effect);

            LampGlow.Apply(Effect);
            WaterReflection.Apply(Effect);

            Effect.Parameters["Time"].SetValue(Time);
            float Selectedvalue;

            if (Ghost)
            {
                Selectedvalue = 0.45f;
            }
            else
            {
                Selectedvalue = 1f;
            }

            Effect.Parameters["Ghost"].SetValue(Selectedvalue);
            Effect.Parameters["RingCount"].SetValue(Rings);
            Effect.Parameters["Rings"].SetValue(RingUpload);
            if (Ghost)
            {
                WakeMap.Clear(Effect);
            }
            else
            {
                WakeMap.Apply(Effect, new Vector2(Shift.X + (float)WorldAnchor.X, Shift.Z + (float)WorldAnchor.Z));
            }

            Effect.Parameters["Sizes"].SetValue(OceanField.Sizes);
            Effect.Parameters["RippleMid"].SetValue(OceanField.Mid);
            Effect.Parameters["RippleNear"].SetValue(OceanField.Near);
            Effect.Parameters["RippleShare"].SetValue(OceanField.GetLakeRippleShare());
            CoverStates();
            Device.BlendState = BlendState.NonPremultiplied;
            Device.SamplerStates[0] = SamplerState.LinearClamp;
            Device.SamplerStates[1] = SamplerState.LinearClamp;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.BlendState = BlendState.NonPremultiplied;
                Device.DepthStencilState = CoverDepth;
                Device.RasterizerState = CoverRaster;
                for (int S = 0; S < Sheets.Count; S++)
                {
                    WaterSheet Surface = Sheets[S];
                    if (Surface.Vertices.Length == 0 || Surface.Indices.Length < 3)
                    {
                        continue;
                    }

                    if (Ghost)
                    {
                        Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Surface.Vertices, 0, Surface.Vertices.Length, Surface.Indices, 0, Surface.Indices.Length / 3, WaterVertex.Declaration);
                    }
                    else
                    {
                        Surface.DrawBuffered(Device);
                    }
                }
            }
        }

        static List<WaterSheet> SheetsFor(IList<WaterVolume> Volumes, HeightField Ground, MapInfo Chunk)
        {
            if (Volumes == null || Volumes.Count == 0)
            {
                Forget(Volumes);
                return null;
            }

            int Stamp = SurfaceStamp(Volumes, Ground);
            WaterCache Cached;
            if (MeshCache.TryGetValue(Volumes, out Cached) && Cached.Stamp == Stamp && Cached.Ground == Ground)
            {
                return Cached.Sheets;
            }

            List<WaterSheet> ListSheets = WaterMesh.Build(Volumes, Ground, Chunk);
            StorePrepared(Volumes, Ground, ListSheets);
            return ListSheets;
        }

        internal static void StorePrepared(IList<WaterVolume> Volumes, HeightField Ground, List<WaterSheet> ListSheets)
        {
            Forget(Volumes);
            if (Volumes.Count > 0)
            {
                WaterCache Prepared = new WaterCache();
                Prepared.Ground = Ground;
                Prepared.Stamp = SurfaceStamp(Volumes, Ground);
                Prepared.Sheets = ListSheets;
                MeshCache.Add(Volumes, Prepared);
            }
        }

        internal static void Forget(IList<WaterVolume> Volumes)
        {
            if (Volumes != null && MeshCache.TryGetValue(Volumes, out WaterCache CachedWater))
            {
                CachedWater.ReleaseBuffers();
                MeshCache.Remove(Volumes);
            }
        }

        internal static void ClearMeshes()
        {
            ReleaseMeshBuffers();
            MeshCache.Clear();
        }

        static void ReleaseMeshBuffers()
        {
            foreach (KeyValuePair<object, WaterCache> CachedWater in MeshCache)
            {
                CachedWater.Value.ReleaseBuffers();
            }
        }

        static int SurfaceStamp(IList<WaterVolume> Volumes, HeightField Ground)
        {
            int Stamp = VolumeStamp(Volumes);
            if (Ground != null)
            {
                Stamp ^= Ground.SurfaceRevision * 17;
            }
            return Stamp;
        }

        static int VolumeStamp(IList<WaterVolume> Volumes)
        {
            unchecked
            {
                int Hash = Volumes.Count * 397;
                for (int V = 0; V < Volumes.Count; V++)
                {
                    WaterVolume Volume = Volumes[V];
                    if (Volume == null)
                    {
                        continue;
                    }

                    Hash = Hash * 31 + Volume.Kind.GetHashCode();
                    Hash = Hash * 31 + Volume.Look.GetHashCode();
                    Hash = Hash * 31 + Volume.Start.GetHashCode();
                    Hash = Hash * 31 + Volume.End.GetHashCode();
                    Hash = Hash * 31 + Volume.Width.GetHashCode();
                    Hash = Hash * 31 + Volume.Radius.GetHashCode();
                    Hash = Hash * 31 + Volume.Depth.GetHashCode();
                    Hash = Hash * 31 + Volume.Speed.GetHashCode();
                    Hash = Hash * 31 + Volume.Cell.GetHashCode();
                    if (Volume.Course != null)
                    {
                        Hash = Hash * 31 + Volume.Course.Id.GetHashCode();
                    }
                    if (Volume.LakeCells != null)
                    {
                        Hash = Hash * 31 + RuntimeHelpers.GetHashCode(Volume.LakeCells);
                    }
                }

                return Hash;
            }
        }

        static int PackRings(WaterTracks Tracks)
        {
            int Count = Math.Min(8, Tracks.Rings.Count);
            for (int R = 0; R < 8; R++)
            {
                if (R >= Count)
                {
                    RingUpload[R] = Vector4.Zero;
                    continue;
                }

                WaterRing Ring = Tracks.Rings[Tracks.Rings.Count - Count + R];
                float Age = WaterDraw.Time - Ring.Born;
                if (Age >= WaterPlace.RingLife)
                {
                    RingUpload[R] = Vector4.Zero;
                    continue;
                }

                float Radius = 6f + Age * 28f;
                float Fade = MathHelper.Clamp(1f - Age / WaterPlace.RingLife, 0f, 1f);
                RingUpload[R] = new Vector4(Ring.Center.X, Ring.Center.Y, Radius, Ring.Strength * Fade * 4f);
            }

            return Count;
        }

        public static void ApplyMaterials(Effect Shader)
        {
            ApplyMaterials(Shader, LifeSimRenderResources.Get(Shader.GraphicsDevice));
        }

        private static void ApplyMaterials(Effect Shader, LifeSimRenderResources Resources)
        {
            EffectParameter NormalMap = Shader.Parameters["WaterNormal"];
            if (NormalMap != null)
            {
                NormalMap.SetValue(Resources.GetSurfaceTexture("Water0236normal", new Color(128, 128, 255)));
            }

            EffectParameter CausticMap = Shader.Parameters["CausticMap"];
            if (CausticMap != null)
            {
                CausticMap.SetValue(Resources.GetSurfaceTexture("Caustics/caustics_atlas_noalpha", Color.Black));
            }

            Shader.Parameters["WashMap"].SetValue(Resources.GetSurfaceTexture("Water/Wake Froth", Color.White));
        }

        static void SetMap(string Name, Texture2D Map)
        {
            EffectParameter Parameter = Effect.Parameters[Name];
            if (Parameter != null && Map != null)
            {
                Parameter.SetValue(Map);
            }
        }

        static void SetColor(string Name, Vector3 Value)
        {
            EffectParameter Parameter = Effect.Parameters[Name];
            if (Parameter != null)
            {
                Parameter.SetValue(Value);
            }
        }

        static void CoverStates()
        {
            if (CoverDepth != null)
            {
                return;
            }

            CoverDepth = new DepthStencilState();
            CoverDepth.DepthBufferEnable = true;
            CoverDepth.DepthBufferWriteEnable = true;
            CoverDepth.DepthBufferFunction = CompareFunction.Less;
            CoverRaster = new RasterizerState();
            CoverRaster.CullMode = CullMode.None;
        }

        public static void Warm(GraphicsDevice Device, ContentManager Content)
        {
            Ensure(Device, Content);
            if (Content != null && Effect != null)
            {
                ApplyMaterials(Effect, LifeSimRenderResources.Get(Device, Content));
                CoverStates();
            }
        }

        static void ReleaseDevice(object Sender, EventArgs Arguments)
        {
            WaterDevice.DeviceResetting -= ReleaseDevice;
            WaterDevice.Disposing -= ReleaseDevice;
            WaterDevice = null;
            ReleaseMeshBuffers();
            if (Effect != null)
            {
                Effect.Dispose();
                Effect = null;
            }
            if (CoverDepth != null)
            {
                CoverDepth.Dispose();
                CoverDepth = null;
                CoverRaster.Dispose();
                CoverRaster = null;
            }
            Failed = false;
        }

        static void Ensure(GraphicsDevice Device, ContentManager Content)
        {
            if (WaterDevice != Device)
            {
                if (WaterDevice != null)
                {
                    ReleaseDevice(WaterDevice, EventArgs.Empty);
                }
                WaterDevice = Device;
                WaterDevice.Disposing += ReleaseDevice;
                WaterDevice.DeviceResetting += ReleaseDevice;
            }
            if (Failed || Effect != null)
            {
                return;
            }
        
        
            try
            {
                string Shader = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "WaterSurface.mgfx");
                if (File.Exists(Shader))
                {
                    Effect = new Effect(Device, File.ReadAllBytes(Shader));
                }
        
                if (Content != null && Effect == null)
                {
                    Effect = Content.Load<Effect>("Shaders/Water Surface").Clone();
                }
        
                if (Effect == null)
                {
                    Failed = true;
                }
            }
            catch (Exception Error)
            {
                Failed = true;
                System.Diagnostics.Trace.TraceError("Life Sim water materials: " + Error);
                PictureOptions.RenderDiagnostic = "Water materials: " + Error.Message;
            }
        }
    }
}
