using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WaterDraw
    {
        public static float Time;

        static Effect Effect;
        static Texture2D Normal;
        static Texture2D Black;
        static Texture2D Caustics;
        static bool Failed;
        static DepthStencilState CoverDepth;
        static RasterizerState CoverRaster;
        static readonly Vector4[] RingUpload;
        static readonly Vector4[] WakeUpload;
        static readonly Dictionary<object, WaterCache> MeshCache;

        class WaterCache
        {
            public int Stamp;
            public List<WaterSheet> Sheets;
        }

        static WaterDraw()
        {
            RingUpload = new Vector4[8];
            WakeUpload = new Vector4[WaterTrails.SlotCount];
            MeshCache = new Dictionary<object, WaterCache>();
        }


        public static void AdvanceClock(float Dt)
        {
            Time += Dt;
            WaterTrails.Age(Time);
        }

        public static void All(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, IList<WaterVolume> Volumes, WaterVolume Preview, WaterTracks Tracks, Matrix View,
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

            DrawList(Device, SheetsFor(Volumes, Ground, Chunk), Tracks, View, Projection, Shift, Eye, false);
            if (Preview != null)
            {
                List<WaterVolume> ListGhost = new List<WaterVolume>();
                ListGhost.Add(Preview);
                DrawList(Device, WaterMesh.Build(ListGhost, Ground), null, View, Projection, Shift, Eye, true);
            }
        }

        static void DrawList(GraphicsDevice Device, List<WaterSheet> Sheets, WaterTracks Tracks, Matrix View, Matrix Projection, Vector3 Shift, Vector3 Eye, bool Ghost)
        {
            if (Sheets == null || Sheets.Count == 0)
            {
                return;
            }

            Matrix World = Matrix.CreateTranslation(Shift);
            int Rings = 0;
            int Wakes = 0;
            if (!Ghost)
            {
                Wakes = WaterTrails.Pack(new Vector2(Shift.X + (float)WorldAnchor.X, Shift.Z + (float)WorldAnchor.Z), WakeUpload);
            }

            if (Tracks != null && !Ghost)
            {
                Rings = PackRings(Tracks);
            }

            Effect.Parameters["World"].SetValue(World);
            Effect.Parameters["WorldViewProj"].SetValue(World * View * Projection);
            Effect.Parameters["EyePosition"].SetValue(Matrix.Invert(View).Translation);
            if (Effect.Parameters["PatternOrigin"] != null)
            {
                Effect.Parameters["PatternOrigin"].SetValue(new Vector2(Shift.X + (float)WorldAnchor.X, Shift.Z + (float)WorldAnchor.Z));
            }
            SetColor("SunDir", SkyDraw.SunDirection);
            SetColor("SunColor", SkyDraw.SunTint);
            SetColor("FogColor", SkyDraw.FogColor);
            SetColor("Zenith", SkyDraw.ZenithColor);
            ApplyMaterials(Effect);
            LifeSimRenderResources.Get(Effect.GraphicsDevice).Shadows.Apply(Effect);

            LampGlow.Apply(Effect);
            WaterReflection.Apply(Effect);

            Effect.Parameters["Time"].SetValue(Time);
            EffectParameter Clouds = Effect.Parameters["Cloud"];
            if (Clouds != null)
            {
                Clouds.SetValue(SkyDraw.Cover);
            }

            EffectParameter CloudClock = Effect.Parameters["CloudTime"];
            if (CloudClock != null)
            {
                CloudClock.SetValue(SkyDraw.CloudClock);
            }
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
            Effect.Parameters["WakeCount"].SetValue(Wakes);
            Effect.Parameters["Rings"].SetValue(RingUpload);
            Effect.Parameters["Wakes"].SetValue(WakeUpload);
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

                    Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Surface.Vertices, 0, Surface.Vertices.Length, Surface.Indices, 0, Surface.Indices.Length / 3, WaterVertex.Declaration);
                }
            }
        }

        static List<WaterSheet> SheetsFor(IList<WaterVolume> Volumes, HeightField Ground, MapInfo Chunk)
        {
            if (Volumes == null || Volumes.Count == 0)
            {
                return new List<WaterSheet>();
            }

            int StampAdjustment;

            if (Ground == null)
            {
                StampAdjustment = 0;
            }
            else
            {
                StampAdjustment = Ground.Revision * 17;
            }

            int Stamp = VolumeStamp(Volumes) ^ (StampAdjustment) ^ NeighborStamp(Chunk);
            WaterCache Cached;
            if (MeshCache.TryGetValue(Volumes, out Cached) && Cached.Stamp == Stamp)
            {
                return Cached.Sheets;
            }

            List<WaterVolume> ListDrawn = new List<WaterVolume>(Volumes.Count);
            for (int V = 0; V < Volumes.Count; V++)
            {
                if (Volumes[V] != null)
                {
                    ListDrawn.Add(Volumes[V]);
                }
            }

            Cached = new WaterCache();
            Cached.Stamp = Stamp;
            Cached.Sheets = WaterMesh.Build(ListDrawn, Ground, Chunk);
            MeshCache[Volumes] = Cached;
            return Cached.Sheets;
        }

        static int NeighborStamp(MapInfo Chunk)
        {
            if (Chunk == null)
            {
                return 0;
            }

            unchecked
            {
                int Hash = 17;
                Hash = MixNeighbor(Hash, Chunk, 1, 0);
                Hash = MixNeighbor(Hash, Chunk, -1, 0);
                Hash = MixNeighbor(Hash, Chunk, 0, 1);
                Hash = MixNeighbor(Hash, Chunk, 0, -1);
                return Hash;
            }
        }

        static int MixNeighbor(int Hash, MapInfo Chunk, int DX, int DZ)
        {
            MapInfo Other;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Chunk.ChunkX + DX, Chunk.ChunkZ + DZ), out Other))
            {
                return Hash * 31;
            }

            int HashAdjustment;

            if (Other.Water == null)
            {
                HashAdjustment = 0;
            }
            else
            {
                HashAdjustment = Other.Water.Count;
            }

            Hash = Hash * 31 + (HashAdjustment);
            int HashAdjustment2;

            if (Other.Heights == null)
            {
                HashAdjustment2 = 0;
            }
            else
            {
                HashAdjustment2 = Other.Heights.Revision;
            }

            Hash = Hash * 31 + (HashAdjustment2);
            return Hash;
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

                    Hash = Hash * 31 + (int)Volume.Kind;
                    Hash = Hash * 31 + (int)(Volume.Start.X * 8f);
                    Hash = Hash * 31 + (int)(Volume.Start.Y * 8f);
                    Hash = Hash * 31 + (int)(Volume.Start.Z * 8f);
                    Hash = Hash * 31 + (int)(Volume.End.X * 8f);
                    Hash = Hash * 31 + (int)(Volume.End.Y * 8f);
                    Hash = Hash * 31 + (int)(Volume.End.Z * 8f);
                    Hash = Hash * 31 + (int)(Volume.Width * 8f);
                    Hash = Hash * 31 + (int)(Volume.Radius * 8f);
                    int HashAdjustment3;

                    if (Volume.LakeCells == null)
                    {
                        HashAdjustment3 = 0;
                    }
                    else
                    {
                        HashAdjustment3 = Volume.LakeCells.Length;
                    }

                    Hash = Hash * 31 + (HashAdjustment3);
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
            if (Normal != null)
            {
                if (Shader.Parameters["WaterNormal"] != null)
                {
                    Shader.Parameters["WaterNormal"].SetValue(Normal);
                }
            }
        
            if (Caustics != null)
            {
                if (Shader.Parameters["CausticMap"] != null)
                {
                    Shader.Parameters["CausticMap"].SetValue(Caustics);
                }
            }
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
            CoverRaster.DepthBias = -0.0002f;
        }

        public static void Warm(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content)
        {
            Ensure(Device, Content);
        }

        static void Ensure(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content)
        {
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
                    Effect = Content.Load<Effect>("Shaders/Water Surface");
                }
        
                Normal = TerrainMaterials.LoadTexture(Device, "Water0236normal");
                Caustics = TerrainMaterials.LoadTexture(Device, "Caustics/caustics_atlas_noalpha");
                if (Normal == null)
                {
                    Normal = new Texture2D(Device, 1, 1);
                    Normal.SetData(new[] { new Color(128, 128, 255) });
                }
        
                if (Caustics == null)
                {
                    Black = new Texture2D(Device, 1, 1);
                    Black.SetData(new[] { Color.Black });
                    Caustics = Black;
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
                ProjectEternity.GameScreens.PictureOptions.RenderDiagnostic = "Water materials: " + Error.Message;
            }
        }
    }
}
