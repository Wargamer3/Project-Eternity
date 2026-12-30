using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Town roads drawn on the horizon sheet. The ribbon is wider than the path piece so it still reads past the near world.
    /// Heights under the stretch ahead of the bike open without trees, physics, or people.
    /// </summary>
    public static class RoadRibbon
    {
        // A corner of a face being cut down, with its distance across the road.
        sealed class RoadCorner
        {
            public readonly Vector2 Position;
            public readonly float Lateral;

            public RoadCorner(Vector2 Position, float Lateral)
            {
                this.Position = Position;
                this.Lateral = Lateral;
            }

            public static RoadCorner Midpoint(RoadCorner First, RoadCorner Second)
            {
                return new RoadCorner((First.Position + Second.Position) * 0.5f, (First.Lateral + Second.Lateral) * 0.5f);
            }
        }

        // The roads of one width and surface. Lift keeps the roads that cross each other in the same order.
        sealed class StripKind
        {
            public readonly float Radius;
            public readonly float Lift;
            public readonly float Cobbled;
            public readonly List<Vector2[]> ListSpan;

            public StripKind(float Radius, float Lift, float Cobbled)
            {
                this.Radius = Radius;
                this.Lift = Lift;
                this.Cobbled = Cobbled;
                ListSpan = new List<Vector2[]>();
            }
        }

        // The faces of the strips that lie on one chunk, drawn with that chunk's ground maps.
        sealed class StripRange
        {
            public MapInfo Ground;
            public int FirstIndex;
            public int Triangles;
        }

        // The strip's corners that take their light from one chunk, rewritten only when that chunk is relit.
        sealed class StripLight
        {
            public MapInfo Ground;
            public int FirstVertex;
            public int Vertices;
            public int LitRevision;
        }

        // A stretch of a town road between two of its route points, listed in each cell it crosses.
        sealed class RouteSegment
        {
            public Vector2 Start;
            public Vector2 End;

            public float DistanceSquared(Vector2 Position)
            {
                Vector2 Run = End - Start;
                float RunLengthSquared = Run.LengthSquared();
                float Along = 0f;
                if (RunLengthSquared > 0f)
                {
                    Along = MathHelper.Clamp(Vector2.Dot(Position - Start, Run) / RunLengthSquared, 0f, 1f);
                }

                return Vector2.DistanceSquared(Position, Start + Run * Along);
            }
        }

        const int Format = 1;
        const float HalfWidth = 64f;
        // The ribbon keeps its place on the screen but its depth is taken at this share of its distance, so it shows over the far ground it lies on,
        // whose patches thin out with distance, and still hides behind the hills and the water in front of it.
        const float DepthShare = 0.995f;
        const float Keep = 256f;
        const float Bend = 0.35f;
        public const float OnRoad = 160f;
        public const float Join = 80f;
        const float RouteCell = 1024f;
        // How far a road tile's center may sit from a route and still be one of the tiles laid along it.
        const float RouteTolerance = 2f;

        static readonly List<Vector2[]> Lines;
        static readonly List<int> AheadX;
        static readonly List<int> AheadZ;
        static Vector2[][] Cache;

        public static Vector2[][] Routes
        {
            get
            {
                return Cache;
            }
        }
        internal static IReadOnlyList<Vector2[]> GeneratedRoutes => Lines;

        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static int Triangles;
        static bool MeshReady;
        static VertexBuffer NearVertices;
        static IndexBuffer NearIndices;
        static int NearStamp;
        static bool NearReady;
        // The dirt roads near the camera, one continuous strip drawn in place of their tile models, grouped by the ground under them.
        static VertexBuffer StripVertices;
        static IndexBuffer StripIndices;
        static RoadVertex[] ArrayStripPoints;
        static readonly List<StripRange> ListStripRanges;
        static readonly List<StripLight> ListStripLights;
        static int StripLitRevision;
        // The route segments by cell, for telling which distant road tiles the ribbon already draws.
        static readonly Dictionary<Point, List<RouteSegment>> DicSegmentsByCell;
        static Vector2[][] IndexedRoutes;

        static RoadRibbon()
        {
            ListStripRanges = new List<StripRange>();
            ListStripLights = new List<StripLight>();
            DicSegmentsByCell = new Dictionary<Point, List<RouteSegment>>();
            Lines = new List<Vector2[]>();
            AheadX = new List<int>();
            AheadZ = new List<int>();
            Cache = Array.Empty<Vector2[]>();
        }


        public static void Clear()
        {
            Lines.Clear();
            Cache = Array.Empty<Vector2[]>();
            MeshReady = false;
            ReleaseTileJoints();
            Release();
        }

        public static void Add(IList<Vector2> Points)
        {
            Vector2[] ArrayKept = Thin(Points);
            if (ArrayKept.Length >= 2)
            {
                Lines.Add(ArrayKept);
            }
        }

        internal static void AddTownRoad(List<Vector2> ListRoute)
        {
            // Each bend separates two verified dry stretches, including shallow turns around banks.
            Lines.Add(ListRoute.ToArray());
        }

        internal static void EditRoutes(Vector2[][] ArrayRoutes)
        {
            Lines.Clear();
            Lines.AddRange(ArrayRoutes);
            Cache = ArrayRoutes;
            MeshReady = false;
            ReleaseTileJoints();
            Release();
        }

        public static void Write(WorldSlot Slot)
        {
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }
        
        
            Directory.CreateDirectory(Slot.Folder);
            string TemporaryPath = Slot.RoadsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream Stream = new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write))
                {
                    using (BinaryWriter BW = new BinaryWriter(Stream))
                    {
                        BW.Write((byte)'L');
                        BW.Write((byte)'R');
                        BW.Write((byte)'D');
                        BW.Write((byte)'1');
                        BW.Write(Format);
                        BW.Write(Lines.Count);
                        for (int L = 0; L < Lines.Count; L++)
                        {
                            Vector2[] ArrayLine = Lines[L];
                            BW.Write(ArrayLine.Length);
                            for (int I = 0; I < ArrayLine.Length; I++)
                            {
                                BW.Write(ArrayLine[I].X);
                                BW.Write(ArrayLine[I].Y);
                            }
                        }
                    }
                }
                File.Move(TemporaryPath, Slot.RoadsPath, true);
            }
            finally
            {
                if (File.Exists(TemporaryPath))
                {
                    File.Delete(TemporaryPath);
                }
            }

            if (!Slot.RoadsNeedSave)
            {
                Cache = Lines.ToArray();
            }
        }

        public static void Load(WorldSlot Slot)
        {
            Clear();
            if (Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }

            string SavedPath = Slot.GetReadPath(Slot.RoadsPath);
            if (!File.Exists(SavedPath))
            {
                Gather(Slot);
                Write(Slot);
                return;
            }

            Read(SavedPath);
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (Device == null || Cache.Length == 0 || !HorizonSheet.Ready)
            {
                return;
            }

            EnsureMesh(Device);
            if (!MeshReady)
            {
                return;
            }

            Matrix NearerView = View * Matrix.CreateScale(DepthShare);
            Effect SheetEffect = HeightDraw.BindSheet(Device, NearerView, Projection, Origin, FogStart, FogSpan, FogTint, Vector3.One, false);
            if (SheetEffect == null)
            {
                return;
            }

            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Triangles);
            }

            Device.RasterizerState = RasterizerState.CullNone;
        }

        internal static void DrawTileJoints(GraphicsDevice Device, Matrix View, Matrix Projection, List<Structure> ListStructures, List<MapInfo> ListTerrain)
        {
            HashCode Stamp = new HashCode();
            foreach (Structure VisibleStructure in ListStructures)
            {
                Stamp.Add(VisibleStructure);
                Stamp.Add(VisibleStructure.ShowsPieces());
                Stamp.Add(VisibleStructure.Revision);
            }
            foreach (MapInfo Ground in ListTerrain)
            {
                Stamp.Add(Ground.Heights);
                if (Ground.Heights != null)
                {
                    Stamp.Add(Ground.Heights.SurfaceRevision);
                }
            }
            int CurrentStamp = Stamp.ToHashCode();
            if (!NearReady || NearStamp != CurrentStamp || NearVertices != null && (NearVertices.IsDisposed || NearVertices.GraphicsDevice != Device))
            {
                ReleaseTileJoints();
                RoadSurfaceMesh Surface = new RoadSurfaceMesh();
                foreach (Structure VisibleStructure in ListStructures)
                {
                    if (!VisibleStructure.ShowsPieces())
                    {
                        continue;
                    }
                    foreach (BuildingItem Tile in VisibleStructure.Buildings)
                    {
                        if (RoadTile.IsStrip(Tile))
                        {
                            continue;
                        }

                        if (Tile.Interaction == "Dirt Road" || Tile.Interaction == "Paved Road" || Tile.Interaction == "Bridge" || Tile.Interaction == "Ford" || Tile.Interaction == RoadTile.FrontPathName)
                        {
                            Vector2 Center = VisibleStructure.Origin + new Vector2(Tile.Position.X, Tile.Position.Y);
                            MapInfo Ground = ChunkCross.At(ListTerrain, Center.X, Center.Y);
                            float Height = Tile.Position.Z;
                            float SlopeX = 0f;
                            float SlopeZ = 0f;
                            if (Ground != null && Ground.Heights != null)
                            {
                                Ground.Heights.Sample(Center.X - Ground.MapMapContainer.OffsetX, Center.Y - Ground.MapMapContainer.OffsetY, out Height, out SlopeX, out SlopeZ);
                            }
                            Surface.AddTile(Tile, Center, Height, new Vector2(SlopeX, SlopeZ));
                        }
                    }
                }
                Surface.JoinEnds();
                if (Surface.ListIndices.Count > 0)
                {
                    List<int> ListFaces = new List<int>();
                    HeightVertex[] ArrayPoints = new HeightVertex[Surface.ListVertices.Count];
                    bool[] ArrayOnLand = new bool[ArrayPoints.Length];
                    for (int V = 0; V < ArrayPoints.Length; V++)
                    {
                        Vector2 At = Surface.ListVertices[V];
                        MapInfo Ground = ChunkCross.At(ListTerrain, At.X, At.Y);
                        if (Ground == null || Ground.Heights == null)
                        {
                            continue;
                        }
                        float X = At.X - Ground.MapMapContainer.OffsetX;
                        float Z = At.Y - Ground.MapMapContainer.OffsetY;
                        if (Ground.Heights.Sample(X, Z, out float Height, out float SlopeX, out float SlopeZ) && Height > Ocean.Level)
                        {
                            ArrayOnLand[V] = true;
                            if (Ground.Water != null)
                            {
                                foreach (WaterVolume WaterBody in Ground.Water)
                                {
                                    if (WaterBody.Covers(Ground.Heights, X, Z))
                                    {
                                        ArrayOnLand[V] = false;
                                        break;
                                    }
                                }
                            }
                            if (Surface.DicShoulderHeights.TryGetValue(At, out float ShoulderHeight))
                            {
                                Height = ShoulderHeight;
                            }
                            Vector3 Normal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ));
                            ArrayPoints[V] = new HeightVertex(new Vector3(At.X, Height + 0.45f, At.Y), Normal, new Vector4(0f, 1f, 0f, 0f));
                        }
                    }
                    for (int I = 0; I < Surface.ListIndices.Count; I += 3)
                    {
                        int A = Surface.ListIndices[I];
                        int B = Surface.ListIndices[I + 1];
                        int C = Surface.ListIndices[I + 2];
                        if (ArrayOnLand[A] && ArrayOnLand[B] && ArrayOnLand[C])
                        {
                            ListFaces.Add(A);
                            ListFaces.Add(B);
                            ListFaces.Add(C);
                        }
                    }
                    if (ListFaces.Count > 0)
                    {
                        NearVertices = new VertexBuffer(Device, HeightVertex.Declaration, ArrayPoints.Length, BufferUsage.WriteOnly);
                        NearVertices.SetData(ArrayPoints);
                        NearIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListFaces.Count, BufferUsage.WriteOnly);
                        NearIndices.SetData(ListFaces.ToArray());
                    }
                }
                BuildStrips(Device, ListStructures, ListTerrain);
                NearStamp = CurrentStamp;
                NearReady = true;
            }
            if (NearIndices != null)
            {
                Vector3 Origin = new Vector3(-Convert.ToSingle(WorldAnchor.X), 0f, -Convert.ToSingle(WorldAnchor.Z));
                HeightDraw.DrawSheet(Device, NearVertices, NearIndices, NearIndices.IndexCount / 3, View, Projection, Origin, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor);
            }

            DrawStrips(Device, View, Projection);
        }

        static void ReleaseTileJoints()
        {
            if (NearVertices != null)
            {
                NearVertices.Dispose();
                NearIndices.Dispose();
                NearVertices = null;
                NearIndices = null;
            }

            if (StripVertices != null)
            {
                StripVertices.Dispose();
                StripIndices.Dispose();
                StripVertices = null;
                StripIndices = null;
            }

            ArrayStripPoints = null;
            ListStripRanges.Clear();
            ListStripLights.Clear();
            NearReady = false;
        }

        // Joins the road tiles into strips cut down to half the ground's grid, so they lie on the ground between its samples. Cobbles lie over dirt, and dirt over the paths.
        static void BuildStrips(GraphicsDevice Device, List<Structure> ListStructures, List<MapInfo> ListTerrain)
        {
            List<StripKind> ListKind = new List<StripKind>();
            StripKind Paths = new StripKind(RoadTile.FrontPathWidth * 0.5f, 0.38f, 0f);
            StripKind DirtRoads = new StripKind(RoadTile.DirtWidth * 0.5f, 0.45f, 0f);
            StripKind DirtStreets = new StripKind(RoadTile.PavedWidth * 0.5f, 0.52f, 0f);
            StripKind CobbledStreets = new StripKind(RoadTile.PavedWidth * 0.5f, 0.59f, 1f);
            ListKind.Add(Paths);
            ListKind.Add(DirtRoads);
            ListKind.Add(DirtStreets);
            ListKind.Add(CobbledStreets);
            int SpanCount = 0;
            foreach (Structure VisibleStructure in ListStructures)
            {
                if (!VisibleStructure.ShowsPieces())
                {
                    continue;
                }

                foreach (BuildingItem Tile in VisibleStructure.Buildings)
                {
                    if (!RoadTile.IsStrip(Tile))
                    {
                        continue;
                    }

                    Vector2 Center = VisibleStructure.Origin + new Vector2(Tile.Position.X, Tile.Position.Y);
                    Vector2 Direction = new Vector2(-MathF.Sin(Tile.Angle), MathF.Cos(Tile.Angle));
                    Vector2 Reach = Direction * (Tile.Length * 0.5f - RoadTile.GetOverhang(Tile));
                    StripKind TileKind = DirtRoads;
                    if (RoadTile.IsCobbled(Tile))
                    {
                        TileKind = CobbledStreets;
                    }
                    else if (Tile.Interaction == "Paved Road")
                    {
                        TileKind = DirtStreets;
                    }
                    else if (Tile.Interaction == RoadTile.FrontPathName)
                    {
                        TileKind = Paths;
                    }

                    TileKind.ListSpan.Add(new Vector2[] { Center - Reach, Center + Reach });
                    SpanCount++;
                }
            }

            if (SpanCount == 0 || ListTerrain.Count == 0)
            {
                return;
            }

            float Spacing = 8f;
            foreach (MapInfo Ground in ListTerrain)
            {
                if (Ground.Heights != null)
                {
                    Spacing = Ground.Heights.Spacing * 0.5f;
                    break;
                }
            }

            List<Vector2> ListCorners = new List<Vector2>();
            List<float> ListLaterals = new List<float>();
            List<StripKind> ListCornerKind = new List<StripKind>();
            List<int> ListFaces = new List<int>();
            foreach (StripKind Kind in ListKind)
            {
                RoadSurfaceMesh Surface = RoadSurfaceMesh.FromRoutes(Kind.ListSpan.ToArray(), Kind.Radius);
                Dictionary<Vector2, int> DicCornerIndexByPosition = new Dictionary<Vector2, int>();
                for (int I = 0; I < Surface.ListIndices.Count; I += 3)
                {
                    Vector2 A = Surface.ListVertices[Surface.ListIndices[I]];
                    Vector2 B = Surface.ListVertices[Surface.ListIndices[I + 1]];
                    Vector2 C = Surface.ListVertices[Surface.ListIndices[I + 2]];
                    RoadCorner CornerA = new RoadCorner(A, StripLateral(Surface, A));
                    RoadCorner CornerB = new RoadCorner(B, StripLateral(Surface, B));
                    RoadCorner CornerC = new RoadCorner(C, StripLateral(Surface, C));
                    SplitFace(CornerA, CornerB, CornerC, Spacing * Spacing, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
                }

                while (ListCornerKind.Count < ListCorners.Count)
                {
                    ListCornerKind.Add(Kind);
                }
            }

            RoadVertex[] ArrayPoints = new RoadVertex[ListCorners.Count];
            MapInfo[] ArrayGround = new MapInfo[ListCorners.Count];
            for (int C = 0; C < ArrayPoints.Length; C++)
            {
                Vector2 At = ListCorners[C];
                MapInfo Ground = ChunkCross.At(ListTerrain, At.X, At.Y);
                if (Ground == null || Ground.Heights == null)
                {
                    continue;
                }

                float X = At.X - Ground.MapMapContainer.OffsetX;
                float Z = At.Y - Ground.MapMapContainer.OffsetY;
                if (!Ground.Heights.Sample(X, Z, out float Height, out float SlopeX, out float SlopeZ) || Height <= Ocean.Level)
                {
                    continue;
                }

                bool Flooded = false;
                if (Ground.Water != null)
                {
                    foreach (WaterVolume WaterBody in Ground.Water)
                    {
                        if (WaterBody.Covers(Ground.Heights, X, Z))
                        {
                            Flooded = true;
                            break;
                        }
                    }
                }

                if (Flooded)
                {
                    continue;
                }

                ArrayGround[C] = Ground;
                ArrayPoints[C].Position = new Vector3(At.X, Height + ListCornerKind[C].Lift, At.Y);
                ArrayPoints[C].Cobbled = ListCornerKind[C].Cobbled;
                ArrayPoints[C].Normal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ));
                ArrayPoints[C].Lateral = ListLaterals[C];
                ArrayPoints[C].Shade = 1f;
                ArrayPoints[C].Open = 1f;
            }

            // Each face is drawn with the ground maps of the chunk under its first corner.
            Dictionary<MapInfo, List<int>> DicFacesByGround = new Dictionary<MapInfo, List<int>>();
            List<MapInfo> ListGroundOrder = new List<MapInfo>();
            for (int I = 0; I < ListFaces.Count; I += 3)
            {
                MapInfo Ground = ArrayGround[ListFaces[I]];
                if (Ground == null || ArrayGround[ListFaces[I + 1]] == null || ArrayGround[ListFaces[I + 2]] == null)
                {
                    continue;
                }

                if (!DicFacesByGround.TryGetValue(Ground, out List<int> ListGroundFaces))
                {
                    ListGroundFaces = new List<int>();
                    DicFacesByGround.Add(Ground, ListGroundFaces);
                    ListGroundOrder.Add(Ground);
                }

                ListGroundFaces.Add(ListFaces[I]);
                ListGroundFaces.Add(ListFaces[I + 1]);
                ListGroundFaces.Add(ListFaces[I + 2]);
            }

            // Corners are laid out chunk by chunk, so relighting one chunk rewrites only its own corners.
            Dictionary<MapInfo, List<int>> DicCornersByGround = new Dictionary<MapInfo, List<int>>();
            List<MapInfo> ListCornerGroundOrder = new List<MapInfo>();
            for (int C = 0; C < ArrayGround.Length; C++)
            {
                if (ArrayGround[C] == null)
                {
                    continue;
                }

                if (!DicCornersByGround.TryGetValue(ArrayGround[C], out List<int> ListGroundCorners))
                {
                    ListGroundCorners = new List<int>();
                    DicCornersByGround.Add(ArrayGround[C], ListGroundCorners);
                    ListCornerGroundOrder.Add(ArrayGround[C]);
                }

                ListGroundCorners.Add(C);
            }

            int[] ArrayLaidOutIndex = new int[ArrayPoints.Length];
            List<RoadVertex> ListLaidOutPoints = new List<RoadVertex>();
            foreach (MapInfo Ground in ListCornerGroundOrder)
            {
                List<int> ListGroundCorners = DicCornersByGround[Ground];
                StripLight NewLight = new StripLight();
                NewLight.Ground = Ground;
                NewLight.FirstVertex = ListLaidOutPoints.Count;
                NewLight.Vertices = ListGroundCorners.Count;
                NewLight.LitRevision = int.MinValue;
                ListStripLights.Add(NewLight);
                foreach (int GroundCorner in ListGroundCorners)
                {
                    ArrayLaidOutIndex[GroundCorner] = ListLaidOutPoints.Count;
                    ListLaidOutPoints.Add(ArrayPoints[GroundCorner]);
                }
            }

            List<int> ListOrderedFaces = new List<int>();
            foreach (MapInfo Ground in ListGroundOrder)
            {
                List<int> ListGroundFaces = DicFacesByGround[Ground];
                StripRange NewRange = new StripRange();
                NewRange.Ground = Ground;
                NewRange.FirstIndex = ListOrderedFaces.Count;
                NewRange.Triangles = ListGroundFaces.Count / 3;
                ListStripRanges.Add(NewRange);
                foreach (int FaceCorner in ListGroundFaces)
                {
                    ListOrderedFaces.Add(ArrayLaidOutIndex[FaceCorner]);
                }
            }

            if (ListOrderedFaces.Count == 0)
            {
                ListStripRanges.Clear();
                ListStripLights.Clear();
                return;
            }

            ArrayStripPoints = ListLaidOutPoints.ToArray();
            StripVertices = new VertexBuffer(Device, RoadVertex.Declaration, ArrayStripPoints.Length, BufferUsage.WriteOnly);
            StripIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListOrderedFaces.Count, BufferUsage.WriteOnly);
            StripIndices.SetData(ListOrderedFaces.ToArray());
            RefreshStripLight();
        }

        static float StripLateral(RoadSurfaceMesh Surface, Vector2 Position)
        {
            if (Surface.IsJoint(Position))
            {
                return 0f;
            }

            return 1f;
        }

        // Copies the light the ground drew with last onto the corners of each chunk relit since the previous copy.
        static void RefreshStripLight()
        {
            int Stride = RoadVertex.Declaration.VertexStride;
            foreach (StripLight ChunkCorners in ListStripLights)
            {
                int Revision = HeightDraw.GetLitRevision(ChunkCorners.Ground);
                if (Revision == ChunkCorners.LitRevision)
                {
                    continue;
                }

                ChunkCorners.LitRevision = Revision;
                LightStripCorners(ChunkCorners);
                StripVertices.SetData(ChunkCorners.FirstVertex * Stride, ArrayStripPoints, ChunkCorners.FirstVertex, ChunkCorners.Vertices, Stride);
            }

            StripLitRevision = HeightDraw.LitRevision;
        }

        // Interpolates the chunk's lit ground over the same triangle the ground uses under each corner.
        static void LightStripCorners(StripLight ChunkCorners)
        {
            MapInfo Ground = ChunkCorners.Ground;
            HeightVertex[] ArrayLit = HeightDraw.GetLitVertices(Ground);
            HeightField Field = Ground.Heights;
            if (ArrayLit == null || ArrayLit.Length != Field.SamplesX * Field.SamplesZ)
            {
                return;
            }

            for (int P = ChunkCorners.FirstVertex; P < ChunkCorners.FirstVertex + ChunkCorners.Vertices; P++)
            {
                float GX = MathHelper.Clamp((ArrayStripPoints[P].Position.X - Ground.MapMapContainer.OffsetX) / Field.Spacing, 0f, Field.SamplesX - 1);
                float GZ = MathHelper.Clamp((ArrayStripPoints[P].Position.Z - Ground.MapMapContainer.OffsetY) / Field.Spacing, 0f, Field.SamplesZ - 1);
                int X0 = Math.Min((int)Math.Floor(GX), Field.SamplesX - 2);
                int Z0 = Math.Min((int)Math.Floor(GZ), Field.SamplesZ - 2);
                float TX = GX - X0;
                float TZ = GZ - Z0;
                HeightVertex Corner00 = ArrayLit[Field.Index(X0, Z0)];
                HeightVertex Corner10 = ArrayLit[Field.Index(X0 + 1, Z0)];
                HeightVertex Corner01 = ArrayLit[Field.Index(X0, Z0 + 1)];
                HeightVertex Corner11 = ArrayLit[Field.Index(X0 + 1, Z0 + 1)];
                // The same B-C diagonal as HeightField.Sample and the drawn ground.
                float Weight00 = 0f;
                float Weight11 = 0f;
                float Weight10;
                float Weight01;
                if (TX + TZ <= 1f)
                {
                    Weight00 = 1f - TX - TZ;
                    Weight10 = TX;
                    Weight01 = TZ;
                }
                else
                {
                    Weight11 = TX + TZ - 1f;
                    Weight10 = 1f - TZ;
                    Weight01 = 1f - TX;
                }

                Vector3 Normal = Corner00.Normal * Weight00 + Corner10.Normal * Weight10 + Corner01.Normal * Weight01 + Corner11.Normal * Weight11;
                if (Normal.LengthSquared() > 0.0001f)
                {
                    ArrayStripPoints[P].Normal = Vector3.Normalize(Normal);
                }

                ArrayStripPoints[P].Wet = Corner00.Wet * Weight00 + Corner10.Wet * Weight10 + Corner01.Wet * Weight01 + Corner11.Wet * Weight11;
                ArrayStripPoints[P].Shade = Corner00.Shade * Weight00 + Corner10.Shade * Weight10 + Corner01.Shade * Weight01 + Corner11.Shade * Weight11;
                ArrayStripPoints[P].Open = Corner00.Open * Weight00 + Corner10.Open * Weight10 + Corner01.Open * Weight01 + Corner11.Open * Weight11;
                ArrayStripPoints[P].Snow = Corner00.Blend.W * Weight00 + Corner10.Blend.W * Weight10 + Corner01.Blend.W * Weight01 + Corner11.Blend.W * Weight11;
            }
        }

        // Whether a road tile centered here lies on a town road the ribbon draws, so a distant town can leave the tile's model out.
        public static bool IsOnRoute(Vector2 Position)
        {
            if (IndexedRoutes != Cache)
            {
                IndexRoutes();
            }

            Point Cell = new Point(Convert.ToInt32(Math.Floor(Position.X / RouteCell)), Convert.ToInt32(Math.Floor(Position.Y / RouteCell)));
            if (!DicSegmentsByCell.TryGetValue(Cell, out List<RouteSegment> ListSegments))
            {
                return false;
            }

            foreach (RouteSegment NearbySegment in ListSegments)
            {
                if (NearbySegment.DistanceSquared(Position) <= RouteTolerance * RouteTolerance)
                {
                    return true;
                }
            }

            return false;
        }

        static void IndexRoutes()
        {
            DicSegmentsByCell.Clear();
            IndexedRoutes = Cache;
            foreach (Vector2[] ArrayRoute in Cache)
            {
                for (int P = 1; P < ArrayRoute.Length; P++)
                {
                    RouteSegment NewSegment = new RouteSegment();
                    NewSegment.Start = ArrayRoute[P - 1];
                    NewSegment.End = ArrayRoute[P];
                    int MinX = Convert.ToInt32(Math.Floor((Math.Min(NewSegment.Start.X, NewSegment.End.X) - RouteTolerance) / RouteCell));
                    int MaxX = Convert.ToInt32(Math.Floor((Math.Max(NewSegment.Start.X, NewSegment.End.X) + RouteTolerance) / RouteCell));
                    int MinZ = Convert.ToInt32(Math.Floor((Math.Min(NewSegment.Start.Y, NewSegment.End.Y) - RouteTolerance) / RouteCell));
                    int MaxZ = Convert.ToInt32(Math.Floor((Math.Max(NewSegment.Start.Y, NewSegment.End.Y) + RouteTolerance) / RouteCell));
                    for (int Z = MinZ; Z <= MaxZ; Z++)
                    {
                        for (int X = MinX; X <= MaxX; X++)
                        {
                            Point Cell = new Point(X, Z);
                            if (!DicSegmentsByCell.TryGetValue(Cell, out List<RouteSegment> ListSegments))
                            {
                                ListSegments = new List<RouteSegment>();
                                DicSegmentsByCell.Add(Cell, ListSegments);
                            }

                            ListSegments.Add(NewSegment);
                        }
                    }
                }
            }
        }

        static void DrawStrips(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (StripIndices == null)
            {
                return;
            }

            if (StripLitRevision != HeightDraw.LitRevision)
            {
                RefreshStripLight();
            }

            Vector3 Origin = new Vector3(-Convert.ToSingle(WorldAnchor.X), 0f, -Convert.ToSingle(WorldAnchor.Z));
            Effect SheetEffect = HeightDraw.BindSheet(Device, View, Projection, Origin, SkyDraw.FogStart, SkyDraw.FogSpan, SkyDraw.FogColor, Vector3.One, false);
            if (SheetEffect == null)
            {
                return;
            }

            SheetEffect.CurrentTechnique = SheetEffect.Techniques["Road"];
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.SetVertexBuffer(StripVertices);
            Device.Indices = StripIndices;
            GroundMaps Maps = LifeSimRenderResources.Get(Device).GroundMaps;
            foreach (StripRange ShownRange in ListStripRanges)
            {
                Maps.Apply(SheetEffect, ShownRange.Ground);
                foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, ShownRange.FirstIndex, ShownRange.Triangles);
                }
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
        }

        public static void SurveyAhead(PlayerCharacter Who, float Lead)
        {
            if (Who == null || Cache.Length == 0 || WorldStream.Slot == null || Who.SharedMapContex == null)
            {
                return;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            if (Here == null || Here.MapMapContainer == null)
            {
                return;
            }

            float Yaw = ThirdPersonRig.YawOf(Who.RotationMatrix);
            float WorldX = (float)Here.MapMapContainer.OffsetX + Who.Position.X;
            float WorldZ = (float)Here.MapMapContainer.OffsetY + Who.Position.Y;
            AheadX.Clear();
            AheadZ.Clear();
            AheadChunks(Cache, WorldX, WorldZ, (float)Math.Sin(Yaw), (float)Math.Cos(Yaw), Lead, WorldStream.Slot.ChunkSize, AheadX, AheadZ);
            int Limit;
            if (AheadX.Count < 6)
            {
                Limit = AheadX.Count;
            }
            else
            {
                Limit = 6;
            }
            for (int A = 0; A < Limit; A++)
            {
                if (AheadX[A] == Here.ChunkX && AheadZ[A] == Here.ChunkZ)
                {
                    continue;
                }

                WorldStream.Survey(AheadX[A], AheadZ[A]);
            }
        }

        public static Vector2[] Thin(IList<Vector2> Points)
        {
            if (Points == null || Points.Count == 0)
            {
                return Array.Empty<Vector2>();
            }

            List<Vector2> ListKept = new List<Vector2>();
            ListKept.Add(Points[0]);
            for (int P = 1; P < Points.Count - 1; P++)
            {
                Vector2 Previous = Points[P - 1];
                Vector2 At = Points[P];
                Vector2 Next = Points[P + 1];
                Vector2 In = At - Previous;
                Vector2 Out = Next - At;
                float InLen = In.Length();
                float OutLen = Out.Length();
                bool Turn = false;
                if (InLen > 0.01f && OutLen > 0.01f)
                {
                    float Cross = Math.Abs(In.X * Out.Y - In.Y * Out.X) / (InLen * OutLen);
                    Turn = Cross > (float)Math.Sin(Bend);
                }

                if (Turn || Vector2.Distance(ListKept[ListKept.Count - 1], At) >= Keep)
                {
                    ListKept.Add(At);
                }
            }

            Vector2 Last = Points[Points.Count - 1];
            if (Vector2.DistanceSquared(ListKept[ListKept.Count - 1], Last) > 1f)
            {
                ListKept.Add(Last);
            }

            return ListKept.ToArray();
        }

        public static Vector2[][] Chain(IList<Vector2> Marks)
        {
            if (Marks == null || Marks.Count == 0)
            {
                return Array.Empty<Vector2[]>();
            }

            const float Cell = 64f;
            const float Reach = 56f;
            Dictionary<long, List<int>> DicGrid = new Dictionary<long, List<int>>();
            for (int M = 0; M < Marks.Count; M++)
            {
                long Key = CellKey(Marks[M], Cell);
                List<int> ListBin;
                if (!DicGrid.TryGetValue(Key, out ListBin))
                {
                    ListBin = new List<int>();
                    DicGrid.Add(Key, ListBin);
                }

                ListBin.Add(M);
            }

            List<int>[] ArrayNeighbors = new List<int>[Marks.Count];
            for (int M = 0; M < Marks.Count; M++)
            {
                ArrayNeighbors[M] = new List<int>();
                int CX = (int)Math.Floor(Marks[M].X / Cell);
                int CZ = (int)Math.Floor(Marks[M].Y / Cell);
                for (int D = -1; D <= 1; D++)
                {
                    for (int I = -1; I <= 1; I++)
                    {
                        List<int> ListBin;
                        if (!DicGrid.TryGetValue(((long)(CX + I) << 32) ^ (uint)(CZ + D), out ListBin))
                        {
                            continue;
                        }

                        for (int B = 0; B < ListBin.Count; B++)
                        {
                            int Other = ListBin[B];
                            if (Other == M || ArrayNeighbors[M].Count >= 8)
                            {
                                continue;
                            }

                            if (Vector2.DistanceSquared(Marks[M], Marks[Other]) <= Reach * Reach)
                            {
                                ArrayNeighbors[M].Add(Other);
                            }
                        }
                    }
                }
            }

            HashSet<long> Used = new HashSet<long>();
            List<Vector2[]> ListSpans = new List<Vector2[]>();
            for (int P = 0; P < 2; P++)
            {
                for (int M = 0; M < Marks.Count; M++)
                {
                    if (P == 0 && ArrayNeighbors[M].Count != 1)
                    {
                        continue;
                    }

                    for (int N = 0; N < ArrayNeighbors[M].Count; N++)
                    {
                        int Next = ArrayNeighbors[M][N];
                        if (Used.Contains(EdgeKey(M, Next)))
                        {
                            continue;
                        }

                        List<Vector2> ListSpan = new List<Vector2>();
                        ListSpan.Add(Marks[M]);
                        int Previous = M;
                        int At = Next;
                        Used.Add(EdgeKey(Previous, At));
                        ListSpan.Add(Marks[At]);
                        while (ArrayNeighbors[At].Count > 0)
                        {
                            int Best = -1;
                            float BestDot = -2f;
                            Vector2 Incoming = Marks[At] - Marks[Previous];
                            if (Incoming.LengthSquared() > 0.01f)
                            {
                                Incoming.Normalize();
                            }

                            for (int K = 0; K < ArrayNeighbors[At].Count; K++)
                            {
                                int Candidate = ArrayNeighbors[At][K];
                                if (Candidate == Previous || Used.Contains(EdgeKey(At, Candidate)))
                                {
                                    continue;
                                }

                                Vector2 Out = Marks[Candidate] - Marks[At];
                                if (Out.LengthSquared() < 0.01f)
                                {
                                    continue;
                                }

                                Out.Normalize();
                                float Dot = Incoming.X * Out.X + Incoming.Y * Out.Y;
                                if (Dot > BestDot)
                                {
                                    BestDot = Dot;
                                    Best = Candidate;
                                }
                            }

                            if (Best < 0)
                            {
                                break;
                            }

                            Used.Add(EdgeKey(At, Best));
                            Previous = At;
                            At = Best;
                            ListSpan.Add(Marks[At]);
                        }

                        if (ListSpan.Count >= 2)
                        {
                            ListSpans.Add(Thin(ListSpan));
                        }
                    }
                }
            }

            return ListSpans.ToArray();
        }

        public static void AheadChunks(Vector2[][] Spans, float X, float Z, float FaceX, float FaceZ, float Lead, float ChunkSize, List<int> Xs, List<int> Zs)
        {
            if (Spans == null || Spans.Length == 0 || ChunkSize < 1f || Lead <= 0f || Xs == null || Zs == null)
            {
                return;
            }

            float FaceLen = (float)Math.Sqrt(FaceX * FaceX + FaceZ * FaceZ);
            if (FaceLen < 0.01f)
            {
                return;
            }

            FaceX /= FaceLen;
            FaceZ /= FaceLen;
            int Count = Spans.Length;
            int[] ArrayStartSpan = new int[Count];
            int[] ArrayEndSpan = new int[Count];
            bool[] ArrayStartAt = new bool[Count];
            bool[] ArrayEndAt = new bool[Count];
            for (int S = 0; S < Count; S++)
            {
                ArrayStartSpan[S] = -1;
                ArrayEndSpan[S] = -1;
            }

            for (int S = 0; S < Count; S++)
            {
                if (Spans[S] == null || Spans[S].Length < 2)
                {
                    continue;
                }

                Consider(Spans, S, true, ArrayStartSpan, ArrayStartAt);
                Consider(Spans, S, false, ArrayEndSpan, ArrayEndAt);
            }

            int BestSpan = -1;
            int BestIndex = 0;
            float BestT = 0f;
            float BestDist = OnRoad * OnRoad;
            for (int S = 0; S < Count; S++)
            {
                Vector2[] ArrayLine = Spans[S];
                if (ArrayLine == null)
                {
                    continue;
                }

                for (int L = 0; L < ArrayLine.Length - 1; L++)
                {
                    float T;
                    float Dist = DistanceToSegment(new Vector2(X, Z), ArrayLine[L], ArrayLine[L + 1], out T);
                    if (Dist < BestDist)
                    {
                        BestDist = Dist;
                        BestSpan = S;
                        BestIndex = L;
                        BestT = T;
                    }
                }
            }

            if (BestSpan < 0)
            {
                return;
            }

            int HomeX = (int)Math.Floor(X / ChunkSize);
            int HomeZ = (int)Math.Floor(Z / ChunkSize);
            Vector2[] ArrayChosen = Spans[BestSpan];
            Vector2 Along = ArrayChosen[BestIndex + 1] - ArrayChosen[BestIndex];
            bool TowardEnd = Along.X * FaceX + Along.Y * FaceZ >= 0f;
            Vector2 At = Vector2.Lerp(ArrayChosen[BestIndex], ArrayChosen[BestIndex + 1], BestT);
            bool[] ArraySeen = new bool[Count];
            float Traveled = 0f;
            int Span = BestSpan;
            int Index = BestIndex;
            for (int G = 0; G < 32 && Traveled < Lead; G++)
            {
                if (Span < 0 || Span >= Count || ArraySeen[Span] || Spans[Span] == null)
                {
                    break;
                }

                ArraySeen[Span] = true;
                Vector2[] ArrayLine = Spans[Span];
                int Begin;
                if (TowardEnd)
                {
                    Begin = Index + 1;
                }
                else
                {
                    Begin = Index;
                }
                int Step;
                if (TowardEnd)
                {
                    Step = 1;
                }
                else
                {
                    Step = -1;
                }
                int Stop;
                if (TowardEnd)
                {
                    Stop = ArrayLine.Length;
                }
                else
                {
                    Stop = -1;
                }
                for (int L = Begin; L != Stop && Traveled < Lead; L += Step)
                {
                    Traveled += Cover(At, ArrayLine[L], Traveled, Lead, ChunkSize, HomeX, HomeZ, Xs, Zs);
                    At = ArrayLine[L];
                }

                if (Traveled >= Lead)
                {
                    break;
                }

                int Next;
                if (TowardEnd)
                {
                    Next = ArrayEndSpan[Span];
                }
                else
                {
                    Next = ArrayStartSpan[Span];
                }
                bool AtStart;
                if (TowardEnd)
                {
                    AtStart = ArrayEndAt[Span];
                }
                else
                {
                    AtStart = ArrayStartAt[Span];
                }
                if (Next < 0 || Next >= Count || Spans[Next] == null || Spans[Next].Length < 2)
                {
                    break;
                }

                Vector2[] ArrayOther = Spans[Next];
                Vector2 JoinAt;
                if (AtStart)
                {
                    JoinAt = ArrayOther[0];
                }
                else
                {
                    JoinAt = ArrayOther[ArrayOther.Length - 1];
                }
                Traveled += Cover(At, JoinAt, Traveled, Lead, ChunkSize, HomeX, HomeZ, Xs, Zs);
                At = JoinAt;
                Span = Next;
                TowardEnd = AtStart;
                if (AtStart)
                {
                    Index = 0;
                }
                else
                {
                    Index = ArrayOther.Length - 1;
                }
            }
        }

        static void Consider(Vector2[][] Spans, int Span, bool AtStart, int[] LinkSpan, bool[] LinkAtStart)
        {
            Vector2[] ArrayLine = Spans[Span];
            Vector2 End;
            if (AtStart)
            {
                End = ArrayLine[0];
            }
            else
            {
                End = ArrayLine[ArrayLine.Length - 1];
            }
            float Best = Join * Join;
            int Found = -1;
            bool FoundStart = false;
            for (int S = 0; S < Spans.Length; S++)
            {
                if (S == Span || Spans[S] == null || Spans[S].Length < 2)
                {
                    continue;
                }

                float StartDist = Vector2.DistanceSquared(End, Spans[S][0]);
                float EndDist = Vector2.DistanceSquared(End, Spans[S][Spans[S].Length - 1]);
                if (StartDist < Best)
                {
                    Best = StartDist;
                    Found = S;
                    FoundStart = true;
                }

                if (EndDist < Best)
                {
                    Best = EndDist;
                    Found = S;
                    FoundStart = false;
                }
            }

            LinkSpan[Span] = Found;
            LinkAtStart[Span] = FoundStart;
        }

        static float Cover(Vector2 From, Vector2 To, float Traveled, float Lead, float ChunkSize, int HomeX, int HomeZ, List<int> Xs, List<int> Zs)
        {
            float DX = To.X - From.X;
            float DZ = To.Y - From.Y;
            float Len = (float)Math.Sqrt(DX * DX + DZ * DZ);
            if (Len < 0.01f)
            {
                return 0f;
            }

            float Budget = Lead - Traveled;
            if (Budget <= 0f)
            {
                return 0f;
            }

            float Use;
            if (Len < Budget)
            {
                Use = Len;
            }
            else
            {
                Use = Budget;
            }
            int Steps = (int)Math.Ceiling(Use / 128f);
            if (Steps < 1)
            {
                Steps = 1;
            }

            for (int S = 1; S <= Steps; S++)
            {
                float T = (S / (float)Steps) * (Use / Len);
                int CX = (int)Math.Floor((From.X + DX * T) / ChunkSize);
                int CZ = (int)Math.Floor((From.Y + DZ * T) / ChunkSize);
                if (CX == HomeX && CZ == HomeZ)
                {
                    continue;
                }

                bool Have = false;
                for (int X = 0; X < Xs.Count; X++)
                {
                    if (Xs[X] == CX && Zs[X] == CZ)
                    {
                        Have = true;
                        break;
                    }
                }

                if (!Have && Xs.Count < 6)
                {
                    Xs.Add(CX);
                    Zs.Add(CZ);
                }
            }

            return Use;
        }

        static float DistanceToSegment(Vector2 Point, Vector2 A, Vector2 B, out float T)
        {
            Vector2 Delta = B - A;
            float Len = Delta.LengthSquared();
            if (Len < 0.01f)
            {
                T = 0f;
            }
            else
            {
                T = ((Point.X - A.X) * Delta.X + (Point.Y - A.Y) * Delta.Y) / Len;
            }
            if (T < 0f)
            {
                T = 0f;
            }

            if (T > 1f)
            {
                T = 1f;
            }

            Vector2 Closest = A + Delta * T;
            return Vector2.DistanceSquared(Point, Closest);
        }

        static void Gather(WorldSlot Slot)
        {
            if (Slot.ChunkSize < 1f || Slot.ChunkMaxX < Slot.ChunkMinX || !Slot.HasChunkFiles())
            {
                return;
            }

            List<Vector2> ListMarks = new List<Vector2>();
            MapInfo Info = new MapInfo(new MapContainer("Roads", null), null, null);
            int Wide = Slot.ChunkMaxX - Slot.ChunkMinX + 1;
            int Deep = Slot.ChunkMaxZ - Slot.ChunkMinZ + 1;
            int Total = Wide * Deep;
            int Done = 0;
            for (int Z = Slot.ChunkMinZ; Z <= Slot.ChunkMaxZ; Z++)
            {
                for (int X = Slot.ChunkMinX; X <= Slot.ChunkMaxX; X++)
                {
                    Done++;
                    if ((Done & 63) == 0)
                    {
                        LifeSimLoadScreen.Report("Roads", Done, Total);
                    }

                    Info.ChunkX = X;
                    Info.ChunkZ = Z;
                    Info.Heights = null;
                    Info.Structures = new StructureWorld();
                    Info.LooseBuildings.Clear();
                    if (!ChunkFile.Read(Slot, Info, true, false))
                    {
                        continue;
                    }

                    float OriginX = X * Slot.ChunkSize;
                    float OriginZ = Z * Slot.ChunkSize;
                    for (int L = 0; L < Info.LooseBuildings.Count; L++)
                    {
                        BuildingItem Item = Info.LooseBuildings[L];
                        if (Item == null || (Item.Interaction != "Dirt Road" && Item.Interaction != "Paved Road"))
                        {
                            continue;
                        }

                        ListMarks.Add(new Vector2(OriginX + Item.Position.X, OriginZ + Item.Position.Y));
                    }
                }
            }

            Vector2[][] ArraySpans = Chain(ListMarks);
            for (int S = 0; S < ArraySpans.Length; S++)
            {
                if (ArraySpans[S].Length >= 2)
                {
                    Lines.Add(ArraySpans[S]);
                }
            }
        }

        static void Read(string PathName)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'R' || ArrayMagic[2] != (byte)'D' || ArrayMagic[3] != (byte)'1')
                    {
                        return;
                    }
        
        
                    if (BR.ReadInt32() != Format)
                    {
                        return;
                    }
        
        
                    int Spans = BR.ReadInt32();
                    if (Spans < 0 || Spans > 100000)
                    {
                        return;
                    }
        
        
                    for (int S = 0; S < Spans; S++)
                    {
                        int Count = BR.ReadInt32();
                        if (Count < 2 || Count > 100000)
                        {
                            return;
                        }
        
        
                        Vector2[] ArrayLine = new Vector2[Count];
                        for (int L = 0; L < Count; L++)
                        {
                            ArrayLine[L] = new Vector2(BR.ReadSingle(), BR.ReadSingle());
                        }
        
        
                        Lines.Add(ArrayLine);
                    }
                }
            }
        
        
            Cache = Lines.ToArray();
        }

        static void EnsureMesh(GraphicsDevice Device)
        {
            if (MeshReady || Device == null || !HorizonSheet.Ready)
            {
                return;
            }

            Release();
            RoadSurfaceMesh Surface = RoadSurfaceMesh.FromRoutes(Cache, HalfWidth);
            if (Surface.ListIndices.Count == 0)
            {
                return;
            }
            // Faces are cut down to the ground's finest spacing so the ribbon follows the hills instead of bridging them.
            float Spacing = HorizonSheet.GetFinestSpacing();
            List<Vector2> ListCorners = new List<Vector2>();
            List<float> ListLaterals = new List<float>();
            Dictionary<Vector2, int> DicCornerIndexByPosition = new Dictionary<Vector2, int>();
            List<int> ListFaces = new List<int>();
            for (int I = 0; I < Surface.ListIndices.Count; I += 3)
            {
                RoadCorner A = new RoadCorner(Surface.ListVertices[Surface.ListIndices[I]], 0f);
                RoadCorner B = new RoadCorner(Surface.ListVertices[Surface.ListIndices[I + 1]], 0f);
                RoadCorner C = new RoadCorner(Surface.ListVertices[Surface.ListIndices[I + 2]], 0f);
                SplitFace(A, B, C, Spacing * Spacing, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
            }

            HeightVertex[] ArrayPoints = new HeightVertex[ListCorners.Count];
            Vector4 Dirt = new Vector4(0f, 1f, 0f, 0f);
            for (int C = 0; C < ArrayPoints.Length; C++)
            {
                Vector2 At = ListCorners[C];
                HorizonSheet.HeightAt(At.X, At.Y, out float Height);
                ArrayPoints[C] = new HeightVertex(new Vector3(At.X, Height, At.Y), Vector3.Up, Dirt);
            }
            Vertices = new VertexBuffer(Device, HeightVertex.Declaration, ArrayPoints.Length, BufferUsage.WriteOnly);
            Vertices.SetData(ArrayPoints);
            Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ListFaces.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListFaces.ToArray());
            Triangles = ListFaces.Count / 3;
            MeshReady = true;
        }

        // Halves the longest edge until every edge fits the spacing. A shared edge is halved at the same points from both faces, so no cracks open.
        static void SplitFace(RoadCorner A, RoadCorner B, RoadCorner C, float SpacingSquared, List<Vector2> ListCorners, List<float> ListLaterals, Dictionary<Vector2, int> DicCornerIndexByPosition,
            List<int> ListFaces)
        {
            float EdgeAB = Vector2.DistanceSquared(A.Position, B.Position);
            float EdgeBC = Vector2.DistanceSquared(B.Position, C.Position);
            float EdgeCA = Vector2.DistanceSquared(C.Position, A.Position);
            float Longest = Math.Max(EdgeAB, Math.Max(EdgeBC, EdgeCA));
            if (Longest <= SpacingSquared)
            {
                ListFaces.Add(CornerIndex(A, ListCorners, ListLaterals, DicCornerIndexByPosition));
                ListFaces.Add(CornerIndex(B, ListCorners, ListLaterals, DicCornerIndexByPosition));
                ListFaces.Add(CornerIndex(C, ListCorners, ListLaterals, DicCornerIndexByPosition));
                return;
            }

            if (EdgeAB == Longest)
            {
                RoadCorner Middle = RoadCorner.Midpoint(A, B);
                SplitFace(A, Middle, C, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
                SplitFace(Middle, B, C, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
            }
            else if (EdgeBC == Longest)
            {
                RoadCorner Middle = RoadCorner.Midpoint(B, C);
                SplitFace(A, B, Middle, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
                SplitFace(A, Middle, C, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
            }
            else
            {
                RoadCorner Middle = RoadCorner.Midpoint(C, A);
                SplitFace(A, B, Middle, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
                SplitFace(Middle, B, C, SpacingSquared, ListCorners, ListLaterals, DicCornerIndexByPosition, ListFaces);
            }
        }

        static int CornerIndex(RoadCorner Corner, List<Vector2> ListCorners, List<float> ListLaterals, Dictionary<Vector2, int> DicCornerIndexByPosition)
        {
            if (!DicCornerIndexByPosition.TryGetValue(Corner.Position, out int Index))
            {
                Index = ListCorners.Count;
                DicCornerIndexByPosition.Add(Corner.Position, Index);
                ListCorners.Add(Corner.Position);
                ListLaterals.Add(Corner.Lateral);
            }

            return Index;
        }

        static long CellKey(Vector2 At, float Cell)
        {
            int X = (int)Math.Floor(At.X / Cell);
            int Z = (int)Math.Floor(At.Y / Cell);
            return ((long)X << 32) ^ (uint)Z;
        }

        static long EdgeKey(int A, int B)
        {
            if (A > B)
            {
                int Swap = A;
                A = B;
                B = Swap;
            }

            return ((long)A << 32) | (uint)B;
        }

        static void Release()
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
}
