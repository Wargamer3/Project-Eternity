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
        // The cascades past the first stand around the eye rather than along the view, so turning the camera keeps them. Each keeps its view, the
        // sun it was fitted to and the eye it was centred on until the eye leaves its margin or the sun moves, and redraws its casters
        // only every few turns in between: at that distance a shadow a few turns late is not seen.
        readonly Matrix[] ArrayHeldLightView;
        readonly Matrix[] ArrayHeldLightProjection;
        readonly Vector3[] ArrayHeldEye;
        readonly Vector3[] ArrayHeldSun;
        readonly float[] ArrayHeldRadius;
        // A turn is a frame, or this long when frames are faster: drawing them faster does not make the shadows of what is far cost more.
        const double TurnSeconds = 1.0 / 60.0;
        readonly Stopwatch TurnClock;
        double NextTurnSeconds;
        int Turn;
        // The turns between redraws of each cascade that keeps its view.
        static readonly int[] ArrayRedrawTurns = new int[] { 1, 2, 4, 8 };
        // The same for a city seen whole: past the first two cascades, nothing in it moves enough to be seen, and each redraw costs every house.
        static readonly int[] ArrayCityRedrawTurns = new int[] { 1, 3, 40, 600 };
        // How far the ground is pushed away from the light when it casts: deeper than snow prints (2 units) and the pressed relief.
        const float GroundCastDrop = 3f;
        // How far around the slice of the view the first cascade is drawn: grass and leaves take the light of a point beside the one that shows, and the filter reads a few texels more.
        const float SeenMargin = 48f;
        // The first cascade that stands around the eye.
        const int FirstHeldCascade = 1;
        // The share of a held cascade's reach the eye may move before the cascade is fitted again around it.
        const float HeldMargin = 0.1f;
        // The cosine of the angle the sun may move before the held cascades are fitted to it again.
        const float HeldSunCosine = 0.999998f;
        // The same for each cascade of a city seen whole: the wider its texels, the larger the smallest move they show.
        static readonly float[] ArrayCitySunCosine = new float[] { HeldSunCosine, HeldSunCosine, 0.99999f, 0.99995f };
        // The view from above for the sky's occlusion: SkyMapSize texels across SkyRadius each side of the eye, refitted when the eye
        // leaves the share HeldMargin of it and redrawn every SkyRedrawTurns turns in between.
        const int SkyMapSize = 2048;
        const float SkyRadius = 96f * 32f;
        // The share of the hidden sky that cover takes away, for a world of houses and trees.
        public const float DefaultSkyBlock = 0.8f;
        public float SkyBlock = DefaultSkyBlock;
        const int SkyRedrawTurns = 4;
        // How far from the eye people hide the sky from the ground under them. Farther, nobody sees it.
        const float SkyPeopleRadius = 48f * 32f;
        // How far from the middle of a body its limbs, its wings and what it holds reach at most, and how long its shadow gets.
        const float PersonReach = 12f * 32f;
        const float PersonShadowLength = 24f * 32f;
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
        // The chunks whose ground this frame shows, which are the only ones to cast its shadows. Chunks are also loaded around everyone far from the eye.
        readonly List<MapInfo> ListGroundCaster;
        readonly FurnitureShadows Furniture;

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
            ListGroundCaster = new List<MapInfo>();
            Furniture = new FurnitureShadows();
            TurnClock = Stopwatch.StartNew();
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
            bool IsTurn = StartTurn();
            FindGroundCasters(World, Eye);
            if (!IsDark)
            {
                Furniture.Gather(Device, Eye);
            }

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
                    if (!Refit && (!IsTurn || (Turn + C) % GetRedrawTurns(C) != 0))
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
                if (C < FirstHeldCascade)
                {
                    float MirrorLevel;
                    bool IsMirrored = WaterReflection.IsMirrored(Session, out MirrorLevel);
                    Rectangle SeenPart = GetSeenPart(View, Projection, LightView, GetCascadeEnd(C), Radius, IsMirrored, MirrorLevel);
                    LightProjection = GetPartProjection(LightProjection, SeenPart);
                    Device.Viewport = new Viewport(SeenPart);
                }

                if (IsDark)
                {
                    FillWithShadow(Device);
                    continue;
                }

                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
                // A tree past the map's sphere still shades it when it stands toward the sun; the sun's view leaves out the rest.
                DrawCasters(Device, World, Who, Body, BodyWorld, LightView, LightProjection, Center, GetNearestPerson(C), Radius, Radius + GetCasterReach(Sun), -Sun * GroundCastDrop, CoversCity && C == Count - 1,
                    C <= FirstHeldCascade);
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

            DrawSky(Device, World, Who, Body, BodyWorld, Eye, Ground, Moved, IsTurn);
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Cast = true;
        }

        // Whether this frame starts a turn.
        bool StartTurn()
        {
            double Now = TurnClock.Elapsed.TotalSeconds;
            if (Now < NextTurnSeconds)
            {
                return false;
            }

            NextTurnSeconds = Math.Max(NextTurnSeconds + TurnSeconds, Now);
            Turn++;
            return true;
        }

        // The texels of the first cascade's map that a frame can read: where the slice of the view up to Far lies, seen from the sun, and where water that mirrors the world shows the same
        // slice upside down. What the sun sees around them shades nothing on the screen.
        public static Rectangle GetSeenPart(Matrix View, Matrix Projection, Matrix LightView, float Far, float Radius, bool IsMirrored, float MirrorLevel)
        {
            Matrix ToWorld = Matrix.Invert(View);
            BoundingBox Slice = GetSlice(ToWorld * LightView, Projection, Far);
            if (IsMirrored)
            {
                Matrix ToMirror = ToWorld * Matrix.CreateReflection(new Plane(Vector3.Up, -MirrorLevel));
                Slice = BoundingBox.CreateMerged(Slice, GetSlice(ToMirror * LightView, Projection, Far));
            }

            float Texel = 2f * Radius / MapSize;
            int Left = Math.Max(0, Convert.ToInt32(Math.Floor((Radius + Slice.Min.X - SeenMargin) / Texel)));
            int Right = Math.Min(MapSize, Convert.ToInt32(Math.Ceiling((Radius + Slice.Max.X + SeenMargin) / Texel)));
            int Top = Math.Max(0, Convert.ToInt32(Math.Floor((Radius - Slice.Max.Y - SeenMargin) / Texel)));
            int Bottom = Math.Min(MapSize, Convert.ToInt32(Math.Ceiling((Radius - Slice.Min.Y + SeenMargin) / Texel)));
            return new Rectangle(Left, Top, Right - Left, Bottom - Top);
        }

        // The box around the view from the eye to Far, in the space that ToLight takes it to.
        static BoundingBox GetSlice(Matrix ToLight, Matrix Projection, float Far)
        {
            float Side = Far / Math.Max(Math.Abs(Projection.M11), 0.01f);
            float Rise = Far / Math.Max(Math.Abs(Projection.M22), 0.01f);
            List<Vector3> ListCorner = new List<Vector3>();
            ListCorner.Add(ToLight.Translation);
            ListCorner.Add(Vector3.Transform(new Vector3(-Side, -Rise, -Far), ToLight));
            ListCorner.Add(Vector3.Transform(new Vector3(Side, -Rise, -Far), ToLight));
            ListCorner.Add(Vector3.Transform(new Vector3(-Side, Rise, -Far), ToLight));
            ListCorner.Add(Vector3.Transform(new Vector3(Side, Rise, -Far), ToLight));
            return BoundingBox.CreateFromPoints(ListCorner);
        }

        // The projection that fills a viewport of some of a map's texels with what the map's own projection puts in them.
        public static Matrix GetPartProjection(Matrix MapProjection, Rectangle Part)
        {
            Matrix Stretch = Matrix.Identity;
            Stretch.M11 = MapSize / Convert.ToSingle(Part.Width);
            Stretch.M22 = MapSize / Convert.ToSingle(Part.Height);
            Stretch.M41 = (MapSize - Part.Left - Part.Right) / Convert.ToSingle(Part.Width);
            Stretch.M42 = (Part.Top + Part.Bottom - MapSize) / Convert.ToSingle(Part.Height);
            return MapProjection * Stretch;
        }

        // As if something stood right at the start of the light's way, all over the bound map.
        static void FillWithShadow(GraphicsDevice Device)
        {
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
        }

        void FindGroundCasters(NavMapGameManager World, Vector3 Eye)
        {
            ListGroundCaster.Clear();
            if (World == null || World.UpdatedMaps == null)
            {
                return;
            }

            foreach (MapInfo UpdatedChunk in World.UpdatedMaps)
            {
                if (UpdatedChunk.Heights != null && NavMapGameManager.ChunkDistance(UpdatedChunk, WorldAnchor.Absolute(Eye)) <= NavMapGameManager.DrawReach())
                {
                    ListGroundCaster.Add(UpdatedChunk);
                }
            }
        }

        // The shadows of those nearer than this are all in the cascades before this one.
        float GetNearestPerson(int Index)
        {
            if (Index <= FirstHeldCascade)
            {
                return 0f;
            }

            return Math.Max(0f, GetCascadeEnd(Index - 1) * (1f - Blend) - ArrayHeldRadius[Index] * HeldMargin - PersonShadowLength);
        }

        // Draws every caster around Center into the bound map: the body, the people from NearestPerson to Radius away, the ground, the towns,
        // and the trees within TreeRadius.
        // GroundDrop moves the ground away from the light before it casts, so footprints and relief pressed below the coarse ground do not
        // sit in its shadow. Along the light's rays, it changes no shadow's outline.
        void DrawCasters(GraphicsDevice Device, NavMapGameManager World, PlayerCharacter Who, bool Body, Matrix BodyWorld, Matrix LightView, Matrix LightProjection,
            Vector3 Center, float NearestPerson, float Radius, float TreeRadius, Vector3 GroundDrop, bool Simplest, bool WithFurniture)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            // Light goes through an invisible body: it casts no shadow.
            if (Body && !ConditionRules.IsInvisible(Who))
            {
                Who.Animation.BodyModel.DrawDepth(Effect, LightView, LightProjection, BodyWorld);
            }

            DrawPeople(World, Who, Center, NearestPerson, Radius, LightView, LightProjection);
            IList<MapInfo> ListSelectedMaps = null;
            if (World != null && World.UpdatedMaps != null)
            {
                ListSelectedMaps = World.UpdatedMaps;
                BoundingFrustum LightSight = new BoundingFrustum(LightView * LightProjection);
                foreach (MapInfo ShownChunk in ListGroundCaster)
                {
                    HeightField Field = ShownChunk.Heights;
                    Vector3 Shift = ChunkOrigin.Near(ShownChunk);
                    BoundingBox Bounds = new BoundingBox(Shift + new Vector3(0f, Field.MinimumHeight, 0f), Shift + new Vector3((Field.SamplesX - 1) * Field.Spacing, Field.MaximumHeight, (Field.SamplesZ - 1) * Field.Spacing));
                    if (LightSight.Intersects(Bounds))
                    {
                        HeightDraw.DrawDepth(Device, ShownChunk, Matrix.CreateTranslation(GroundDrop) * LightView, LightProjection);
                    }
                }

                LandscapeView.DrawIslandDepth(Device, Matrix.CreateTranslation(GroundDrop) * LightView, LightProjection);
            }

            TownMass.DrawDepth(Device, Effect, LightView, LightProjection, CoversCity, Simplest, true);
            if (WithFurniture)
            {
                Furniture.DrawDepth(Device, Effect, LightView * LightProjection);
            }

            if (!UndergroundView.IsEnclosed)
            {
                ForestScatter.DrawShadows(Effect, ListSelectedMaps, LightView, LightProjection, Center, TreeRadius, true, false, PictureOptions.TreeShadows > 0);
            }
        }

        // Fills SkyMap with the casters around the eye seen straight down, from above the tallest of them over the ground, or from the
        // eye if it is higher, to SkyDepthBelow under the lower of the two. It keeps its view while the eye stays within its margin.
        void DrawSky(GraphicsDevice Device, NavMapGameManager World, PlayerCharacter Who, bool Body, Matrix BodyWorld, Vector3 Eye, float Ground, bool Moved, bool IsTurn)
        {
            Vector2 EyeFlat = new Vector2(Eye.X, Eye.Z);
            Vector2 HeldFlat = new Vector2(SkyHeldEye.X, SkyHeldEye.Z);
            bool Refit = Moved || !SkyDrawn || Vector2.Distance(EyeFlat, HeldFlat) > SkyRadius * HeldMargin || Math.Abs(Eye.Y - SkyHeldEye.Y) > SkyDepthBelow * 0.25f;
            if (!Refit && (!IsTurn || Turn % SkyRedrawTurns != 0))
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
                DrawCasters(Device, World, Who, Body, BodyWorld, SkyLightView, SkyLightProjection, Middle, 0f, SkyPeopleRadius, SkyRadius * 1.5f, Vector3.Down * GroundCastDrop, false, false);
            }

            SkyDrawn = true;
            SkyCast = true;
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
            EffectParameter Cells = Shade.Parameters["CloudCells"];
            if (Cells != null)
            {
                Cells.SetValue(SkyDraw.GetCloudCells(Shade.GraphicsDevice));
            }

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

        int GetRedrawTurns(int Index)
        {
            if (CoversCity)
            {
                return ArrayCityRedrawTurns[Index];
            }

            return ArrayRedrawTurns[Index];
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

        // Those between Nearest and Radius from the center that the view holds.
        void DrawPeople(NavMapGameManager World, PlayerCharacter Who, Vector3 Center, float Nearest, float Radius, Matrix View, Matrix Projection)
        {
            if (World == null || World.UpdatedMaps == null)
            {
                return;
            }

            float Limit = Radius * Radius;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (MapInfo UpdatedChunk in World.UpdatedMaps)
            {
                DrawPeopleOf(UpdatedChunk, Who, Center, Nearest, Limit, Sight, View, Projection);
            }

            foreach (MapInfo DistantChunk in World.DistantMaps)
            {
                DrawPeopleOf(DistantChunk, Who, Center, Nearest, Limit, Sight, View, Projection);
            }
        }

        void DrawPeopleOf(MapInfo Info, PlayerCharacter Who, Vector3 Center, float Nearest, float Limit, BoundingFrustum Sight, Matrix View, Matrix Projection)
        {
            if (Info == null || Info.People == null)
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(Info);
            for (int P = 0; P < Info.People.Count; P++)
            {
                PlayerCharacter Other = Info.People[P];
                if (Other == null || Other == Who || Other.Animation.BodyModel == null || Other.Combat.HiddenFromBattle || ConditionRules.IsInvisible(Other))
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

                // Where the feet are drawn takes a search for the ground under them, for those the view holds only.
                Vector3 Place = ChunkOrigin.ModelWorld(Other.Position, Shift);
                Vector3 Delta = Place - Center;
                Delta.Y = 0f;
                bool IsNearEnough = Delta.LengthSquared() <= Limit && Delta.LengthSquared() >= Nearest * Nearest;
                if (!IsNearEnough || !Sight.Intersects(new BoundingSphere(Place, PersonReach)))
                {
                    continue;
                }

                Matrix Body = Other.Rendering.GetBodyWorld(Shift);
                Other.Animation.BodyModel.DrawDepth(Effect, View, Projection, Body);
                if (Other.Animation.Troop != null)
                {
                    foreach (Matrix MemberWorld in Other.Animation.Troop.GetWorlds(Other, Body))
                    {
                        Other.Animation.BodyModel.DrawDepth(Effect, View, Projection, MemberWorld);
                    }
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
            DrawPeople(World, null, Eye, 0f, 20000f, View, Projection);
            TownMass.DrawDepth(Device, Effect, View, Projection, false, false, false);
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
