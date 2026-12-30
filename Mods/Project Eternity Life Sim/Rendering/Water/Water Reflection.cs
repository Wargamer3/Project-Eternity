using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One bounded planar capture per pane, shared by coplanar water surfaces.
    // Empty pixels retain alpha zero so off-screen geometry falls back to the sky.
    public static class WaterReflection
    {
        sealed class Capture
        {
            public RenderTarget2D Texture;
            public Matrix Transform;
            public double AnchorX, AnchorZ;
            public float Plane;
            public double Time = double.NegativeInfinity;
            // Whether some water of the pane showed it when the pane was last drawn.
            public bool IsShown;
        }
        static readonly Dictionary<object, Capture> Captures;
        static readonly object MainView;
        static readonly List<MapInfo> Nearby;
        static Capture Active;
        public const int MaximumMaps = 24;
        public const int MaximumTriangles = 65536;
        public const float Reach = 8192f;
        // The mirrored picture is stretched over the water: with fewer pixels, or hard edges, the reflection of a bank shows steps.
        const int LargestSide = 1024;
        const int EdgeSamples = 4;
        public static int DrawnMaps { get; private set; }
        public static int DrawnTriangles { get; private set; }
        public static bool Rendering { get; private set; }

        static WaterReflection()
        {
            Captures = new Dictionary<object, Capture>();
            MainView = new object();
            Nearby = new List<MapInfo>();
        }


        public static void Reset()
        {
            foreach (Capture ReflectionCapture in Captures.Values)
            {
                if (ReflectionCapture.Texture != null)
                {
                    ReflectionCapture.Texture.Dispose();
                }
            }
        
            Captures.Clear();
            Active = null;
        }

        static object GetKey(object Viewer)
        {
            if (Viewer != null)
            {
                return Viewer;
            }

            return MainView;
        }

        // Whether water mirrors the world in the pane of a viewer, as it was last drawn, and how high this water lies.
        public static bool IsMirrored(object Viewer, out float Level)
        {
            Level = 0f;
            if (!Captures.TryGetValue(GetKey(Viewer), out Capture ShownCapture) || !ShownCapture.IsShown)
            {
                return false;
            }

            Level = ShownCapture.Plane;
            return true;
        }

        public static Matrix ClippedProjection(Matrix View, Matrix Projection, float Level)
        {
            // D3D's near clip is z >= 0. Replace the projection's z column
            // with the water plane, keeping x/y/w unchanged for projective lookup.
            Vector4 Plane = Vector4.Transform(new Vector4(0, 1, 0, -Level), Matrix.Transpose(Matrix.Invert(View)));
            Vector4 Corner = Vector4.Transform(new Vector4(Math.Sign(Plane.X), Math.Sign(Plane.Y), 1, 1), Matrix.Invert(Projection));
            float Denominator = Vector4.Dot(Plane, Corner);
            if (Math.Abs(Denominator) < 0.00001f)
            {
                return Projection;
            }
        
            Vector4 C = Plane / Denominator;
            Projection.M13 = C.X;
            Projection.M23 = C.Y;
            Projection.M33 = C.Z;
            Projection.M43 = C.W;
            return Projection;
        }

        public static void Prepare(GraphicsDevice Device, object Viewer, Matrix View, Matrix Projection, IList<MapInfo> Maps)
        {
            Active = null;
            DrawnMaps = DrawnTriangles = 0;
            object Key = GetKey(Viewer);
            if (Captures.TryGetValue(Key, out Capture Item))
            {
                Item.IsShown = false;
            }

            if (Device == null || Maps == null)
            {
                return;
            }
        
            Vector3 Eye = Matrix.Invert(View).Translation;
            float Level = Ocean.Level, Best = float.MaxValue;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (MapInfo VisibleChunk in Maps)
            {
                HeightField Ground;

                if (VisibleChunk != null)
                {
                    Ground = VisibleChunk.Heights;
                }
                else
                {
                    Ground = null;
                }
                if (Ground == null)
                {
                    continue;
                }
        
                Vector3 Origin = ChunkOrigin.Near(VisibleChunk);
                float Width = (Ground.SamplesX - 1) * Ground.Spacing;
                float Length = (Ground.SamplesZ - 1) * Ground.Spacing;
                if (OceanReach.GetSeaIndices(VisibleChunk) != null && Sight.Intersects(new BoundingBox(Origin + new Vector3(0, Ocean.Level - 64, 0), Origin + new Vector3(Width, Ocean.Level + 64, Length))))
                {
                    float Distance = Vector2.DistanceSquared(new Vector2(Eye.X, Eye.Z), new Vector2(MathHelper.Clamp(Eye.X, Origin.X, Origin.X + Width), MathHelper.Clamp(Eye.Z, Origin.Z, Origin.Z + Length)));
                    if (Distance < Best)
                    {
                        Best = Distance;
                        Level = Ocean.Level;
                    }
                }
        
                if (VisibleChunk.Water == null)
                {
                    continue;
                }
        
                foreach (WaterVolume Water in VisibleChunk.Water)
                {
                    if (Water == null)
                    {
                        continue;
                    }
        
                    float Radius = Math.Max(Water.Radius, Water.Width) + Ground.Spacing;
                    Vector3 Min = Origin + new Vector3(Math.Min(Water.Start.X, Water.End.X) - Radius, Water.Start.Z - 4, Math.Min(Water.Start.Y, Water.End.Y) - Radius);
                    Vector3 Max = Origin + new Vector3(Math.Max(Water.Start.X, Water.End.X) + Radius, Math.Max(Water.Start.Z, Water.End.Z) + 4, Math.Max(Water.Start.Y, Water.End.Y) + Radius);
                    if (!Sight.Intersects(new BoundingBox(Min, Max)))
                    {
                        continue;
                    }
        
                    float Surface = Water.Start.Z;
                    float Distance = Vector2.DistanceSquared(new Vector2(Eye.X, Eye.Z), new Vector2(MathHelper.Clamp(Eye.X, Min.X, Max.X), MathHelper.Clamp(Eye.Z, Min.Z, Max.Z)));
                    if (Water.Course != null)
                    {
                        // A river goes down along its course: it mirrors at the level it has beside the eye.
                        float Away = Water.Course.Distance(new Vector2(Eye.X - Origin.X, Eye.Z - Origin.Z), out Surface, out _);
                        Away = Math.Max(0f, Away - Water.Width * 0.5f);
                        Distance = Away * Away;
                    }

                    if (Distance < Best)
                    {
                        Best = Distance;
                        Level = Surface;
                    }
                }
            }
        
            if (Best == float.MaxValue || Eye.Y <= Level + 1f || Best > Reach * Reach)
            {
                return;
            }
        
            if (Item == null)
            {
                // Seats are bounded; discard captures belonging to departed sessions.
                if (Captures.Count >= 4)
                {
                    Reset();
                }
        
                Captures[Key] = Item = new Capture();
            }
        
            int WidthPixels = Math.Max(32, Math.Min(LargestSide, Device.Viewport.Width / 2));
            int HeightPixels = Math.Max(32, (int)Math.Round(WidthPixels * Device.Viewport.Height / (float)Math.Max(1, Device.Viewport.Width)));
            HeightPixels = Math.Min(LargestSide, HeightPixels);
            double Now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            bool Resize = Item.Texture == null || Item.Texture.IsDisposed || Item.Texture.GraphicsDevice != Device || Item.Texture.Width != WidthPixels || Item.Texture.Height != HeightPixels;
            bool Moved = Item.AnchorX != WorldAnchor.X || Item.AnchorZ != WorldAnchor.Z || Math.Abs(Item.Plane - Level) > 0.1f;
            Active = Item;
            Item.IsShown = true;
            if (!Resize && !Moved && Now - Item.Time < 0.10)
            {
                return;
            }
        
            if (Resize)
            {
                if (Item.Texture != null)
                {
                    Item.Texture.Dispose();
                }
                Item.Texture = new RenderTarget2D(Device, WidthPixels, HeightPixels, false, SurfaceFormat.Color, DepthFormat.Depth24, EdgeSamples, RenderTargetUsage.PreserveContents);
            }
        
            RenderTargetBinding[] ArrayTargets = Device.GetRenderTargets();
            Viewport Pane = Device.Viewport;
            BlendState Blend = Device.BlendState;
            DepthStencilState Depth = Device.DepthStencilState;
            RasterizerState Raster = Device.RasterizerState;
            try
            {
                Rendering = true;
                float Near = Projection.M43 / Projection.M33;
                float Far = HorizonSheet.ReflectionFar;
                Projection.M33 = Far / (Near - Far);
                Projection.M43 = Near * Far / (Near - Far);
                Matrix Mirror = Matrix.CreateReflection(new Plane(Vector3.Up, -Level)) * View;
                Matrix Clip = ClippedProjection(Mirror, Projection, Level + 0.25f);
                Device.SetRenderTarget(Item.Texture);
                Device.Clear(new Color(SkyDraw.FogColor.X, SkyDraw.FogColor.Y, SkyDraw.FogColor.Z, 0f));
                int HorizonTriangles = HorizonSheet.DrawReflection(Device, Mirror, Clip);
                // As in the main view, loaded ground takes precedence over the
                // horizon approximation without z-fighting at overlapping shorelines.
                if (HorizonTriangles > 0)
                {
                    Device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
                }
        
                Nearby.Clear();
                foreach (MapInfo VisibleChunk in Maps)
                {
                    if ((VisibleChunk == null || VisibleChunk.Heights == null))
                    {
                        continue;
                    }
        
                    Vector3 Origin = ChunkOrigin.Near(VisibleChunk);
                    float X = MathHelper.Clamp(Eye.X, Origin.X, Origin.X + (VisibleChunk.Heights.SamplesX - 1) * VisibleChunk.Heights.Spacing);
                    float Z = MathHelper.Clamp(Eye.Z, Origin.Z, Origin.Z + (VisibleChunk.Heights.SamplesZ - 1) * VisibleChunk.Heights.Spacing);
                    if (Vector2.DistanceSquared(new Vector2(Eye.X, Eye.Z), new Vector2(X, Z)) <= Reach * Reach)
                    {
                        Nearby.Add(VisibleChunk);
                    }
                }
        
                Nearby.Sort((A, B) => Vector3.DistanceSquared(ChunkOrigin.Near(A), Eye).CompareTo(Vector3.DistanceSquared(ChunkOrigin.Near(B), Eye)));
                if (Nearby.Count > MaximumMaps)
                {
                    Nearby.RemoveRange(MaximumMaps, Nearby.Count - MaximumMaps);
                }
        
                HeightDraw.DrawReflection(Device, Nearby, Mirror, Clip, out int MapCount, out int Triangles, MaximumTriangles - HorizonTriangles);
                DrawnMaps = MapCount;
                DrawnTriangles = Triangles + HorizonTriangles;
                TownMass.DrawReflection(Device, Mirror, Clip, Eye, Reach);
                Item.Transform = Mirror * Projection;
                Item.Plane = Level;
                Item.AnchorX = WorldAnchor.X;
                Item.AnchorZ = WorldAnchor.Z;
                Item.Time = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            }
            catch (Exception Error)
            {
                Active = null;
                Trace.WriteLine("Water reflection: " + Error);
                PictureOptions.RenderDiagnostic = "Water reflection: " + Error.Message;
            }
            finally
            {
                Rendering = false;
                Device.SetRenderTargets(ArrayTargets);
                Device.Viewport = Pane;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.RasterizerState = Raster;
            }
        }

        public static void Apply(Effect Shader)
        {
            if (Shader.Parameters["ReflectionEnabled"] != null)
            {
                float Selectedvalue;

                if (Active != null && !Rendering)
                {
                    Selectedvalue = 1f;
                }
                else
                {
                    Selectedvalue = 0f;
                }

                Shader.Parameters["ReflectionEnabled"].SetValue(Selectedvalue);
            }
            if (Active == null || Rendering)
            {
                return;
            }
        
            if (Shader.Parameters["ReflectionMap"] != null)
            {
                Shader.Parameters["ReflectionMap"].SetValue(Active.Texture);
            }
            if (Shader.Parameters["ReflectionTransform"] != null)
            {
                Shader.Parameters["ReflectionTransform"].SetValue(Active.Transform);
            }
            if (Shader.Parameters["ReflectionLevel"] != null)
            {
                Shader.Parameters["ReflectionLevel"].SetValue(Active.Plane);
            }
        }
    }
}
