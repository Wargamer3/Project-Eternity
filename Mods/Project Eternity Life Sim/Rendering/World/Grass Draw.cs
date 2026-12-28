using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class GrassDraw
    {
        [ThreadStatic]
        static List<Structure> NearStructures;
        [ThreadStatic]
        static List<PieceGroup> NearGroups;

        [StructLayout(LayoutKind.Sequential)]
        struct GrassVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
            public Vector3 Bend;
            public Color GroundColor;

            public static readonly VertexDeclaration Declaration;

            public VertexDeclaration VertexDeclaration
            {
                get
                {
                    return Declaration;
                }
            }

            static GrassVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2,
                    VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 1),
                    new VertexElement(44, VertexElementFormat.Color, VertexElementUsage.Color, 0));
            }

        }

        sealed class Tuft
        {
            public Vector3[] Position;
            public Vector3[] Normal;
            public Vector2[] Uv;
            public int[] Index;
            public float MinY;
            public float MaxY;
        }

        sealed class Patch : IDisposable
        {
            public VertexBuffer Vertices;
            public IndexBuffer Indices;
            public int Triangles;
            public HeightField Surface;
            public int SurfaceRevision;
            public int MeadowRevision;
            public uint LastDraw;
            public int Grass;

            public void Dispose()
            {
                if (Vertices != null)
                {
                    Vertices.Dispose();
                    Vertices = null;
                }

                if (Indices != null)
                {
                    Indices.Dispose();
                    Indices = null;
                }

                Triangles = 0;
            }
        }

        const int TileSize = 256;
        const int StepSlots = 8;
        // The dropped weapons that press the grass at once, the nearest to the eye.
        const int WeaponSlots = 2;
        const float CrumbLife = 1.05f;
        const float CrumbGap = 8f;
        static GraphicsDevice GrassDevice;
        static Effect Effect;
        static Texture2D Texture;
        static Tuft Dense;
        static MeadowBlades MeadowMesh;
        static readonly Color[] ArrayGroundColors;
        static readonly List<MeadowBlades.Clump> ListMeadowClumps;
        const float ClumpStart = 230f;
        const float ClumpEnd = 385f;
        const float GrassViewDistance = 1055f;
        static bool Failed;
        static readonly Dictionary<MapInfo, Dictionary<Point, Patch>> DicChunkPatches;
        static readonly Dictionary<MapInfo, Dictionary<Point, Patch>> DicMeadowPatches;
        static readonly List<Point> ListExpiredTiles;
        static uint DrawNumber;
        static readonly List<MapInfo> Drop;
        static readonly List<GrassVertex> BuiltVerts;
        static readonly List<int> BuiltIndices;
        static readonly Vector4[] StepPack;
        static readonly Vector4[] MovePack;
        static readonly Body[] Bodies;
        static readonly bool[] BodyUsed;
        static readonly Track[] Tracks;
        static readonly Crumb[] Crumbs;
        static int CrumbNext;
        static int CrumbCount;
        static float LastClock;

        struct Body
        {
            public PlayerCharacter Who;
            public Vector3 Place;
            public Vector2 Move;
            public float Speed;
            public float Dist2;
        }

        struct Track
        {
            public PlayerCharacter Who;
            public Vector2 At;
            public Vector2 Crumb;
        }

        struct Crumb
        {
            public Vector2 At;
            public Vector2 Move;
            public float FeetY;
            public float Born;
        }

        static GrassDraw()
        {
            ArrayGroundColors = new Color[8];
            DicChunkPatches = new Dictionary<MapInfo, Dictionary<Point, Patch>>();
            ListMeadowClumps = new List<MeadowBlades.Clump>();
            DicMeadowPatches = new Dictionary<MapInfo, Dictionary<Point, Patch>>();
            ListExpiredTiles = new List<Point>();
            Drop = new List<MapInfo>();
            BuiltVerts = new List<GrassVertex>(8192);
            BuiltIndices = new List<int>(12288);
            StepPack = new Vector4[StepSlots];
            MovePack = new Vector4[StepSlots];
            Bodies = new Body[16];
            BodyUsed = new bool[16];
            Tracks = new Track[16];
            Crumbs = new Crumb[StepSlots];
        }


        public static void All(GraphicsDevice Device, MapInfo Info, Matrix View, Matrix Projection, Vector3 Eye)
        {
            if (Info == null)
            {
                return;
            }

            MapInfo[] ArraySingle = new MapInfo[1];
            ArraySingle[0] = Info;
            All(Device, ArraySingle, View, Projection, Eye);
        }

        public static void All(GraphicsDevice Device, IList<MapInfo> Maps, Matrix View, Matrix Projection, Vector3 Eye)
        {
            if (Device == null || Maps == null || Maps.Count == 0)
            {
                return;
            }

            if (PictureOptions.Grass <= 0)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || Texture == null || Dense == null)
            {
                return;
            }

            DrawNumber++;
            if ((DrawNumber & 63) == 0)
            {
                ReleaseUnusedTiles(DicChunkPatches);
                ReleaseUnusedTiles(DicMeadowPatches);
            }
            Matrix ViewProj = View * Projection;
            BoundingFrustum Frustum = new BoundingFrustum(ViewProj);
            Effect.Parameters["ViewProj"].SetValue(ViewProj);
            Effect.Parameters["WindTime"].SetValue(VegetationWeather.Seconds);
            Effect.Parameters["WindDir"].SetValue(VegetationWeather.GetWindDirection());
            Effect.Parameters["WindStrength"].SetValue(4f + Climate.Now.Strength);
            Effect.Parameters["SunDir"].SetValue(SkyDraw.KeyDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["Ambient"].SetValue(SkyDraw.SkyAmbient + SkyDraw.FillColor);
            Effect.Parameters["Eye"].SetValue(Eye);
            float GrassReach = PictureOptions.Reach;
            EffectParameter FadeNear = Effect.Parameters["FadeStart"];
            EffectParameter FadeFar = Effect.Parameters["FadeEnd"];
            if (FadeNear != null)
            {
                FadeNear.SetValue(860f * GrassReach);
            }

            if (FadeFar != null)
            {
                FadeFar.SetValue(1250f * GrassReach);
            }
            int Steps = Feet(Maps, Eye);
            Effect.Parameters["StepCount"].SetValue(Steps);
            Effect.Parameters["Steps"].SetValue(StepPack);
            Effect.Parameters["StepMove"].SetValue(MovePack);
            LifeSimRenderResources.Get(Device).Shadows.Apply(Effect);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            float Reach = GrassViewDistance * GrassReach;
            if (MeadowMesh != null)
            {
                DrawLayer(Device, Maps, Frustum, Eye, Reach, true, false);
            }
            DrawLayer(Device, Maps, Frustum, Eye, Reach, false, false);
        }

        // Draws the blades within Reach of the eye into a sun cascade, bent by the wind as the view draws them, so the turf and the tufts
        // shade the ground and each other. The footsteps are the ones the view drew last.
        public static void DrawDepth(GraphicsDevice Device, IList<MapInfo> Maps, Matrix LightView, Matrix LightProjection, Vector3 Eye, float Reach)
        {
            if (Device == null || Maps == null || Maps.Count == 0 || PictureOptions.Grass <= 0)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || Texture == null || Dense == null)
            {
                return;
            }

            Matrix LightViewProj = LightView * LightProjection;
            BoundingFrustum LightSight = new BoundingFrustum(LightViewProj);
            Effect.Parameters["ViewProj"].SetValue(LightViewProj);
            Effect.Parameters["WindTime"].SetValue(VegetationWeather.Seconds);
            Effect.Parameters["WindDir"].SetValue(VegetationWeather.GetWindDirection());
            Effect.Parameters["WindStrength"].SetValue(4f + Climate.Now.Strength);
            Effect.Parameters["Eye"].SetValue(Eye);
            Effect.Parameters["FadeStart"].SetValue(860f * PictureOptions.Reach);
            Effect.Parameters["FadeEnd"].SetValue(1250f * PictureOptions.Reach);
            float DepthReach = Math.Min(Reach, GrassViewDistance * PictureOptions.Reach);
            if (MeadowMesh != null)
            {
                DrawLayer(Device, Maps, LightSight, Eye, DepthReach, true, true);
            }
            DrawLayer(Device, Maps, LightSight, Eye, DepthReach, false, true);
        }

        static void DrawLayer(GraphicsDevice Device, IList<MapInfo> Maps, BoundingFrustum Frustum, Vector3 Eye, float Reach, bool Meadow, bool Depth)
        {
            float Band = ClumpEnd - ClumpStart;
            Vector2 HeightFade = Vector2.UnitY;
            string DepthSuffix = string.Empty;
            if (Depth)
            {
                DepthSuffix = "Depth";
            }
            if (Meadow)
            {
                Effect.CurrentTechnique = Effect.Techniques["Meadow" + DepthSuffix];
            }
            else
            {
                Effect.CurrentTechnique = Effect.Techniques["Grass" + DepthSuffix];
                if (MeadowMesh != null)
                {
                    HeightFade = new Vector2(-1f / Band, ClumpEnd / Band);
                    Reach = Math.Min(ClumpEnd, Reach);
                }
                Effect.Parameters["Clump"].SetValue(Texture);
                Effect.Parameters["HeightFade"].SetValue(HeightFade);
            }
            RenderCostFrame Costs = LifeSimRenderResources.Get(Device).Costs;
            string CostPrefix = "Grass ";
            if (Meadow)
            {
                CostPrefix = "Meadow ";
            }
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                for (int M = 0; M < Maps.Count; M++)
                {
                    MapInfo Info = Maps[M];
                    Vector3 Corner = ChunkOrigin.Shift(Info);
                    Effect.Parameters["ChunkOffset"].SetValue(ChunkOrigin.Near(Info));
                    Effect.Parameters["WorldCorner"].SetValue(new Vector2(Corner.X, Corner.Z));
                    Pass.Apply();
                    int DrawnPatches;
                    if (Depth)
                    {
                        PrepareTiles(Device, Frustum, Info, Eye, Reach, Meadow, true, out DrawnPatches);
                        continue;
                    }

                    Costs.BeginChunkGroup(Device, CostPrefix, Info, RenderCostFrame.Categories.Grass, "Grass");
                    PrepareTiles(Device, Frustum, Info, Eye, Reach, Meadow, true, out DrawnPatches);
                    Costs.EndGroup(Device, DrawnPatches, false);
                }
            }
        }

        static int Feet(IList<MapInfo> Maps, Vector3 Eye)
        {
            for (int S = 0; S < StepSlots; S++)
            {
                StepPack[S] = Vector4.Zero;
                MovePack[S] = Vector4.Zero;
            }

            float Now = VegetationWeather.Seconds;
            float Dt = Now - LastClock;
            LastClock = Now;
            if (Dt < 0.001f || Dt > 0.5f)
            {
                Dt = 0f;
            }

            int BodyCount = 0;
            for (int M = 0; M < Maps.Count; M++)
            {
                MapInfo Info = Maps[M];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Info.People.Count && BodyCount < Bodies.Length; P++)
                {
                    PlayerCharacter Who = Info.People[P];
                    if (Who == null || Who.Combat.HiddenFromBattle)
                    {
                        continue;
                    }

                    Vector3 World = ChunkOrigin.ModelWorld(Who.Position, ChunkOrigin.Shift(Info));
                    Vector3 Place = WorldAnchor.Render(World);
                    Vector2 At = new Vector2(World.X, World.Z);
                    Vector2 Move = new Vector2(Who.Movement.MovementSpeed.X + Who.Movement.ExternalSpeed.X, Who.Movement.MovementSpeed.Y + Who.Movement.ExternalSpeed.Y);
                    int Follow = Followed(Who);
                    if (Follow >= 0 && Dt > 0f)
                    {
                        Vector2 StepDelta = (At - Tracks[Follow].At) / Dt;
                        if (StepDelta.LengthSquared() > Move.LengthSquared())
                        {
                            Move = StepDelta;
                        }
                    }

                    float Speed = Move.Length();
                    if (Speed > 80f)
                    {
                        Move *= 80f / Speed;
                        Speed = 80f;
                    }
                    Bodies[BodyCount].Who = Who;
                    Bodies[BodyCount].Place = Place;
                    Bodies[BodyCount].Move = Move;
                    Bodies[BodyCount].Speed = Speed;
                    float DX = Place.X - Eye.X;
                    float DZ = Place.Z - Eye.Z;
                    Bodies[BodyCount].Dist2 = DX * DX + DZ * DZ;
                    BodyUsed[BodyCount] = false;
                    BodyCount++;
                    Trail(Who, At, Move, Place.Y, Speed, Now);
                }
            }

            for (int B = BodyCount; B < Bodies.Length; B++)
            {
                Bodies[B].Who = null;
            }

            Release();
            int Slot = 0;
            int Guard = 0;
            while (Slot < 4 && Guard < BodyCount)
            {
                int Best = -1;
                float BestDist = float.MaxValue;
                for (int B = 0; B < BodyCount; B++)
                {
                    if (BodyUsed[B] || Bodies[B].Dist2 >= BestDist)
                    {
                        continue;
                    }

                    Best = B;
                    BestDist = Bodies[B].Dist2;
                }

                if (Best < 0)
                {
                    break;
                }

                BodyUsed[Best] = true;
                WriteStep(Slot, Bodies[Best].Place, Bodies[Best].Move, 24f + Math.Min(Bodies[Best].Speed * 0.2f, 12f), MathHelper.Clamp(0.75f + Bodies[Best].Speed / 34f, 0.75f, 1.25f));
                Slot++;
                Guard++;
            }

            Slot = PressUnderWeapons(Maps, Eye, Slot);
            for (int N = 0; N < CrumbCount && Slot < StepSlots; N++)
            {
                int Index = CrumbNext - 1 - N;
                if (Index < 0)
                {
                    Index += StepSlots;
                }

                Crumb Mark = Crumbs[Index];
                float Life = 1f - (Now - Mark.Born) / CrumbLife;
                if (Life <= 0f)
                {
                    continue;
                }

                WriteStep(Slot, WorldAnchor.Render(new Vector3(Mark.At.X, Mark.FeetY, Mark.At.Y)), Mark.Move, 22f, Life * 0.9f);
                Slot++;
            }

            return Slot;
        }

        // Lays the grass down under the weapons on the ground, which it would hide. Returns the first slot left free.
        static int PressUnderWeapons(IList<MapInfo> Maps, Vector3 Eye, int Slot)
        {
            const float WeaponReach = 30f;
            const float WeaponStrength = 1.25f;
            float NearestDistance = -1f;
            for (int W = 0; W < WeaponSlots; W++)
            {
                // The nearest weapon that is farther than the one of the slot before.
                float PreviousDistance = NearestDistance;
                Vector3 NearestPlace = Vector3.Zero;
                NearestDistance = GrassViewDistance * GrassViewDistance;
                foreach (MapInfo ActiveMap in Maps)
                {
                    foreach (DroppedWeapon ActiveDrop in ActiveMap.ListDroppedWeapon)
                    {
                        Vector3 Place = ChunkOrigin.ModelWorld(ActiveDrop.Position, ChunkOrigin.Near(ActiveMap));
                        float Distance = Vector3.DistanceSquared(Place, Eye);
                        if (Distance > PreviousDistance && Distance < NearestDistance)
                        {
                            NearestDistance = Distance;
                            NearestPlace = Place;
                        }
                    }
                }

                if (NearestDistance >= GrassViewDistance * GrassViewDistance)
                {
                    return Slot;
                }

                WriteStep(Slot, NearestPlace, Vector2.Zero, WeaponReach, WeaponStrength);
                Slot++;
            }

            return Slot;
        }

        static void WriteStep(int Slot, Vector3 Place, Vector2 Move, float Reach, float Strength)
        {
            StepPack[Slot] = new Vector4(Place.X, Place.Y, Place.Z, Strength);
            MovePack[Slot] = new Vector4(Move.X, Move.Y, Reach, 0f);
        }

        static void Trail(PlayerCharacter Who, Vector2 At, Vector2 Move, float FeetY, float Speed, float Now)
        {
            int Follow = Followed(Who);
            if (Follow < 0)
            {
                for (int T = 0; T < Tracks.Length; T++)
                {
                    if (Tracks[T].Who == null)
                    {
                        Tracks[T].Who = Who;
                        Tracks[T].At = At;
                        Tracks[T].Crumb = At;
                        return;
                    }
                }

                return;
            }

            Vector2 Delta = At - Tracks[Follow].Crumb;
            if (Speed > 5f && Delta.LengthSquared() > CrumbGap * CrumbGap)
            {
                Crumbs[CrumbNext].At = Tracks[Follow].At;
                Crumbs[CrumbNext].Move = Move;
                Crumbs[CrumbNext].FeetY = FeetY;
                Crumbs[CrumbNext].Born = Now;
                CrumbNext++;
                if (CrumbNext >= StepSlots)
                {
                    CrumbNext = 0;
                }

                if (CrumbCount < StepSlots)
                {
                    CrumbCount++;
                }

                Tracks[Follow].Crumb = At;
            }

            Tracks[Follow].At = At;
        }

        static int Followed(PlayerCharacter Who)
        {
            for (int T = 0; T < Tracks.Length; T++)
            {
                if (Tracks[T].Who == Who)
                {
                    return T;
                }
            }

            return -1;
        }

        static void Release()
        {
            for (int T = 0; T < Tracks.Length; T++)
            {
                if (Tracks[T].Who == null)
                {
                    continue;
                }

                bool Still = false;
                for (int B = 0; B < Bodies.Length; B++)
                {
                    if (Bodies[B].Who == Tracks[T].Who)
                    {
                        Still = true;
                        break;
                    }
                }

                if (!Still)
                {
                    Tracks[T].Who = null;
                }
            }
        }

        // DrawnPatches tells how many patches Draw drew.
        static void PrepareTiles(GraphicsDevice Device, BoundingFrustum Frustum, MapInfo Info, Vector3 Eye, float Reach, bool Meadow, bool Draw, out int DrawnPatches)
        {
            DrawnPatches = 0;
            if (Info == null || !Span(Info, out float SpanX, out float SpanZ))
            {
                return;
            }

            Vector3 Shift = ChunkOrigin.Near(Info);
            Vector2 LocalEye = new Vector2(Eye.X - Shift.X, Eye.Z - Shift.Z);
            // Include overhanging blades and their wind and foot displacement at tile edges.
            const float Margin = 48f;
            float Extent = Reach + Margin;
            int FirstX = Math.Max(0, Convert.ToInt32(Math.Floor((LocalEye.X - Extent) / TileSize)));
            int FirstZ = Math.Max(0, Convert.ToInt32(Math.Floor((LocalEye.Y - Extent) / TileSize)));
            int LastX = Math.Min(Convert.ToInt32(Math.Ceiling(SpanX / TileSize)) - 1, Convert.ToInt32(Math.Floor((LocalEye.X + Extent) / TileSize)));
            int LastZ = Math.Min(Convert.ToInt32(Math.Ceiling(SpanZ / TileSize)) - 1, Convert.ToInt32(Math.Floor((LocalEye.Y + Extent) / TileSize)));
            float Bottom = Info.Heights.MinimumHeight - Margin;
            float Top = Info.Heights.MaximumHeight + Margin;
            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                for (int X = FirstX; X <= LastX; X++)
                {
                    Vector2 Min = new Vector2(X * TileSize, Z * TileSize);
                    Vector2 Max = Vector2.Min(Min + new Vector2(TileSize), new Vector2(SpanX, SpanZ));
                    float TileDistanceSquared = Vector2.DistanceSquared(LocalEye, Vector2.Clamp(LocalEye, Min, Max));
                    if (TileDistanceSquared > Extent * Extent)
                    {
                        continue;
                    }
                    BoundingBox Bounds = new BoundingBox(Shift + new Vector3(Min.X - Margin, Bottom, Min.Y - Margin), Shift + new Vector3(Max.X + Margin, Top, Max.Y + Margin));
                    if (Frustum.Contains(Bounds) == ContainmentType.Disjoint)
                    {
                        continue;
                    }
                    Patch Field = Ready(Device, Info, new Point(X, Z), Min, Max, Meadow);
                    if (!Draw)
                    {
                        continue;
                    }
                    if (Meadow && Field.Vertices != null)
                    {
                        MeadowMesh.Draw(Device, Field.Vertices, TileDistanceSquared > ClumpEnd * ClumpEnd);
                        DrawnPatches++;
                    }
                    else if (Field.Triangles > 0)
                    {
                        Device.SetVertexBuffer(Field.Vertices);
                        Device.Indices = Field.Indices;
                        Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Field.Triangles);
                        DrawnPatches++;
                    }
                }
            }
        }

        static Patch Ready(GraphicsDevice Device, MapInfo Info, Point Tile, Vector2 Min, Vector2 Max, bool Meadow)
        {
            Dictionary<MapInfo, Dictionary<Point, Patch>> DicPatches = DicChunkPatches;
            if (Meadow)
            {
                DicPatches = DicMeadowPatches;
            }
            if (!DicPatches.TryGetValue(Info, out Dictionary<Point, Patch> DicTiles))
            {
                DicTiles = new Dictionary<Point, Patch>();
                DicPatches.Add(Info, DicTiles);
            }
            if (!DicTiles.TryGetValue(Tile, out Patch Field))
            {
                Field = new Patch();
                DicTiles.Add(Tile, Field);
            }
            else if (Field.Surface == Info.Heights && Field.SurfaceRevision == Info.Heights.SurfaceRevision && Field.MeadowRevision == GetMeadowRevision()
                && Field.Grass == PictureOptions.Grass)
            {
                Field.LastDraw = DrawNumber;
                return Field;
            }

            Field.Dispose();
            Field.LastDraw = DrawNumber;
            Field.Surface = Info.Heights;
            Field.SurfaceRevision = Info.Heights.SurfaceRevision;
            Field.MeadowRevision = GetMeadowRevision();
            Field.Grass = PictureOptions.Grass;
            Fill(Info, Min, Max, Meadow);
            if (Meadow)
            {
                if (ListMeadowClumps.Count > 0)
                {
                    Field.Vertices = new VertexBuffer(Device, MeadowBlades.Clump.Declaration, ListMeadowClumps.Count, BufferUsage.WriteOnly);
                    Field.Vertices.SetData(ListMeadowClumps.ToArray());
                }
                return Field;
            }
            if (BuiltVerts.Count < 3 || BuiltIndices.Count < 3)
            {
                return Field;
            }

            Field.Vertices = new VertexBuffer(Device, GrassVertex.Declaration, BuiltVerts.Count, BufferUsage.WriteOnly);
            Field.Vertices.SetData(BuiltVerts.ToArray());
            Field.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, BuiltIndices.Count, BufferUsage.WriteOnly);
            Field.Indices.SetData(BuiltIndices.ToArray());
            Field.Triangles = BuiltIndices.Count / 3;
            return Field;
        }

        static int GetMeadowRevision()
        {
            if (WorldStream.Slot == null)
            {
                return 0;
            }

            return WorldStream.Slot.Meadows.Revision;
        }

        static void Fill(MapInfo Info, Vector2 Min, Vector2 Max, bool MeadowLayer)
        {
            ListMeadowClumps.Clear();
            BuiltVerts.Clear();
            BuiltIndices.Clear();
            HeightField Field = Info.Heights;
            Vector3 ChunkCorner = ChunkOrigin.Shift(Info);
            float NorthWest = ForestCanopy.GroundShade(Info, ChunkCorner.X + Min.X, ChunkCorner.Z + Min.Y);
            float NorthEast = ForestCanopy.GroundShade(Info, ChunkCorner.X + Max.X, ChunkCorner.Z + Min.Y);
            float SouthWest = ForestCanopy.GroundShade(Info, ChunkCorner.X + Min.X, ChunkCorner.Z + Max.Y);
            float SouthEast = ForestCanopy.GroundShade(Info, ChunkCorner.X + Max.X, ChunkCorner.Z + Max.Y);
            float SpanX = (Field.SamplesX - 1) * Field.Spacing;
            float SpanZ = (Field.SamplesZ - 1) * Field.Spacing;
            bool Woods = Info.Forest != null && Info.Forest.HasTrees && Info.Forest.Density >= 0.2f;
            int Rows = Convert.ToInt32(12f / PictureOptions.GrassGap);
            if (MeadowLayer)
            {
                Rows += 2;
            }
            float Place = TileSize / Convert.ToSingle(Rows);
            int SeedX = Info.ChunkX * 13 + 3;
            int SeedZ = Info.ChunkZ * 29 + 7;
            List<MeadowZone> ListNearZone = new List<MeadowZone>();
            if (WorldStream.Slot != null)
            {
                Vector2 WorldCorner = new Vector2(ChunkCorner.X, ChunkCorner.Z);
                ListNearZone = WorldStream.Slot.Meadows.GetZonesIn(WorldCorner + Min, WorldCorner + Max);
            }

            for (float Z = Min.Y + Place * 0.5f; Z < Max.Y; Z += Place)
            {
                for (float X = Min.X + Place * 0.5f; X < Max.X; X += Place)
                {
                    int CellX = Convert.ToInt32(MathF.Floor(X));
                    int CellZ = Convert.ToInt32(MathF.Floor(Z));
                    float LocalX = X + (Hash(SeedX + CellX, SeedZ + CellZ) - 0.5f) * Place * 0.7f;
                    float LocalZ = Z + (Hash(SeedZ + CellZ, SeedX + CellX) - 0.5f) * Place * 0.7f;
                    if (LocalX < 1f || LocalZ < 1f || LocalX >= SpanX - 1f || LocalZ >= SpanZ - 1f)
                    {
                        continue;
                    }

                    float Across = (LocalX - Min.X) / (Max.X - Min.X);
                    float Down = (LocalZ - Min.Y) / (Max.Y - Min.Y);
                    float CanopyShade = MathHelper.Lerp(MathHelper.Lerp(NorthWest, NorthEast, Across), MathHelper.Lerp(SouthWest, SouthEast, Across), Down);
                    // Under the crowns the forest floor takes the ground: the grass thins with the open sky, to a few blades in the deepest shade.
                    float Openness = MathHelper.Clamp((CanopyShade - ForestCanopy.DeepestGroundShade) / (1f - ForestCanopy.DeepestGroundShade), 0f, 1f);
                    float KeptShare = MathHelper.Lerp(0.08f, 1f, Openness);
                    if (CanopyShade < 1f && Hash(CellX + SeedX + 79, CellZ + SeedZ - 59) > KeptShare * KeptShare)
                    {
                        continue;
                    }

                    // Broad swathes of taller plants grade into short, open meadow.
                    float GroundX = LocalX + Info.ChunkX * SpanX;
                    float GroundZ = LocalZ + Info.ChunkZ * SpanZ;
                    float Cover = 0.5f + 0.25f * MathF.Sin(GroundX * 0.012f + GroundZ * 0.014f) + 0.25f * MathF.Sin(GroundZ * 0.019f - GroundX * 0.007f);
                    if (!MeadowLayer && Hash(CellX + SeedZ, CellZ - SeedX) > 0.24f + Cover * 0.76f)
                    {
                        continue;
                    }
                    MeadowLook Look = WorldMeadows.GetLook(ListNearZone, new Vector2(ChunkCorner.X + LocalX, ChunkCorner.Z + LocalZ));
                    if (Look.BladeHeight < WorldMeadows.SmallestBladeHeight || Hash(CellX - SeedZ + 31, CellZ + SeedX + 67) < Look.BareShare * 1.4f - 0.2f)
                    {
                        continue;
                    }

                    float Height;
                    float SlopeX;
                    float SlopeY;
                    if (!Field.Sample(LocalX, LocalZ, out Height, out SlopeX, out SlopeY))
                    {
                        continue;
                    }
                    if (Field.Excavation != null && Field.Excavation.GetDensity(Field, new Vector3(LocalX, Height, LocalZ)) > 0.1f)
                    {
                        continue;
                    }

                    if (SlopeX * SlopeX + SlopeY * SlopeY > 0.95f)
                    {
                        continue;
                    }

                    Vector4 Blend = Field.ReadBlend(LocalX, LocalZ);
                    if (Blend.W > 0.42f || Blend.Z > 0.75f)
                    {
                        continue;
                    }

                    // The trails of an open dungeon floor.
                    if (Info.Landscape != null && Hash(CellX - SeedZ + 31, CellZ + SeedX + 67) < Blend.Y * 1.5f - 0.2f)
                    {
                        continue;
                    }

                    float NormalY = 1f / MathF.Sqrt(1f + SlopeX * SlopeX + SlopeY * SlopeY);
                    Vector4 Soil = TerrainMaterials.SoilMix(Height, NormalY, 0f) * Blend.Y;
                    float Meadow = Soil.X * TerrainMaterials.MeadowWeight(Height, NormalY);
                    float Grass = Blend.X + Meadow;
                    if (Woods)
                    {
                        if (Blend.Y - Meadow > 0.82f && Grass < 0.08f)
                        {
                            continue;
                        }
                    }
                    else if (Grass < 0.18f)
                    {
                        continue;
                    }

                    if (Wet(Info, Field, LocalX, LocalZ) || Blocked(Info, LocalX, LocalZ))
                    {
                        continue;
                    }

                    float Variation = Hash(CellX * 3 + 1, CellZ * 5 + 2);
                    float TuftHeight = (0.14f + Cover * 0.14f + Variation * 0.04f) * PracticeMath.UnitsPerMeter * Look.BladeHeight;
                    float Yaw = Hash(CellZ + 11, CellX + 19) * 6.2831853f;
                    float Phase = Hash(CellX + 41, CellZ + 17) * 6.2831853f;
                    Vector3 Feet = new Vector3(LocalX, Height - 0.35f, LocalZ);
                    Color GroundColor = TerrainMaterials.GrassGroundColor(ChunkCorner.X + LocalX, ChunkCorner.Z + LocalZ, ArrayGroundColors, Blend, Soil, Meadow);
                    GroundColor = new Color(GroundColor.ToVector3() * Look.Tint * CanopyShade);
                    GroundColor.A = GetLeafColorShare(Look.Tint);
                    if (MeadowLayer)
                    {
                        ListMeadowClumps.Add(new MeadowBlades.Clump(Feet, TuftHeight, Place * 1.22f, Yaw, new Vector2(SlopeX, SlopeY), GroundColor));
                    }
                    else
                    {
                        float WidthScale = 27f + Cover * 26f + Variation * 11f;
                        Plant(Dense, Feet, WidthScale, TuftHeight, Yaw, Phase, GroundColor, new Vector2(SlopeX, SlopeY));
                    }
                }
            }
        }

        // A leaf keeps its own color in the common grass, and follows the ground where a zone changes it.
        static byte GetLeafColorShare(Vector3 Tint)
        {
            Vector3 Change = Tint - Vector3.One;
            float Largest = Math.Max(Math.Abs(Change.X), Math.Max(Math.Abs(Change.Y), Math.Abs(Change.Z)));
            return Convert.ToByte(255f * MathHelper.Clamp(1f - Largest * 2f, 0.12f, 1f));
        }

        static void Plant(Tuft Mesh, Vector3 Feet, float WidthScale, float TuftHeight, float Yaw, float Phase, Color GroundColor, Vector2 GroundSlope)
        {
            int Room = Mesh.Position.Length;
            if (BuiltVerts.Count + Room > 220000)
            {
                return;
            }

            int Base = BuiltVerts.Count;
            float Turn = (float)Math.Cos(Yaw);
            float Spin = (float)Math.Sin(Yaw);
            float Tall = Mesh.MaxY - Mesh.MinY;
            if (Tall < 0.0001f)
            {
                Tall = 1f;
            }

            for (int P = 0; P < Room; P++)
            {
                Vector3 Local = Mesh.Position[P];
                float X = Local.X * WidthScale;
                float Z = Local.Z * WidthScale;
                Vector3 Normal = Mesh.Normal[P];
                GrassVertex Vertex = new GrassVertex();
                float OffsetX = Turn * X + Spin * Z;
                float OffsetZ = -Spin * X + Turn * Z;
                float BladeFraction = (Local.Y - Mesh.MinY) / Tall;
                float BladeHeight = BladeFraction * TuftHeight;
                float RootHeight = Feet.Y + OffsetX * GroundSlope.X + OffsetZ * GroundSlope.Y;
                Vertex.Position = new Vector3(Feet.X + OffsetX, RootHeight + BladeHeight, Feet.Z + OffsetZ);
                Vertex.Normal = new Vector3(Turn * Normal.X + Spin * Normal.Z, Normal.Y, -Spin * Normal.X + Turn * Normal.Z);
                Vertex.Uv = Mesh.Uv[P];
                Vertex.GroundColor = GroundColor;
                Vertex.Bend = new Vector3(BladeFraction, Phase, BladeHeight);
                BuiltVerts.Add(Vertex);
            }

            for (int I = 0; I < Mesh.Index.Length; I++)
            {
                BuiltIndices.Add(Base + Mesh.Index[I]);
            }
        }

        static bool Wet(MapInfo Info, HeightField Field, float X, float Z)
        {
            if (Info.Water == null)
            {
                return false;
            }

            for (int W = 0; W < Info.Water.Count; W++)
            {
                WaterVolume Volume = Info.Water[W];
                if (Volume != null && Volume.Covers(Field, X, Z))
                {
                    return true;
                }
            }

            return false;
        }

        static bool Blocked(MapInfo Info, float X, float Z)
        {
            if (Info == null)
            {
                return false;
            }

            if (NearStructures == null)
            {
                NearStructures = new List<Structure>();
                NearGroups = new List<PieceGroup>();
            }

            NearGroups.Clear();
            StructureWorld.Near(Info, X - 128f, Z - 128f, X + 128f, Z + 128f, NearStructures, NearGroups);
            foreach (PieceGroup ActiveGroup in NearGroups)
            {
                foreach (BuildingItem NearbyBuilding in ActiveGroup.Buildings)
                {
                    if (NearbyBuilding == null)
                    {
                        continue;
                    }

                    float Reach = 48f;
                    if (!string.IsNullOrEmpty(NearbyBuilding.Model) && NearbyBuilding.Model.IndexOf("Medieval Village Pack", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (NearbyBuilding.Model.IndexOf("Props", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Reach = 36f;
                        }
                        else
                        {
                            Reach = 120f;
                        }
                    }

                    float DX = NearbyBuilding.Position.X + ActiveGroup.Shift.X - X;
                    float DZ = NearbyBuilding.Position.Y + ActiveGroup.Shift.Y - Z;
                    if (DX * DX + DZ * DZ < Reach * Reach)
                    {
                        return true;
                    }
                }

                // Nothing grows on the steps of a dungeon's entrance.
                foreach (FurnitureItem NearbyFurniture in ActiveGroup.Furniture)
                {
                    bool IsEntrance = NearbyFurniture.Interaction == "Dungeon Gate" || DungeonStairs.IsDoorway(NearbyFurniture.Interaction);
                    if (IsEntrance && NearbyFurniture.FootprintContains(X - ActiveGroup.Shift.X, Z - ActiveGroup.Shift.Y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool Span(MapInfo Info, out float SpanX, out float SpanZ)
        {
            SpanX = 0f;
            SpanZ = 0f;
            if (Info.Heights == null || Info.Heights.Spacing <= 0.01f)
            {
                return false;
            }

            SpanX = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
            SpanZ = (Info.Heights.SamplesZ - 1) * Info.Heights.Spacing;
            return SpanX > 1f && SpanZ > 1f;
        }

        public static void Forget(MapInfo Info)
        {
            Forget(Info, DicChunkPatches);
            Forget(Info, DicMeadowPatches);
        }

        static void Forget(MapInfo Info, Dictionary<MapInfo, Dictionary<Point, Patch>> DicPatches)
        {
            if (Info == null || !DicPatches.Remove(Info, out Dictionary<Point, Patch> DicTiles))
            {
                return;
            }
            foreach (Patch LoadedTile in DicTiles.Values)
            {
                LoadedTile.Dispose();
            }
        }

        static void ReleaseUnusedTiles(Dictionary<MapInfo, Dictionary<Point, Patch>> DicPatches)
        {
            Drop.Clear();
            foreach (KeyValuePair<MapInfo, Dictionary<Point, Patch>> ChunkTiles in DicPatches)
            {
                ListExpiredTiles.Clear();
                foreach (KeyValuePair<Point, Patch> Tile in ChunkTiles.Value)
                {
                    if (DrawNumber - Tile.Value.LastDraw > 128)
                    {
                        Tile.Value.Dispose();
                        ListExpiredTiles.Add(Tile.Key);
                    }
                }
                foreach (Point ExpiredTile in ListExpiredTiles)
                {
                    ChunkTiles.Value.Remove(ExpiredTile);
                }
                if (ChunkTiles.Value.Count == 0)
                {
                    Drop.Add(ChunkTiles.Key);
                }
            }
            foreach (MapInfo EmptyChunk in Drop)
            {
                DicPatches.Remove(EmptyChunk);
            }
        }

        static float Hash(int X, int Z)
        {
            int N = X * 374761393 + Z * 668265263;
            N = (N ^ (N >> 13)) * 1274126177;
            return (N & 0x7fffffff) / 2147483647f;
        }

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        internal static void WarmView(GraphicsDevice Device, MapInfo Chunk, BoundingFrustum Sight, Vector3 Eye)
        {
            if (PictureOptions.Grass <= 0 || Effect == null || Failed || Texture == null || Dense == null)
            {
                return;
            }

            float Reach = GrassViewDistance * PictureOptions.Reach;
            int DrawnPatches;
            if (MeadowMesh != null)
            {
                PrepareTiles(Device, Sight, Chunk, Eye, Reach, true, false, out DrawnPatches);
                Reach = Math.Min(ClumpEnd, Reach);
            }
            PrepareTiles(Device, Sight, Chunk, Eye, Reach, false, false, out DrawnPatches);
        }

        static void ReleaseGrass(object Sender, EventArgs Arguments)
        {
            GrassDevice.Disposing -= ReleaseGrass;
            Drop.Clear();
            Drop.AddRange(DicChunkPatches.Keys);
            Drop.AddRange(DicMeadowPatches.Keys);
            foreach (MapInfo LoadedChunk in Drop)
            {
                Forget(LoadedChunk);
            }
            Drop.Clear();
            if (MeadowMesh != null)
            {
                MeadowMesh.Dispose();
                MeadowMesh = null;
            }
            if (Texture != null)
            {
                Texture.Dispose();
                Texture = null;
            }
            if (Effect != null)
            {
                Effect.Dispose();
                Effect = null;
            }
            Dense = null;
            Failed = false;
            GrassDevice = null;
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (GrassDevice != Device)
            {
                if (GrassDevice != null)
                {
                    ReleaseGrass(GrassDevice, EventArgs.Empty);
                }
                GrassDevice = Device;
                GrassDevice.Disposing += ReleaseGrass;
            }
            if ((Effect != null && Texture != null && Dense != null) || Failed)
            {
                return;
            }

            try
            {
                string Shader = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "Grass.mgfx");
                string Model = Path.Combine(WorldSlot.ModelsRoot(), "Grass", "Grass 2.glb");
                if (!File.Exists(Shader) || !File.Exists(Model))
                {
                    Failed = true;
                    return;
                }

                if (Effect == null)
                {
                    Effect = new Effect(Device, File.ReadAllBytes(Shader));
                }

                if (Dense == null)
                {
                    TerrainMaterials.ReadMaterialColors(Device, ArrayGroundColors);
                    byte[] ArrayImage;
                    Dense = Load(Model, out ArrayImage);
                    if (Dense == null || ArrayImage == null)
                    {
                        Failed = true;
                        return;
                    }

                    if (Texture == null)
                    {
                        using (MemoryStream Stream = new MemoryStream(ArrayImage))
                        {
                            Texture2D Full = Texture2D.FromStream(Device, Stream);
                            Texture = WithMips(Device, Full);
                        }
                    }
                }

            }
            catch (Exception)
            {
                Failed = true;
                return;
            }

            try
            {
                MeadowMesh = new MeadowBlades(Device);
            }
            catch (Exception)
            {
                MeadowMesh = null;
            }
        }

    }
}
