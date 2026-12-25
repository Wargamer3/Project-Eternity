using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sun's shadow cascades, each the depth the sun sees in one layer of CascadeMaps: the first holds the near slice of the view,
    // the others stand around the eye. They keep their size and move by whole texels, so their shadows stand still as the camera turns
    // and walks. The same casters, seen straight down from above the eye, fill SkyMap, which tells each surface how much sky it sees.
    public sealed class CharacterShadow : IDisposable
    {
        public const int Count = 4;
        // Each cascade's texels across.
        const int MapSize = 2048;
        // The share of each cascade's depth, at its far end, over which the next one takes over.
        const float Blend = 0.12f;
        // The comparison sampler's slot, which Sun Shadows.fxh binds CascadeCompare to.
        const int CompareSlot = 15;
        // How far past the nearest cascade's end the blades it holds reach, so their shadows do not stop at its edge.
        const float GrassMargin = 96f;
        // The tallest caster's height, in world units: each map reaches this high over its ground toward the sun, so the top of the
        // tallest tree still casts when the sun is low.
        const float TallestCaster = 40f * 32f;
        // Where each cascade ends, in metres of view depth: the first keeps the ground at the feet sharp, the last reaches across a town.
        static readonly float[] ArrayCascadeEndMeters = new float[] { 12f, 36f, 96f, 240f };
        // The same for a city seen whole: the last one reaches past its far walls.
        static readonly float[] ArrayCityCascadeEndMeters = new float[] { 12f, 60f, 300f, 1200f };
        // Whether the shadows cover a city seen whole, with every structure casting, instead of the loaded streets around the eye.
        public bool CoversCity;
        private readonly Microsoft.Xna.Framework.Content.ContentManager Content;
        public bool Cast;
        public Matrix CameraView = Matrix.Identity;
        // Where each cascade ends: the view depth for the first, the distance from the eye for the others, which stand around it.
        public Vector4 Split;
        public readonly Matrix[] CascadeViewProj;
        // Each cascade's texel in world units, and the depth a surface may lie behind the one held and still count as lit.
        readonly float[] ArrayTexelWorld;
        readonly float[] ArrayDepthBias;
        // Whether each cascade holds casters, and the world anchor they were drawn around.
        readonly bool[] ArrayDrawn;
        double DrawnAnchorX;
        double DrawnAnchorZ;
        int Frame;
        // The cascades past the first stand around the eye rather than along the view, so turning the camera keeps them. Each keeps its view, the
        // sun it was fitted to and the eye it was centred on until the eye leaves its margin or the sun moves, and redraws its casters
        // only every few frames in between: at that distance a shadow a few frames late is not seen.
        readonly Matrix[] ArrayHeldLightView;
        readonly Matrix[] ArrayHeldLightProjection;
        readonly Vector3[] ArrayHeldEye;
        readonly Vector3[] ArrayHeldSun;
        readonly float[] ArrayHeldRadius;
        // The frames between redraws of each cascade that keeps its view.
        static readonly int[] ArrayRedrawFrames = new int[] { 1, 2, 4, 8 };
        // The same for a city seen whole: past the first two cascades, nothing in it moves enough to be seen, and each redraw costs every house.
        static readonly int[] ArrayCityRedrawFrames = new int[] { 1, 3, 40, 600 };
        // How far the ground is pushed away from the light when it casts: deeper than snow prints (2 units) and the pressed relief.
        const float GroundCastDrop = 3f;
        // The first cascade that stands around the eye.
        const int FirstHeldCascade = 1;
        // The share of a held cascade's reach the eye may move before the cascade is fitted again around it.
        const float HeldMargin = 0.1f;
        // The cosine of the angle the sun may move before the held cascades are fitted to it again.
        const float HeldSunCosine = 0.999998f;
        // The same for each cascade of a city seen whole: the wider its texels, the larger the smallest move they show.
        static readonly float[] ArrayCitySunCosine = new float[] { HeldSunCosine, HeldSunCosine, 0.99999f, 0.99995f };
        // The view from above for the sky's occlusion: SkyMapSize texels across SkyRadius each side of the eye, refitted when the eye
        // leaves the share HeldMargin of it and redrawn every SkyRedrawFrames frames in between.
        const int SkyMapSize = 2048;
        const float SkyRadius = 96f * 32f;
        // The share of the hidden sky that cover takes away, for a world of houses and trees.
        public const float DefaultSkyBlock = 0.8f;
        public float SkyBlock = DefaultSkyBlock;
        const int SkyRedrawFrames = 4;
        // How far below the eye and the ground the view from above reaches, in world units.
        const float SkyDepthBelow = 64f * 32f;
        // The sampler slot Sky Occlusion.fxh binds SkyLinear to.
        const int SkyLinearSlot = 14;
        // Whether SkyMap holds this frame's view from above, and the view it holds.
        public bool SkyCast;
        Matrix SkyLightView;
        Matrix SkyLightProjection;
        Matrix SkyViewProj;
        float SkyDepthRange;
        Vector3 SkyHeldEye;
        bool SkyDrawn;
        // Whether the maps were last filled for the floor of a dungeon, where neither the sun nor the sky comes in.
        bool IsDark;

        Effect Effect;
        RenderTarget2D CascadeMaps;
        RenderTarget2D SkyMap;
        // A lit layer pair for receivers drawn before the first cascades, so an unbound array never reads as shadow.
        Texture2D Open;
        SamplerState Compare;
        bool Failed;

        Vector3 LitSun = Vector3.Up;

        public CharacterShadow(Microsoft.Xna.Framework.Content.ContentManager Content)
        {
            this.Content = Content;
            CascadeViewProj = new Matrix[Count];
            ArrayTexelWorld = new float[Count];
            ArrayDepthBias = new float[Count];
            ArrayDrawn = new bool[Count];
            ArrayHeldLightView = new Matrix[Count];
            ArrayHeldLightProjection = new Matrix[Count];
            ArrayHeldEye = new Vector3[Count];
            ArrayHeldSun = new Vector3[Count];
            ArrayHeldRadius = new float[Count];
            PlaceSplits(Count);
        }


        public void Render(GraphicsDevice Device, PlaySession Session, NavMapGameManager World, Camera3D Camera)
        {
            Cast = false;
            SkyCast = false;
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
            Vector3 Eye;
            float FieldOfView = Camera3D.DefaultFieldOfView;
            if (HasCamera)
            {
                View = Camera.View;
                Eye = WorldAnchor.Render(Camera.CameraPosition3D);
                FieldOfView = Camera.FieldOfView;
            }
            else
            {
                Eye = Focus + new Vector3(0f, 8f, -12f);
                View = Matrix.CreateLookAt(Eye, Focus, Vector3.Up);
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
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, Aspect, 1f, 10000f);
            EnsureMaps(Device);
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
            int Limit = Math.Min(PictureOptions.ShadowCascades, Count);
            PlaceSplits(Limit);
            bool Moved = DrawnAnchorX != WorldAnchor.X || DrawnAnchorZ != WorldAnchor.Z || IsDark != UndergroundView.IsInDungeon;
            IsDark = UndergroundView.IsInDungeon;
            DrawnAnchorX = WorldAnchor.X;
            DrawnAnchorZ = WorldAnchor.Z;
            Frame++;
            for (int C = 0; C < Limit; C++)
            {
                Matrix LightView;
                Matrix LightProjection;
                float Radius;
                Vector3 Center;
                if (C < FirstHeldCascade)
                {
                    Fit(C, View, Projection, Sun, Up, Focus, Ground, out LightView, out LightProjection, out Radius, out Center);
                }
                else
                {
                    bool Refit = Moved || !ArrayDrawn[C] || Vector3.Dot(Sun, ArrayHeldSun[C]) < GetHeldSunCosine(C);
                    Refit = Refit || Vector3.Distance(Eye, ArrayHeldEye[C]) > ArrayHeldRadius[C] * HeldMargin;
                    if (!Refit && (Frame + C) % GetRedrawFrames(C) != 0)
                    {
                        continue;
                    }

                    if (Refit)
                    {
                        FitAround(C, Sun, Up, Eye);
                    }

                    LightView = ArrayHeldLightView[C];
                    LightProjection = ArrayHeldLightProjection[C];
                    Radius = ArrayHeldRadius[C];
                    Center = ArrayHeldEye[C];
                }

                CascadeViewProj[C] = LightView * LightProjection;
                ArrayDrawn[C] = true;
                Device.SetRenderTargets(new RenderTargetBinding(CascadeMaps, C));
                if (IsDark)
                {
                    FillWithShadow(Device);
                    continue;
                }

                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                // A tree past the map's sphere still shades it when it stands toward the sun; the sun's view leaves out the rest.
                DrawCasters(Device, World, Who, Body, BodyWorld, LightView, LightProjection, Center, Radius, Radius + GetCasterReach(Sun), -Sun * GroundCastDrop, CoversCity && C == Count - 1);
                IList<MapInfo> ListSelectedMaps;

                if (World == null)
                {
                    ListSelectedMaps = null;
                }
                else
                {
                    ListSelectedMaps = World.UpdatedMaps;
                }

                // Blades only shade what lies close enough to see them: the nearest cascade holds them, the farther ones keep the turf lit.
                if (C == 0 && !UndergroundView.IsEnclosed)
                {
                    GrassDraw.DrawDepth(Device, ListSelectedMaps, LightView, LightProjection, Eye, Split.X + GrassMargin);
                }
            }

            DrawSky(Device, World, Who, Body, BodyWorld, Eye, Ground, Moved);
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Cast = true;
        }

        // As if something stood right at the start of the light's way, all over the bound map.
        static void FillWithShadow(GraphicsDevice Device)
        {
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
        }

        // Draws every caster around Center into the bound map: the body, the people, the ground, the towns, and the trees within
        // TreeRadius.
        // GroundDrop moves the ground away from the light before it casts, so footprints and relief pressed below the coarse ground do not
        // sit in its shadow. Along the light's rays, it changes no shadow's outline.
        void DrawCasters(GraphicsDevice Device, NavMapGameManager World, PlayerCharacter Who, bool Body, Matrix BodyWorld, Matrix LightView, Matrix LightProjection,
            Vector3 Center, float Radius, float TreeRadius, Vector3 GroundDrop, bool Simplest)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            // Light goes through an invisible body: it casts no shadow.
            if (Body && !ConditionRules.IsInvisible(Who))
            {
                Who.Animation.BodyModel.DrawDepth(Effect, LightView, LightProjection, BodyWorld);
            }

            DrawPeople(World, Who, Center, Radius, LightView, LightProjection);
            IList<MapInfo> ListSelectedMaps = null;
            if (World != null && World.UpdatedMaps != null)
            {
                ListSelectedMaps = World.UpdatedMaps;
                BoundingFrustum LightSight = new BoundingFrustum(LightView * LightProjection);
                foreach (MapInfo UpdatedChunk in World.UpdatedMaps)
                {
                    HeightField Field = UpdatedChunk.Heights;
                    if (Field == null)
                    {
                        continue;
                    }

                    Vector3 Shift = ChunkOrigin.Near(UpdatedChunk);
                    BoundingBox Bounds = new BoundingBox(Shift + new Vector3(0f, Field.MinimumHeight, 0f), Shift + new Vector3((Field.SamplesX - 1) * Field.Spacing, Field.MaximumHeight, (Field.SamplesZ - 1) * Field.Spacing));
                    if (LightSight.Intersects(Bounds))
                    {
                        HeightDraw.DrawDepth(Device, UpdatedChunk, Matrix.CreateTranslation(GroundDrop) * LightView, LightProjection);
                    }
                }
            }

            TownMass.DrawDepth(Device, Effect, LightView, LightProjection, CoversCity, Simplest);
            if (!UndergroundView.IsEnclosed)
            {
                ForestScatter.DrawShadows(Effect, ListSelectedMaps, LightView, LightProjection, Center, TreeRadius, true, false, PictureOptions.TreeShadows > 0);
            }
        }

        // Fills SkyMap with the casters around the eye seen straight down, from above the tallest of them over the ground, or from the
        // eye if it is higher, to SkyDepthBelow under the lower of the two. It keeps its view while the eye stays within its margin.
        void DrawSky(GraphicsDevice Device, NavMapGameManager World, PlayerCharacter Who, bool Body, Matrix BodyWorld, Vector3 Eye, float Ground, bool Moved)
        {
            Vector2 EyeFlat = new Vector2(Eye.X, Eye.Z);
            Vector2 HeldFlat = new Vector2(SkyHeldEye.X, SkyHeldEye.Z);
            bool Refit = Moved || !SkyDrawn || Vector2.Distance(EyeFlat, HeldFlat) > SkyRadius * HeldMargin || Math.Abs(Eye.Y - SkyHeldEye.Y) > SkyDepthBelow * 0.25f;
            if (!Refit && Frame % SkyRedrawFrames != 0)
            {
                SkyCast = SkyDrawn;
                return;
            }

            if (Refit)
            {
                Vector3 Anchor = new Vector3((float)WorldAnchor.X, 0f, (float)WorldAnchor.Z);
                float Texel = 2f * SkyRadius / SkyMapSize;
                Vector3 Center = Eye + Anchor;
                Center.X = (float)Math.Round(Center.X / Texel) * Texel;
                Center.Z = (float)Math.Round(Center.Z / Texel) * Texel;
                Center -= Anchor;
                float Top = Math.Max(Eye.Y, Ground + TallestCaster) + 64f;
                float Bottom = Math.Min(Eye.Y, Ground) - SkyDepthBelow;
                SkyDepthRange = Top - Bottom;
                SkyLightView = Matrix.CreateLookAt(new Vector3(Center.X, Top, Center.Z), new Vector3(Center.X, Bottom, Center.Z), Vector3.Forward);
                SkyLightProjection = Matrix.CreateOrthographicOffCenter(-SkyRadius, SkyRadius, -SkyRadius, SkyRadius, 0f, SkyDepthRange);
                SkyViewProj = SkyLightView * SkyLightProjection;
                SkyHeldEye = Eye;
            }

            Vector3 Middle = new Vector3(SkyHeldEye.X, Ground, SkyHeldEye.Z);
            Device.SetRenderTargets(SkyMap);
            if (IsDark)
            {
                FillWithShadow(Device);
            }
            else
            {
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                DrawCasters(Device, World, Who, Body, BodyWorld, SkyLightView, SkyLightProjection, Middle, SkyRadius * 1.5f, SkyRadius * 1.5f, Vector3.Down * GroundCastDrop, false);
            }

            SkyDrawn = true;
            SkyCast = true;
        }

        // Fills the same cascades from dungeon walls, props, and bodies. Draw is called once per slice.
        public void CastScene(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Focus, Vector3 Sun, int Cascades, Action<Effect, Matrix, Matrix> Draw)
        {
            Cast = false;
            SkyCast = false;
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
            EnsureMaps(Device);
            CameraView = View;
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            int Limit = Math.Min(Cascades, Count);
            PlaceSplits(Limit);
            Vector3 Eye = Matrix.Invert(View).Translation;
            for (int T = 0; T < Limit; T++)
            {
                Matrix LightView;
                Matrix LightProjection;
                if (T < FirstHeldCascade)
                {
                    float Radius;
                    Vector3 Center;
                    Fit(T, View, Projection, Sun, Up, Focus, Focus.Y, out LightView, out LightProjection, out Radius, out Center);
                }
                else
                {
                    FitAround(T, Sun, Up, Eye);
                    LightView = ArrayHeldLightView[T];
                    LightProjection = ArrayHeldLightProjection[T];
                }

                CascadeViewProj[T] = LightView * LightProjection;
                ArrayDrawn[T] = false;
                Device.SetRenderTargets(new RenderTargetBinding(CascadeMaps, T));
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                Draw(Effect, LightView, LightProjection);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Cast = true;
        }

        // One perspective map from a dungeon flame. The light sits in the room, so the ceiling is behind the camera instead of covering the floor.
        public void CastSpot(GraphicsDevice Device, Matrix View, Vector3 Flame, Vector3 Focus, float Reach, Action<Effect, Matrix, Matrix> Draw)
        {
            Cast = false;
            SkyCast = false;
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
        
        
            EnsureMaps(Device);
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
            // The one perspective map covers the whole room, a few centimetres a texel near the flame.
            Split = new Vector4(100000f);
            for (int C = 0; C < Count; C++)
            {
                CascadeViewProj[C] = LightView * LightProjection;
                ArrayTexelWorld[C] = 0.5f;
                ArrayDepthBias[C] = 0.00015f;
                ArrayDrawn[C] = false;
            }
        
        
            Viewport Pane = Device.Viewport;
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            DepthStencilState Depth = Device.DepthStencilState;
            BlendState Blend = Device.BlendState;
            RasterizerState Cull = Device.RasterizerState;
            try
            {
                Device.SetRenderTargets(new RenderTargetBinding(CascadeMaps, 0));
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
        
            Cast = true;
        }

        // The depth effect the scene's casters draw with, or null when the shader could not load.
        public Effect GetDepthEffect(GraphicsDevice Device)
        {
            Ensure(Device);
            if (Failed)
            {
                return null;
            }

            return Effect;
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
            Set(Shade, "CascadeCast", System.Convert.ToSingle(Cast));
            Set(Shade, "CameraView", CameraView);
            Set(Shade, "CascadeSplit", Split);
            Set(Shade, "CascadeBlend", Blend);
            Set(Shade, "CascadeTexel", new Vector4(ArrayTexelWorld[0], ArrayTexelWorld[1], ArrayTexelWorld[2], ArrayTexelWorld[3]));
            Set(Shade, "CascadeDepthBias", new Vector4(ArrayDepthBias[0], ArrayDepthBias[1], ArrayDepthBias[2], ArrayDepthBias[3]));
            Set(Shade, "CascadeUvTexel", 1f / MapSize);
            Set(Shade, "CascadeSun", LitSun);
            // The cloud layer the sky draws, whose shadows SunShadow adds to the cascades'.
            Set(Shade, "Cloud", SkyDraw.Cover);
            Set(Shade, "CloudTime", SkyDraw.CloudClock);
            Set(Shade, "CloudDrift", SkyDraw.CloudDrift);
            Set(Shade, "CloudBase", SkyDraw.CloudBase);
            Set(Shade, "CloudAnchor", new Vector2(System.Convert.ToSingle(WorldAnchor.X), System.Convert.ToSingle(WorldAnchor.Z)));
            Set(Shade, "CloudSun", SkyDraw.SunDirection);
            EffectParameter Views = Shade.Parameters["CascadeViews"];
            if (Views != null)
            {
                Views.SetValue(CascadeViewProj);
            }

            EffectParameter Maps = Shade.Parameters["CascadeMaps"];
            if (Maps != null)
            {
                if (CascadeMaps != null && Cast)
                {
                    Maps.SetValue(CascadeMaps);
                }
                else
                {
                    Maps.SetValue(Open);
                }
            }

            Set(Shade, "SkyCast", System.Convert.ToSingle(SkyCast));
            Set(Shade, "SkyView", SkyViewProj);
            Set(Shade, "SkyDepthRange", SkyDepthRange);
            Set(Shade, "SkyRadius", SkyRadius);
            Set(Shade, "SkyBlock", SkyBlock);
            EffectParameter Heights = Shade.Parameters["SkyMap"];
            if (Heights != null && SkyMap != null)
            {
                Heights.SetValue(SkyMap);
            }

            ApplySamplers(Shade.GraphicsDevice);
        }

        // The device slots the shadow maps are read through. An effect that already holds this frame's shadow values still needs them
        // bound again, since other draws can change these slots.
        public void ApplySamplers(GraphicsDevice Device)
        {
            Device.SamplerStates[CompareSlot] = Compare;
            Device.SamplerStates[SkyLinearSlot] = SamplerState.LinearClamp;
        }

        // An unbound shadow map samples as zero, which the comparison reads as fully shadowed. The comparison sampler weighs the four
        // texels around each read.
        void EnsureOpen(GraphicsDevice Device)
        {
            if (Open != null || Device == null)
            {
                return;
            }

            Open = new Texture2D(Device, 1, 1, false, SurfaceFormat.Single, 2);
            Open.SetData(0, 0, null, new[] { 1f }, 0, 1);
            Open.SetData(0, 1, null, new[] { 1f }, 0, 1);
            Compare = new SamplerState
            {
                Filter = TextureFilter.Linear,
                FilterMode = TextureFilterMode.Comparison,
                ComparisonFunction = CompareFunction.LessEqual,
                AddressU = TextureAddressMode.Clamp,
                AddressV = TextureAddressMode.Clamp,
                AddressW = TextureAddressMode.Clamp
            };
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

        void Set(Effect Shade, string Name, Vector2 Value)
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

        // Where a cascade ends, in world units.
        float GetCascadeEnd(int Index)
        {
            if (CoversCity)
            {
                return ArrayCityCascadeEndMeters[Index] * PracticeMath.UnitsPerMeter;
            }

            return ArrayCascadeEndMeters[Index] * PracticeMath.UnitsPerMeter;
        }

        float GetHeldSunCosine(int Index)
        {
            if (CoversCity)
            {
                return ArrayCitySunCosine[Index];
            }

            return HeldSunCosine;
        }

        int GetRedrawFrames(int Index)
        {
            if (CoversCity)
            {
                return ArrayCityRedrawFrames[Index];
            }

            return ArrayRedrawFrames[Index];
        }

        // Puts each of the first Limit cascades' far end at its fixed depth, and the rest past the first Limit, where nothing reads them.
        void PlaceSplits(int Limit)
        {
            float[] ArrayEnds = new float[Count];
            for (int C = 0; C < Count; C++)
            {
                int Placed = Math.Min(C, Math.Max(Limit, 1) - 1);
                ArrayEnds[C] = GetCascadeEnd(Placed);
            }

            Split = new Vector4(ArrayEnds[0], ArrayEnds[1], ArrayEnds[2], ArrayEnds[3]);
        }

        void Fit(int Index, Matrix View, Matrix Projection, Vector3 Sun, Vector3 Up, Vector3 Focus, float Ground, out Matrix LightView, out Matrix LightProjection, out float Radius,
            out Vector3 Center)
        {
            float Near = 1f;
            if (Index > 0)
            {
                Near = GetCascadeEnd(Index - 1);
            }
            float Far = GetCascadeEnd(Index);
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
            float Texel = 2f * Radius / MapSize;
            LightCenter.X = (float)Math.Round(LightCenter.X / Texel) * Texel;
            LightCenter.Y = (float)Math.Round(LightCenter.Y / Texel) * Texel;
            Center = Vector3.Transform(LightCenter, Matrix.Invert(Axes)) - Anchor;
            float CasterReach = GetCasterReach(Sun);
            float Distance = Radius + CasterReach;
            LightView = Matrix.CreateLookAt(Center + Sun * Distance, Center, Up);
            float LightFar = Distance + Radius + CasterReach;
            LightProjection = Matrix.CreateOrthographicOffCenter(-Radius, Radius, -Radius, Radius, 1f, LightFar);
            ArrayTexelWorld[Index] = Texel;
            ArrayDepthBias[Index] = Texel * 0.5f / (LightFar - 1f);
        }

        // How far toward the sun a map reaches past its sphere: as far as the tallest caster's top lies along the sun's rays.
        static float GetCasterReach(Vector3 Sun)
        {
            return Math.Max(512f, TallestCaster / Math.Max(Sun.Y, 0.2f));
        }

        // Fits a held cascade around the eye: a square that holds the sphere of its far end and the margin the eye may move in, snapped
        // to whole texels so its shadows keep still while it is held.
        void FitAround(int Index, Vector3 Sun, Vector3 Up, Vector3 Eye)
        {
            float Far = GetCascadeEnd(Index);
            float Radius = (float)Math.Ceiling(Far * (1f + HeldMargin) / 16f) * 16f;
            Matrix Axes = Matrix.CreateLookAt(Vector3.Zero, -Sun, Up);
            Vector3 Anchor = new Vector3((float)WorldAnchor.X, 0f, (float)WorldAnchor.Z);
            Vector3 LightCenter = Vector3.Transform(Eye + Anchor, Axes);
            float Texel = 2f * Radius / MapSize;
            LightCenter.X = (float)Math.Round(LightCenter.X / Texel) * Texel;
            LightCenter.Y = (float)Math.Round(LightCenter.Y / Texel) * Texel;
            Vector3 Center = Vector3.Transform(LightCenter, Matrix.Invert(Axes)) - Anchor;
            float CasterReach = GetCasterReach(Sun);
            float Distance = Radius + CasterReach;
            float LightFar = Distance + Radius + CasterReach;
            ArrayHeldLightView[Index] = Matrix.CreateLookAt(Center + Sun * Distance, Center, Up);
            ArrayHeldLightProjection[Index] = Matrix.CreateOrthographicOffCenter(-Radius, Radius, -Radius, Radius, 1f, LightFar);
            ArrayHeldEye[Index] = Eye;
            ArrayHeldSun[Index] = Sun;
            ArrayHeldRadius[Index] = Radius;
            ArrayTexelWorld[Index] = Texel;
            ArrayDepthBias[Index] = Texel * 0.5f / (LightFar - 1f);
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
                    if (Other == null || Other == Who || Other.Animation.BodyModel == null || Other.Movement.DungeonPose || Other.Combat.HiddenFromBattle || ConditionRules.IsInvisible(Other))
                    {
                        continue;
                    }

                    if (Other.Life != null && Other.Life.Away != null && Other.Life.Away.Busy)
                    {
                        continue;
                    }

                    if (Other.SceneHold != null && Other.SceneHold.Opacity <= 0f)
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

        // Puts the towns the horizon drew back in the scene's depth, without color, after the scene clears the horizon's depth.
        public void DrawFarTownDepth(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            Ensure(Device);
            if (Failed || Effect == null)
            {
                return;
            }

            TownMass.DrawFarDepth(Device, Effect, View, Projection);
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
            TownMass.DrawDepth(Device, Effect, View, Projection, false, false);
            ForestScatter.DrawShadows(Effect, Shown, View, Projection, Eye, 720f, true, true);
        }

        void EnsureMaps(GraphicsDevice Device)
        {
            EnsureOpen(Device);
            if (CascadeMaps != null)
            {
                return;
            }

            // Kept between frames: the held cascades are redrawn only every few frames, and a caster that binds another target mid-draw
            // must not have the layer wiped when it binds it back.
            CascadeMaps = new RenderTarget2D(Device, MapSize, MapSize, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents, false, Count);
            SkyMap = new RenderTarget2D(Device, SkyMapSize, SkyMapSize, true, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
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
            if (CascadeMaps != null)
            {
                CascadeMaps.Dispose();
                CascadeMaps = null;
            }
            if (SkyMap != null)
            {
                SkyMap.Dispose();
                SkyMap = null;
            }
            SkyDrawn = false;
            SkyCast = false;
            if (Open != null)
            {
                Open.Dispose();
                Compare.Dispose();
                Open = null;
                Compare = null;
            }
            if (Effect != null)
            {
                Effect.Dispose();
                Effect = null;
            }
            Array.Clear(ArrayDrawn, 0, ArrayDrawn.Length);
            Cast = false;
        }
    }
}
