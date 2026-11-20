using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterShadow : IDisposable
    {
        public const int Count = 3;
        private readonly Microsoft.Xna.Framework.Content.ContentManager Content;
        // Camera, body, and this map are in world units. The orbit stops near 100, so the slices stay in that scale.
        public bool Cast;
        public Matrix CameraView = Matrix.Identity;
        public Vector4 Split;
        public readonly Matrix[] CascadeViewProj;
        public readonly Texture2D[] Cascade;

        // The near cascade, for anything that still reads a single map.
        public Matrix ViewProj = Matrix.Identity;
        public Texture2D Map;

        // Near map at 480p. Taller screens scale it so a shadow texel stays about one screen pixel. Farther slices stay smaller.
        readonly int[] Sizes;
        Vector4 Texel;

        Effect Effect;
        readonly RenderTarget2D[] Target;
        Texture2D Open;
        bool Failed;

        Vector3 LitSun = Vector3.Up;

        public CharacterShadow(Microsoft.Xna.Framework.Content.ContentManager Content)
        {
            this.Content = Content;
            Split = new Vector4(160f, 640f, 2560f, 24f);
            CascadeViewProj = new Matrix[Count];
            Cascade = new Texture2D[Count];
            Sizes = new int[]
            {
                1024,
                512,
                256
            };
            Texel = new Vector4(1f / 1024f, 1f / 512f, 1f / 256f, 0f);
            Target = new RenderTarget2D[Count];
        }


        public void Render(GraphicsDevice Device, PlaySession Session, NavMapGameManager World, Camera3D Camera)
        {
            Cast = false;
            if (Device == null)
            {
                return;
            }
        
        
            if (Camera != null)
            {
                CameraView = Camera.View;
            }
        
            if (PictureOptions.ShadowCascades <= 0)
            {
                return;
            }
        
        
            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }
        
        
            PlayerCharacter Who;
            if (Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Session.Controlled;
            }
            bool Body = Who != null && Who.Animation.BodyModel != null && !Who.Life.Away.Busy;
            bool HasCamera = Camera != null && Math.Abs(Camera.Projection.M22) > 0.01f;
            if (!Body && !HasCamera)
            {
                return;
            }
        
        
            if (PictureOptions.ShadowCascades <= 0)
            {
                return;
            }
        
        
            Vector3 Sun = SkyDraw.KeyDirection;
            if (Sun.Y < 0.25f)
            {
                Sun.Y = 0.25f;
            }
        
        
            if (Sun.LengthSquared() < 0.0001f)
            {
                Sun = Vector3.Up;
            }
        
        
            Sun.Normalize();
            LitSun = Sun;
            Vector3 Up;
            if (Math.Abs(Vector3.Dot(Sun, Vector3.Up)) > 0.95f)
            {
                Up = Vector3.Forward;
            }
            else
            {
                Up = Vector3.Up;
            }
            Vector3 Focus = Vector3.Zero;
            Matrix BodyWorld = Matrix.Identity;
            if (Body)
            {
                MapInfo Here;
                if (Who.SharedMapContex == null)
                {
                    Here = null;
                }
                else
                {
                    Here = Who.SharedMapContex.CurrentMapInfo;
                }
                BodyWorld = Who.Rendering.GetBodyWorld(ChunkOrigin.Near(Here));
                Focus = BodyWorld.Translation;
            }
            else
            {
                Focus = WorldAnchor.Render(Camera.CameraPosition3D);
            }
        
        
            Matrix View;
            if (HasCamera)
            {
                View = Camera.View;
            }
            else
            {
                View = Matrix.CreateLookAt(Focus + new Vector3(0f, 8f, -12f), Focus, Vector3.Up);
            }
            Viewport Pane = Device.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1.6f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            float Depth = -Vector3.Transform(Focus, View).Z;
            if (HasCamera)
            {
                float Look = -Vector3.Transform(WorldAnchor.Render(Camera.LookAtTarget), View).Z;
                if (Look > 8f && (Depth < 8f || Look < Depth))
                {
                    Depth = Look;
                }
            }
        
        
            if (Depth < 8f)
            {
                Depth = 8f;
            }
        
        
            FitMaps(Device, Pane.Height);
            if (Target[0] == null)
            {
                return;
            }
        
        
            Place(Projection, Pane, Depth);
            float Ground;
            if (Body)
            {
                Ground = Focus.Y;
            }
            else
 if (HasCamera)
                {
                    Ground = Camera.LookAtTarget.Y;
                }
                else
                {
                    Ground = Focus.Y;
                }
            CameraView = View;
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            int Limit = PictureOptions.ShadowCascades;
            for (int C = 0; C < Count; C++)
            {
                if (C >= Limit)
                {
                    CascadeViewProj[C] = CascadeViewProj[0];
                    continue;
                }
        
        
                Matrix LightView;
                Matrix LightProjection;
                float Radius;
                Vector3 Center;
                Fit(C, View, Projection, Sun, Up, Focus, Ground, out LightView, out LightProjection, out Radius, out Center);
                CascadeViewProj[C] = LightView * LightProjection;
                Device.SetRenderTarget(Target[C]);
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                if (Body)
                {
                    Who.Animation.BodyModel.DrawDepth(Effect, LightView, LightProjection, BodyWorld);
                }
        
        
                DrawPeople(World, Who, Center, Radius, LightView, LightProjection);
                if (World != null && World.UpdatedMaps != null)
                {
                    BoundingFrustum LightSight = new BoundingFrustum(LightView * LightProjection);
                    foreach (MapInfo Info in World.UpdatedMaps)
                    {
                        HeightField Field = Info.Heights;
                        if (Field == null)
                        {
                            continue;
                        }
        
                        Vector3 Shift = ChunkOrigin.Near(Info);
                        BoundingBox Bounds = new BoundingBox(Shift + new Vector3(0f, Field.MinimumHeight, 0f), Shift + new Vector3((Field.SamplesX - 1) * Field.Spacing, Field.MaximumHeight, (Field.SamplesZ - 1) * Field.Spacing));
                        if (LightSight.Intersects(Bounds))
                        {
                            HeightDraw.DrawDepth(Device, Info, LightView, LightProjection);
                        }
                    }
                }
        
                TownMass.DrawDepth(Device, Effect, LightView, LightProjection);
                float TreeReach = PictureOptions.TreeCanopyReach;
                float TreeRadius;
                if (TreeReach > 0f && TreeReach < Radius)
                {
                    TreeRadius = TreeReach;
                }
                else
                {
                    TreeRadius = Radius;
                }
                IList<MapInfo> ListSelectedMaps;

                if (World == null)
                {
                    ListSelectedMaps = null;
                }
                else
                {
                    ListSelectedMaps = World.UpdatedMaps;
                }

                ForestScatter.DrawShadows(Effect, ListSelectedMaps, LightView, LightProjection, Center, TreeRadius, true, false, PictureOptions.CastsTreeCanopy(C));
            }
        
        
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            for (int C = 0; C < Count; C++)
            {
                if (C < Limit)
                {
                    Cascade[C] = Target[C];
                }
                else
                {
                    Cascade[C] = Open;
                }
            }
        
        
            ViewProj = CascadeViewProj[0];
            Map = Target[0];
            if (Limit == 1)
            {
                Split.X = 100000f;
                Split.Y = 100000f;
            }
        
            Cast = true;
        }

        // Fills the same cascades from dungeon walls, props, and bodies. Draw is called once per slice.
        public void CastScene(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Focus, Vector3 Sun, int Cascades, Action<Effect, Matrix, Matrix> Draw)
        {
            Cast = false;
            if (Device == null || Draw == null || Cascades <= 0)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }

            if (Sun.Y < 0.25f)
            {
                Sun.Y = 0.25f;
            }

            if (Sun.LengthSquared() < 0.0001f)
            {
                Sun = Vector3.Up;
            }

            Sun.Normalize();
            LitSun = Sun;
            Vector3 Up;
            if (Math.Abs(Vector3.Dot(Sun, Vector3.Up)) > 0.95f)
            {
                Up = Vector3.Forward;
            }
            else
            {
                Up = Vector3.Up;
            }
            Viewport Pane = Device.Viewport;
            float Depth = -Vector3.Transform(Focus, View).Z;
            if (Depth < 8f)
            {
                Depth = 8f;
            }

            FitMaps(Device, Pane.Height);
            if (Target[0] == null)
            {
                return;
            }

            Place(Projection, Pane, Depth);
            CameraView = View;
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            int Limit;
            if (Cascades > Count)
            {
                Limit = Count;
            }
            else
            {
                Limit = Cascades;
            }
            for (int T = 0; T < Count; T++)
            {
                if (T >= Limit)
                {
                    Device.SetRenderTarget(Target[T]);
                    Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                    CascadeViewProj[T] = CascadeViewProj[0];
                    continue;
                }

                Matrix LightView;
                Matrix LightProjection;
                float Radius;
                Vector3 Center;
                Fit(T, View, Projection, Sun, Up, Focus, Focus.Y, out LightView, out LightProjection, out Radius, out Center);
                CascadeViewProj[T] = LightView * LightProjection;
                Device.SetRenderTarget(Target[T]);
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                Draw(Effect, LightView, LightProjection);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            for (int C = 0; C < Count; C++)
            {
                Cascade[C] = Target[C];
            }

            ViewProj = CascadeViewProj[0];
            Map = Target[0];
            if (Cascades < Count)
            {
                Split.X = 100000f;
            }

            Cast = true;
        }

        // One perspective map from a dungeon flame. The light sits in the room, so the ceiling is behind the camera instead of covering the floor.
        public void CastSpot(GraphicsDevice Device, Matrix View, Vector3 Flame, Vector3 Focus, float Reach, Action<Effect, Matrix, Matrix> Draw)
        {
            Cast = false;
            CameraView = View;
            if (PictureOptions.ShadowCascades <= 0)
            {
                return;
            }
        
            if (Device == null || Draw == null)
            {
                return;
            }
        
        
            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }
        
        
            FitMaps(Device, Device.Viewport.Height);
            if (Target[0] == null)
            {
                return;
            }
        
        
            Vector3 ToFeet = Focus - Flame;
            ToFeet.Y = Math.Min(ToFeet.Y, -1f);
            if (ToFeet.LengthSquared() < 1f)
            {
                ToFeet = new Vector3(0f, -1f, 0.25f);
            }
        
        
            float Gap = ToFeet.Length();
            Vector3 Dir = ToFeet / Gap;
            float Step = Math.Min(3.5f, Gap * 0.3f);
            Vector3 From = Flame + Dir * Step;
            Vector3 Aim = new Vector3(Focus.X, Focus.Y + 1f, Focus.Z) + new Vector3(Dir.X, 0f, Dir.Z) * 10f;
            Vector3 Up;
            if (Math.Abs(Dir.Y) > 0.92f)
            {
                Up = Vector3.Forward;
            }
            else
            {
                Up = Vector3.Up;
            }
            Matrix LightView = Matrix.CreateLookAt(From, Aim, Up);
            float Far = Math.Max(Reach, 48f);
            Matrix LightProjection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(120f), 1f, 0.8f, Far);
            LitSun = -Dir;
            CameraView = View;
            Split = new Vector4(100000f, 100000f, 100000f, 32f);
            CascadeViewProj[0] = LightView * LightProjection;
            for (int C = 1; C < Count; C++)
            {
                CascadeViewProj[C] = CascadeViewProj[0];
            }
        
        
            Viewport Pane = Device.Viewport;
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            DepthStencilState Depth = Device.DepthStencilState;
            BlendState Blend = Device.BlendState;
            RasterizerState Cull = Device.RasterizerState;
            try
            {
                Device.SetRenderTarget(Target[0]);
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                Device.DepthStencilState = DepthStencilState.Default;
                Device.BlendState = BlendState.Opaque;
                Device.RasterizerState = RasterizerState.CullNone;
                Draw(Effect, LightView, LightProjection);
            }
            finally
            {
                Device.SetRenderTargets(ArrayPrevious);
                Device.Viewport = Pane;
                Device.DepthStencilState = Depth;
                Device.BlendState = Blend;
                Device.RasterizerState = Cull;
            }
        
            // All slots refer to the one candle map; the dungeon has one light view.
            for (int C = 0; C < Count; C++)
            {
                Cascade[C] = Target[0];
            }
        
        
            ViewProj = CascadeViewProj[0];
            Map = Target[0];
            Cast = true;
        }

        public void DrawSceneDepth(GraphicsDevice Device, Action<Effect> Draw)
        {
            Ensure(Device);
            if (!Failed && Effect != null)
            {
                Draw(Effect);
            }
        }

        public void Apply(Effect Shade)
        {
            if (Shade == null)
            {
                return;
            }

            EnsureOpen(Shade.GraphicsDevice);
            Set(Shade, "SceneEye", Matrix.Invert(CameraView).Translation);
            Set(Shade, "FogColor", SkyDraw.FogColor);
            Set(Shade, "FogStart", SkyDraw.FogStart);
            Set(Shade, "FogSpan", SkyDraw.FogSpan);
            float SelectedValue;

            if (Cast)
            {
                SelectedValue = 1f;
            }
            else
            {
                SelectedValue = 0f;
            }

            Set(Shade, "CascadeCast", SelectedValue);
            Set(Shade, "CameraView", CameraView);
            Set(Shade, "CascadeSplit", Split);
            Set(Shade, "CascadeTexel", Texel);
            for (int C = 0; C < Count; C++)
            {
                string Index = C.ToString();
                Set(Shade, "CascadeView" + Index, CascadeViewProj[C]);
                EffectParameter Texture = Shade.Parameters["Cascade" + Index];
                if (Texture != null)
                {
                    Texture2D Selectedvalue;

                    if (Cascade[C] != null)
                    {
                        Selectedvalue = Cascade[C];
                    }
                    else
                    {
                        Selectedvalue = Open;
                    }

                    Texture.SetValue(Selectedvalue);
                }
            }

            float SelectedValue2;

            if (Cast)
            {
                SelectedValue2 = 1f;
            }
            else
            {
                SelectedValue2 = 0f;
            }

            Set(Shade, "ShadowCast", SelectedValue2);
            Set(Shade, "ShadowViewProj", ViewProj);
            EffectParameter Near = Shade.Parameters["ShadowMap"];
            if (Near != null)
            {
                Texture2D Selectedvalue2;

                if (Map != null)
                {
                    Selectedvalue2 = Map;
                }
                else
                {
                    Selectedvalue2 = Open;
                }

                Near.SetValue(Selectedvalue2);
            }

        }

        // An unbound shadow map samples as zero, which the comparison reads as fully shadowed.
        void EnsureOpen(GraphicsDevice Device)
        {
            if (Open != null || Device == null)
            {
                return;
            }

            Open = new Texture2D(Device, 1, 1, false, SurfaceFormat.Single);
            Open.SetData(new[] { 1f });
        }

        public void ApplyBody(Effect Shade)
        {
            Apply(Shade);
            LampGlow.Apply(Shade);
            float SelectedValue3;

            if (DungeonGlow.Indoor)
            {
                SelectedValue3 = 0f;
            }
            else
            {
                SelectedValue3 = 1f;
            }

            Set(Shade, "FogEnabled", SelectedValue3);
            if (DungeonGlow.Indoor)
            {
                if (Shade.Parameters["LampCount"] != null)
                {
                    Shade.Parameters["LampCount"].SetValue(0);
                }
            }
        
            Set(Shade, "CascadeSun", LitSun);
            float SelectedValue4;

            if (DungeonGlow.Dark)
            {
                SelectedValue4 = DungeonGlow.Count;
            }
            else
            {
                SelectedValue4 = 0f;
            }

            Set(Shade, "CandleCount", SelectedValue4);
            float SelectedValue5;

            if (DungeonGlow.Dark)
            {
                SelectedValue5 = DungeonGlow.ShadowCandle;
            }
            else
            {
                SelectedValue5 = -1f;
            }

            Set(Shade, "ShadowCandle", SelectedValue5);
            EffectParameter Flames = Shade.Parameters["CandlePos"];
            if (Flames != null && DungeonGlow.Dark && DungeonGlow.Count > 0)
            {
                Flames.SetValue(DungeonGlow.CandlePos);
            }
        }

        void Set(Effect Shade, string Name, float Value)
        {
            EffectParameter Parameter = Shade.Parameters[Name];
            if (Parameter != null)
            {
                Parameter.SetValue(Value);
            }
        }

        void Set(Effect Shade, string Name, Matrix Value)
        {
            EffectParameter Parameter = Shade.Parameters[Name];
            if (Parameter != null)
            {
                Parameter.SetValue(Value);
            }
        }

        void Set(Effect Shade, string Name, Vector4 Value)
        {
            EffectParameter Parameter = Shade.Parameters[Name];
            if (Parameter != null)
            {
                Parameter.SetValue(Value);
            }
        }

        void Set(Effect Shade, string Name, Vector3 Value)
        {
            EffectParameter Parameter = Shade.Parameters[Name];
            if (Parameter != null)
            {
                Parameter.SetValue(Value);
            }
        }

        // The near slice ends just past the subject, in world units, so one shadow texel is about two screen pixels there.
        void Place(Matrix Projection, Viewport Pane, float Depth)
        {
            float TanX = 1f / Math.Max(Math.Abs(Projection.M11), 0.01f);
            float TanY = 1f / Math.Max(Math.Abs(Projection.M22), 0.01f);
            float Screen = Math.Max(Pane.Height, 1);
            float Pixel = 2f * Depth * TanY / Screen;
            float Budget = Pixel * 1.25f * Sizes[0];
            float Reach = Budget / (2f * Math.Max(TanX, 0.01f));
            float Past = Math.Max(Depth * 1.35f, Depth + 24f);
            if (Reach < Past)
            {
                Reach = Past;
            }

            Reach = Math.Min(Reach, 1024f);
            float Step = 16f;
            Reach = (float)Math.Ceiling(Reach / Step) * Step;
            float Mid = (float)Math.Ceiling(Reach * 4f / Step) * Step;
            float Far = (float)Math.Ceiling(Reach * 16f / Step) * Step;
            if (Far > 4096f)
            {
                Far = 4096f;
            }

            if (Mid >= Far)
            {
                Mid = Reach + (Far - Reach) * 0.45f;
            }

            float Blend = Math.Max(16f, Math.Min(32f, (Mid - Reach) * 0.15f));
            Split = new Vector4(Reach, Mid, Far, Blend);
        }

        void Fit(int Index, Matrix View, Matrix Projection, Vector3 Sun, Vector3 Up, Vector3 Focus, float Ground, out Matrix LightView, out Matrix LightProjection, out float Radius,
            out Vector3 Center)
        {
            float Near;
            if (Index == 0)
            {
                Near = 1f;
            }
            else
 if (Index == 1)
                {
                    Near = Split.X;
                }
                else
                {
                    Near = Split.Y;
                }
            float Far;
            if (Index == 0)
            {
                Far = Split.X;
            }
            else
 if (Index == 1)
                {
                    Far = Split.Y;
                }
                else
                {
                    Far = Split.Z;
                }
            float TanX = 1f / Math.Max(Math.Abs(Projection.M11), 0.01f);
            float TanY = 1f / Math.Max(Math.Abs(Projection.M22), 0.01f);
            Matrix Inverse = Matrix.Invert(View);
            // A sphere enclosing the actual frustum slice keeps elevated terrain
            // and buildings inside the map. Flattening its corners to ground
            // discarded their vertical extent and clipped their shadows.
            Vector3 NearCenter = Vector3.Transform(new Vector3(0f, 0f, -Near), Inverse);
            Vector3 FarCenter = Vector3.Transform(new Vector3(0f, 0f, -Far), Inverse);
            Center = (NearCenter + FarCenter) * 0.5f;
            float HalfDepth = (Far - Near) * 0.5f;
            Radius = (float)Math.Sqrt(Far * Far * (TanX * TanX + TanY * TanY) + HalfDepth * HalfDepth);
            Radius = (float)Math.Ceiling((Radius + 16f) / 16f) * 16f;

            Matrix Axes = Matrix.CreateLookAt(Vector3.Zero, -Sun, Up);
            Vector3 Anchor = new Vector3((float)WorldAnchor.X, 0f, (float)WorldAnchor.Z);
            Vector3 LightCenter = Vector3.Transform(Center + Anchor, Axes);
            float Texel = 2f * Radius / Sizes[Index];
            LightCenter.X = (float)Math.Round(LightCenter.X / Texel) * Texel;
            LightCenter.Y = (float)Math.Round(LightCenter.Y / Texel) * Texel;
            Center = Vector3.Transform(LightCenter, Matrix.Invert(Axes)) - Anchor;
            float CasterReach = Math.Max(512f, Radius);
            float Distance = Radius + CasterReach;
            LightView = Matrix.CreateLookAt(Center + Sun * Distance, Center, Up);
            LightProjection = Matrix.CreateOrthographicOffCenter(-Radius, Radius, -Radius, Radius, 1f, Distance + Radius + CasterReach);
        }

        void DrawPeople(NavMapGameManager World, PlayerCharacter Who, Vector3 Center, float Radius, Matrix View, Matrix Projection)
        {
            if (World == null || World.UpdatedMaps == null)
            {
                return;
            }

            float Limit = Radius * Radius;
            for (int U = 0; U < World.UpdatedMaps.Count; U++)
            {
                MapInfo Info = World.UpdatedMaps[U];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                for (int P = 0; P < Info.People.Count; P++)
                {
                    PlayerCharacter Other = Info.People[P];
                    if (Other == null || Other == Who || Other.Animation.BodyModel == null || Other.Movement.DungeonPose)
                    {
                        continue;
                    }

                    if (Other.Life != null && Other.Life.Away != null && Other.Life.Away.Busy)
                    {
                        continue;
                    }

                    Matrix Body = Other.Rendering.GetBodyWorld(Shift);
                    Vector3 Delta = Body.Translation - Center;
                    Delta.Y = 0f;
                    if (Delta.LengthSquared() > Limit)
                    {
                        continue;
                    }

                    Other.Animation.BodyModel.DrawDepth(Effect, View, Projection, Body);
                }
            }
        }

        // Camera-view depth for shade, sun shafts, and voxel light. The canopy has to be in it, or those passes treat the forest as air.
        public void FillView(GraphicsDevice Device, NavMapGameManager World, IList<MapInfo> Shown, Matrix View, Matrix Projection)
        {
            Ensure(Device);
            if (Failed || Effect == null || World == null)
            {
                return;
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Vector3 Eye = Matrix.Invert(View).Translation;
            DrawPeople(World, null, Eye, 20000f, View, Projection);
            TownMass.DrawDepth(Device, Effect, View, Projection);
            ForestScatter.DrawShadows(Effect, Shown, View, Projection, Eye, 720f, true, true);
        }

        int Power(float Want, int Min, int Max)
        {
            int Size = Min;
            while (Size < Max && Math.Abs(Want - Size * 2f) < Math.Abs(Want - Size))
            {
                Size *= 2;
            }

            return Size;
        }

        void FitMaps(GraphicsDevice Device, int ScreenHeight)
        {
            int Near = Power(1024f * Math.Max(ScreenHeight, 1) / 480f, 512, 2048);
            if (Target[0] != null && Target[0].Width == Near)
            {
                return;
            }

            Sizes[0] = Near;
            Sizes[1] = Near / 2;
            Sizes[2] = Near / 4;
            Texel = new Vector4(1f / Sizes[0], 1f / Sizes[1], 1f / Sizes[2], 0f);
            for (int T = 0; T < Count; T++)
            {
                if (Target[T] != null)
                {
                    Target[T].Dispose();
                }

                Target[T] = new RenderTarget2D(Device, Sizes[T], Sizes[T], false, SurfaceFormat.Single, DepthFormat.Depth24);
                Cascade[T] = Target[T];
            }
        }

        public void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        void Ensure(GraphicsDevice Device)
        {
            if (Effect != null || Failed)
            {
                return;
            }

            try
            {
                string PathName = Path.Combine(Content.RootDirectory, "Life Sim", "Shaders", "CharacterShadow.mgfx");
                if (!File.Exists(PathName))
                {
                    throw new FileNotFoundException("Shadow shader was not found.", PathName);
                }

                Effect = new Effect(Device, File.ReadAllBytes(PathName));
            }
            catch (Exception Ex)
            {
                Failed = true;
                PictureOptions.RenderDiagnostic = "Shadows failed: " + Ex.Message;
                Trace.TraceError("Life Sim shadows: " + Ex);
            }
        }
        public void Dispose()
        {
            foreach (RenderTarget2D ShadowTarget in Target)
            {
                if (ShadowTarget != null) { ShadowTarget.Dispose(); }
            }
            Array.Clear(Target, 0, Target.Length);
            Array.Clear(Cascade, 0, Cascade.Length);
            if (Open != null) { Open.Dispose(); Open = null; }
            if (Effect != null) { Effect.Dispose(); Effect = null; }
            Map = null;
            Cast = false;
        }
    }
}
