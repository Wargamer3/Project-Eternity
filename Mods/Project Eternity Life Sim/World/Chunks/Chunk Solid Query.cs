using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Ray queries against the same solids physics blocks with: furniture, building pieces, model hulls, prop brushes and tree trunks.
    public static class ChunkSolidQuery
    {
        sealed class TrunkSet
        {
            public List<ScatterSpot> Source;
            public int Count;
            public BoxVolume[] Trunks;
            public TreeTrunk[] Hulls;
            public BoundsTree Tree;
            public int[] Sources;
        }

        struct TrunkVisitor : IBoundsRayVisitor
        {
            public BoxVolume[] Trunks;
            public TreeTrunk[] Hulls;
            public Ray Local;
            public bool Found;
            public int Nearest;
            public Vector3 Normal;

            public void Visit(int Item, ref float Best)
            {
                Vector3 Face;
                bool Hit;
                if (Item < Trunks.Length)
                {
                    Hit = TestBox(Trunks[Item], Local, ref Best, out Face);
                }
                else
                {
                    Hit = Hulls[Item - Trunks.Length].RayHit(Local, ref Best, out Face);
                }
                if (Hit)
                {
                    Found = true;
                    Normal = Face;
                    Nearest = Item;
                }
            }
        }

        static readonly ConditionalWeakTable<MapInfo, TrunkSet> TrunkSets;
        static readonly List<MapInfo> ListWorldChunk;
        static readonly List<StructureWorld> ListWorlds;
        static readonly List<Structure> ListNearStructure;

        static ChunkSolidQuery()
        {
            TrunkSets = new ConditionalWeakTable<MapInfo, TrunkSet>();
            ListWorldChunk = new List<MapInfo>();
            ListWorlds = new List<StructureWorld>();
            ListNearStructure = new List<Structure>();
        }


        // Pieces above HighestFloor are hidden while that floor is shown, so they never block the pointer.
        public static bool TryRay(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, int HighestFloor, out ChunkSurfaceHit Hit)
        {
            return TryRay(Chunks, Ray, MaximumDistance, HighestFloor, false, out Hit);
        }

        // Supplying ListPieceHits collects selectable pieces along the full ray as well as the nearest solid.
        internal static bool TryRay(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, int HighestFloor, bool SurfacePlacement, out ChunkSurfaceHit Hit, bool SelectPassable = false,
            SceneVisibility Visibility = null, PieceSight? Sight = null, ICollection<PlacedPiece> Excluded = null, List<ChunkSurfaceHit> ListPieceHits = null)
        {
            return CastRay(Chunks, Ray, MaximumDistance, HighestFloor, SurfacePlacement, out Hit, SelectPassable, Visibility, Sight, Excluded, ListPieceHits, false);
        }

        internal static bool CastRay(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, int HighestFloor, bool SurfacePlacement, out ChunkSurfaceHit Hit, bool SelectPassable,
            SceneVisibility Visibility, PieceSight? Sight, ICollection<PlacedPiece> Excluded, List<ChunkSurfaceHit> ListPieceHits, bool SkipLocked)
        {
            Ray = ChunkSurfaceQuery.ValidatedRay(Ray, MaximumDistance);
            Hit = new ChunkSurfaceHit();
            if (ListPieceHits != null)
            {
                ListPieceHits.Clear();
            }
            if (Chunks == null)
            {
                return false;
            }

            float Best = MaximumDistance;
            bool Found = false;
            ListWorldChunk.Clear();
            ListWorlds.Clear();
            foreach (MapInfo ActiveChunk in Chunks)
            {
                if (ActiveChunk == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Shift(ActiveChunk);
                Ray Local = new Ray(Ray.Position - Shift, Ray.Direction);
                if (ActiveChunk.Structures != null)
                {
                    ListWorldChunk.Add(ActiveChunk);
                    if (!ListWorlds.Contains(ActiveChunk.Structures))
                    {
                        ListWorlds.Add(ActiveChunk.Structures);
                    }
                }

                if (TestPieces(ActiveChunk, ActiveChunk.LooseFurniture, ActiveChunk.LooseBuildings, null, Ray, Local, HighestFloor, SurfacePlacement, SelectPassable, Visibility, Sight, Excluded,
                    Shift, MaximumDistance, ListPieceHits, SkipLocked, ref Best, ref Hit))
                {
                    Found = true;
                }

                TrunkSet Trunks = TrunksOf(ActiveChunk);
                if (Trunks != null)
                {
                    TrunkVisitor Visitor = new TrunkVisitor();
                    Visitor.Trunks = Trunks.Trunks;
                    Visitor.Hulls = Trunks.Hulls;
                    Visitor.Local = Local;
                    Trunks.Tree.Raycast(Local, ref Best, ref Visitor);
                    if (Visitor.Found)
                    {
                        Found = true;
                        Hit = new ChunkSurfaceHit(ActiveChunk, Ray.Position + Ray.Direction * Best, Visitor.Normal, Best, null, null, Trunks.Sources[Visitor.Nearest]);
                    }
                }
            }

            if (ListWorlds.Count == 0)
            {
                return Found;
            }

            // A structure is found from any chunk it reaches into; the hit reports the chunk under the hit point.
            foreach (StructureWorld StructureSource in ListWorlds)
            {
                ListNearStructure.Clear();
                StructureSource.Overlapping(ListWorldChunk, 0f, ListNearStructure);
                foreach (Structure ActiveStructure in ListNearStructure)
                {
                    BoundingBox Bounds = ActiveStructure.Bounds;
                    BoundingBox Rendered = ChunkSurfaceQuery.Padded(new Vector3(Bounds.Min.X, Bounds.Min.Z, Bounds.Min.Y), new Vector3(Bounds.Max.X, Bounds.Max.Z, Bounds.Max.Y));
                    float? Enter = Ray.Intersects(Rendered);
                    if (!Enter.HasValue || Enter.Value > MaximumDistance || ListPieceHits == null && Enter.Value > Best)
                    {
                        continue;
                    }

                    Ray StructureRay = new Ray(Ray.Position - ChunkOrigin.Shift(ActiveStructure.OriginX, ActiveStructure.OriginY), Ray.Direction);
                    if (TestPieces(null, ActiveStructure.Furniture, ActiveStructure.Buildings, ListWorldChunk, Ray, StructureRay, HighestFloor, SurfacePlacement, SelectPassable, Visibility, Sight, Excluded,
                        ChunkOrigin.Shift(ActiveStructure.OriginX, ActiveStructure.OriginY), MaximumDistance, ListPieceHits, SkipLocked, ref Best, ref Hit))
                    {
                        Found = true;
                    }
                }
            }

            return Found;
        }

        static bool TestPieces(MapInfo Home, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, IList<MapInfo> HitChunks, Ray Ray, Ray Local, int HighestFloor,
            bool SurfacePlacement, bool SelectPassable, SceneVisibility Visibility, PieceSight? Sight, ICollection<PlacedPiece> Excluded, Vector3 Shift, float MaximumDistance, List<ChunkSurfaceHit> ListPieceHits,
            bool SkipLocked, ref float Best, ref ChunkSurfaceHit Hit)
        {
            bool Found = false;
            if (Furniture != null)
            {
                foreach (FurnitureItem ActiveFurniture in Furniture)
                {
                    float Reach = Best;
                    if (ListPieceHits != null)
                    {
                        Reach = MaximumDistance;
                    }
                    bool CanMeetRay = ActiveFurniture != null && (SurfacePlacement || ActiveFurniture.SolidReach.IsNear(Local, Reach));
                    if (!CanMeetRay || (Excluded != null && Excluded.Contains(ActiveFurniture)) || ActiveFurniture.Floor > HighestFloor
                        || (Visibility != null && (!Visibility.Shows(ActiveFurniture) || SkipLocked && Visibility.IsLocked(ActiveFurniture)))
                        || (!SelectPassable && ActiveFurniture.Kind == BoxKind.Passable && (!SurfacePlacement || BuildCatalog.PlacementOcclusion(ActiveFurniture.Model) == null))
                        || !TestFurniture(ActiveFurniture, Local, SurfacePlacement, ref Reach, out Vector3 Normal))
                    {
                        continue;
                    }

                    Found = true;
                    Vector3 WorldPosition = Ray.Position + Ray.Direction * Reach;
                    ChunkSurfaceHit Contact = new ChunkSurfaceHit(ChunkAt(Home, HitChunks, WorldPosition), WorldPosition, Normal, Reach, ActiveFurniture, null);
                    RecordPieceHit(Contact, ListPieceHits, ref Best, ref Hit);
                }
            }

            if (Buildings != null)
            {
                foreach (BuildingItem ActiveBuilding in Buildings)
                {
                    float Reach = Best;
                    if (ListPieceHits != null)
                    {
                        Reach = MaximumDistance;
                    }
                    bool CanMeetRay = ActiveBuilding != null && ActiveBuilding.SolidReach.IsNear(Local, Reach);
                    if (!CanMeetRay || ActiveBuilding.Floor > HighestFloor || (Excluded != null && Excluded.Contains(ActiveBuilding))
                        || (Visibility != null && (!Visibility.Shows(ActiveBuilding) || SkipLocked && Visibility.IsLocked(ActiveBuilding)))
                        || !PickBuilding(ActiveBuilding, Local, Sight, Shift, ref Reach, out Vector3 Normal))
                    {
                        continue;
                    }

                    Found = true;
                    Vector3 WorldPosition = Ray.Position + Ray.Direction * Reach;
                    ChunkSurfaceHit Contact = new ChunkSurfaceHit(ChunkAt(Home, HitChunks, WorldPosition), WorldPosition, Normal, Reach, null, ActiveBuilding);
                    RecordPieceHit(Contact, ListPieceHits, ref Best, ref Hit);
                }
            }

            return Found;
        }

        static void RecordPieceHit(ChunkSurfaceHit Contact, List<ChunkSurfaceHit> ListPieceHits, ref float Best, ref ChunkSurfaceHit Hit)
        {
            if (Contact.Distance <= Best)
            {
                Best = Contact.Distance;
                Hit = Contact;
            }
            if (ListPieceHits == null || Contact.Chunk == null)
            {
                return;
            }

            // Put equal-depth contacts in nearest-picker order (the later piece wins a tie).
            int Index = ListPieceHits.Count;
            while (Index > 0 && ListPieceHits[Index - 1].Distance >= Contact.Distance)
            {
                Index--;
            }
            ListPieceHits.Insert(Index, Contact);
        }

        static MapInfo ChunkAt(MapInfo Fallback, IList<MapInfo> ListChunkToSearch, Vector3 WorldPosition)
        {
            if (ListChunkToSearch == null)
            {
                return Fallback;
            }

            foreach (MapInfo SearchChunk in ListChunkToSearch)
            {
                if (SearchChunk == null || SearchChunk.MapMapContainer == null)
                {
                    continue;
                }

                double OffsetX = SearchChunk.MapMapContainer.OffsetX;
                double OffsetY = SearchChunk.MapMapContainer.OffsetY;
                if (WorldPosition.X >= OffsetX && WorldPosition.Z >= OffsetY && WorldPosition.X < OffsetX + SearchChunk.MapMapContainer.SpanX
                    && WorldPosition.Z < OffsetY + SearchChunk.MapMapContainer.SpanY)
                {
                    return SearchChunk;
                }
            }

            return Fallback;
        }

        static bool TestFurniture(FurnitureItem Item, Ray Local, bool SurfacePlacement, ref float Best, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            if (SurfacePlacement)
            {
                PieceTriangle[] ArrayMesh = BuildCatalog.PlacementOcclusion(Item.Model);
                if (ArrayMesh != null)
                {
                    BoxVolume Visible = Item.VisibleBody();
                    float Scale = Item.Height / Item.ModelMeters;
                    Visible.MapToLocal(Local.Position.X, Local.Position.Z, out float Across, out float Depth);
                    Vector3 Position = new Vector3(Across, Local.Position.Y - Visible.Position.Z, Depth) / Scale - Item.ModelShift;
                    Vector3 Direction = Vector3.TransformNormal(Local.Direction, Matrix.CreateRotationY(Visible.Angle));
                    Ray ModelRay = new Ray(Position, Direction);
                    float ModelDistance = Best / Scale;
                    Vector3 HalfSize = new Vector3(Item.Width, 0f, Item.Length) * (.5f / Scale);
                    BoundingBox Bounds = new BoundingBox(-HalfSize - Item.ModelShift, HalfSize + Vector3.Up * Item.ModelMeters - Item.ModelShift);
                    float? Entry = ModelRay.Intersects(Bounds);
                    if (!Entry.HasValue || Entry.Value > ModelDistance || !TestPieceMesh(ArrayMesh, ModelRay, ref ModelDistance, out Vector3 Face))
                    {
                        return false;
                    }

                    Best = ModelDistance * Scale;
                    Normal = Vector3.TransformNormal(Face, Matrix.CreateRotationY(-Visible.Angle));
                    return true;
                }
            }

            if (Item.HasModelCollision())
            {
                bool HitModel = false;
                foreach (BoxVolume Solid in Item.CollisionVolumes())
                {
                    if (TestBox(Solid, Local, ref Best, out Vector3 Face))
                    {
                        HitModel = true;
                        Normal = Face;
                    }
                }
                return HitModel;
            }

            if (Item.Brushes == null || Item.Brushes.Count == 0)
            {
                return TestBox(Item.VisibleBody(), Local, ref Best, out Normal);
            }

            bool Found = false;
            foreach (ConvexBrush ActiveBrush in Item.Brushes)
            {
                if (ActiveBrush != null && TestBrush(ActiveBrush, Local, ref Best, out Vector3 Face))
                {
                    Found = true;
                    Normal = Face;
                }
            }

            return Found;
        }

        static bool PickBuilding(BuildingItem Item, Ray Local, PieceSight? Sight, Vector3 Shift, ref float Best, out Vector3 Normal)
        {
            if (Sight.HasValue && Sight.Value.HideAbove)
            {
                bool Opening = Item.Kind == BuildingKind.Door || Item.Kind == BuildingKind.Window;
                if ((Opening || Item.Kind == BuildingKind.Wall) && PlacedBoxDraw.CutawayShell(Item.Body, Opening, Shift, Sight.Value.Eye, Sight.Value.Forward, Sight.Value.Look, out BoxVolume Stub))
                {
                    Normal = Vector3.Zero;
                    return Stub.Height >= 1f && TestBox(Stub, Local, ref Best, out Normal);
                }
            }
            return TestBuilding(Item, Local, ref Best, out Normal);
        }

        // Shortens Best to where a ray in the piece's structure frame first meets the piece, against the solids physics blocks with.
        public static bool GetBuildingHit(BuildingItem Item, Ray Local, ref float Best)
        {
            Vector3 Normal;
            return GetBuildingHit(Item, Local, ref Best, out Normal);
        }

        public static bool GetBuildingHit(BuildingItem Item, Ray Local, ref float Best, out Vector3 Normal)
        {
            return TestBuilding(Item, Local, ref Best, out Normal);
        }

        static bool TestBuilding(BuildingItem Item, Ray Local, ref float Best, out Vector3 Normal)
        {
            bool Found = false;
            Normal = Vector3.Zero;
            if (Item.HasModelCollision())
            {
                foreach (BoxVolume Solid in Item.ModelSolids())
                {
                    if (TestBox(Solid, Local, ref Best, out Vector3 HitNormal))
                    {
                        Found = true;
                        Normal = HitNormal;
                    }
                }
            }
            else if (!Item.HasWalkSurface() && Item.SolidTriangleCount() == 0)
            {
                Found = TestBox(Item.Body, Local, ref Best, out Normal);
            }

            foreach (BoxVolume Surface in Item.WalkSurfaces())
            {
                if (TestBox(Surface, Local, ref Best, out Vector3 HitNormal))
                {
                    Found = true;
                    Normal = HitNormal;
                }
            }

            if (Item.WalkTriangleCount() > 0 && TestPieceMesh(Item.WalkTriangles(), Local, ref Best, out Vector3 WalkNormal))
            {
                Found = true;
                Normal = WalkNormal;
            }
            if (Item.SolidTriangleCount() > 0 && TestPieceMesh(Item.SolidTriangles(), Local, ref Best, out Vector3 SolidNormal))
            {
                Found = true;
                Normal = SolidNormal;
            }

            if (Item.TryHull(out BoxVolume Hull) && TestBox(Hull, Local, ref Best, out Vector3 Face))
            {
                Found = true;
                Normal = Face;
            }

            return Found;
        }

        static bool TestPieceMesh(IEnumerable<PieceTriangle> Triangles, Ray Local, ref float Best, out Vector3 Normal)
        {
            bool Found = false;
            Normal = Vector3.Zero;
            foreach (PieceTriangle Triangle in Triangles)
            {
                Vector3 A = new Vector3(Triangle.A.X, Triangle.A.Z, Triangle.A.Y);
                Vector3 B = new Vector3(Triangle.B.X, Triangle.B.Z, Triangle.B.Y);
                Vector3 C = new Vector3(Triangle.C.X, Triangle.C.Z, Triangle.C.Y);
                if (ChunkSurfaceQuery.HitTriangle(Local, A, B, C, ref Best, out Vector3 Face))
                {
                    Found = true;
                    Normal = Face;
                }
            }
            return Found;
        }

        internal static void CollectNearby(MapInfo Chunk, HashSet<Point> SetCells, List<BoxVolume> ListBoxes, List<TreeTrunk> ListHulls)
        {
            TrunkSet Forest = TrunksOf(Chunk);
            if (Forest == null)
            {
                return;
            }
            HashSet<int> SetNearby = new HashSet<int>();
            foreach (Point CenterCell in SetCells)
            {
                Vector3 Corner = new Vector3(CenterCell.X * PhysicsManager.ForestCellSize, 0f, CenterCell.Y * PhysicsManager.ForestCellSize) - ChunkOrigin.Shift(Chunk);
                Vector3 Low = new Vector3(Corner.X - PhysicsManager.ForestCellSize, float.MinValue, Corner.Z - PhysicsManager.ForestCellSize);
                Vector3 High = new Vector3(Corner.X + 2f * PhysicsManager.ForestCellSize, float.MaxValue, Corner.Z + 2f * PhysicsManager.ForestCellSize);
                Forest.Tree.CollectOverlapping(new BoundingBox(Low, High), SetNearby);
            }
            foreach (int NearbyIndex in SetNearby)
            {
                if (NearbyIndex < Forest.Trunks.Length)
                {
                    ListBoxes.Add(Forest.Trunks[NearbyIndex]);
                }
                else
                {
                    ListHulls.Add(Forest.Hulls[NearbyIndex - Forest.Trunks.Length]);
                }
            }
        }

        static TrunkSet TrunksOf(MapInfo Chunk)
        {
            List<ScatterSpot> ListSource = Chunk.Scatter;
            if (ListSource == null || ListSource.Count == 0)
            {
                return null;
            }

            // Same invalidation physics uses for trunk solids: the scatter list and its size.
            if (TrunkSets.TryGetValue(Chunk, out TrunkSet Known) && ReferenceEquals(Known.Source, ListSource) && Known.Count == ListSource.Count)
            {
                if (Known.Trunks.Length == 0 && Known.Hulls.Length == 0)
                {
                    return null;
                }
                else
                {
                    return Known;
                }
            }

            List<BoxVolume> ListTrunks = new List<BoxVolume>();
            List<TreeTrunk> ListHulls = new List<TreeTrunk>();
            List<int> BoxSources = new List<int>();
            List<int> HullSources = new List<int>();
            ForestScatter.Collect(Chunk, ListTrunks, ListHulls, BoxSources, HullSources);
            BoxSources.AddRange(HullSources);

            TrunkSet Built = new TrunkSet();
            Built.Source = ListSource;
            Built.Sources = BoxSources.ToArray();
            Built.Count = ListSource.Count;
            Built.Trunks = ListTrunks.ToArray();
            Built.Hulls = ListHulls.ToArray();
            BoundingBox[] ArrayBounds = new BoundingBox[Built.Trunks.Length + Built.Hulls.Length];
            for (int B = 0; B < Built.Trunks.Length; B++)
            {
                ArrayBounds[B] = BoundsOf(Built.Trunks[B]);
            }
            for (int H = 0; H < Built.Hulls.Length; H++)
            {
                ArrayBounds[Built.Trunks.Length + H] = Built.Hulls[H].Bounds();
            }

            Built.Tree = new BoundsTree(ArrayBounds);
            TrunkSets.AddOrUpdate(Chunk, Built);
            if (ArrayBounds.Length == 0)
            {
                return null;
            }
            else
            {
                return Built;
            }
        }

        // Render-space bounds of a simulation box turned around the vertical axis.
        static BoundingBox BoundsOf(BoxVolume Box)
        {
            float Cose = Math.Abs((float)Math.Cos(Box.Angle));
            float Sine = Math.Abs((float)Math.Sin(Box.Angle));
            float ReachX = Box.Width * 0.5f * Cose + Box.Length * 0.5f * Sine;
            float ReachY = Box.Width * 0.5f * Sine + Box.Length * 0.5f * Cose;
            return ChunkSurfaceQuery.Padded(new Vector3(Box.Position.X - ReachX, Box.Position.Z, Box.Position.Y - ReachY), new Vector3(Box.Position.X + ReachX, Box.Position.Z + Box.Height, Box.Position.Y + ReachY));
        }

        // Rays starting inside a solid ignore it, so a camera inside a hull can still pick what is around it.
        static bool TestBox(BoxVolume Box, Ray Local, ref float Best, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            if (Box.Width <= 0.01f || Box.Length <= 0.01f || Box.Height <= 0.01f)
            {
                return false;
            }

            float Cose = (float)Math.Cos(Box.Angle);
            float Sine = (float)Math.Sin(Box.Angle);
            float DX = Local.Position.X - Box.Position.X;
            float DY = Local.Position.Z - Box.Position.Y;
            float Enter = float.NegativeInfinity;
            float Leave = Best;
            int Axis = -1;
            float Side = 0f;
            if (!Slab(0, DX * Cose + DY * Sine, Local.Direction.X * Cose + Local.Direction.Z * Sine, -Box.Width * 0.5f, Box.Width * 0.5f, ref Enter, ref Leave, ref Axis, ref Side)
                || !Slab(1, -DX * Sine + DY * Cose, -Local.Direction.X * Sine + Local.Direction.Z * Cose, -Box.Length * 0.5f, Box.Length * 0.5f, ref Enter, ref Leave, ref Axis, ref Side)
                || !Slab(2, Local.Position.Y - Box.Position.Z, Local.Direction.Y, 0f, Box.Height, ref Enter, ref Leave, ref Axis, ref Side))
            {
                return false;
            }

            if (Axis < 0 || Enter < 0f)
            {
                return false;
            }

            Best = Enter;
            if (Axis == 0)
            {
                Normal = new Vector3(Cose, 0f, Sine) * Side;
            }
            else if (Axis == 1)
            {
                Normal = new Vector3(-Sine, 0f, Cose) * Side;
            }
            else
            {
                Normal = Vector3.Up * Side;
            }

            return true;
        }

        static bool Slab(int Index, float Origin, float Direction, float Low, float High, ref float Enter, ref float Leave, ref int Axis, ref float Side)
        {
            if (Math.Abs(Direction) < 0.0000001f)
            {
                return Origin >= Low && Origin <= High;
            }

            float NearAdjustment;

            if (Direction > 0f)
            {
                NearAdjustment = Low;
            }
            else
            {
                NearAdjustment = High;
            }

            float Near = ((NearAdjustment) - Origin) / Direction;
            float FarAdjustment;

            if (Direction > 0f)
            {
                FarAdjustment = High;
            }
            else
            {
                FarAdjustment = Low;
            }

            float Far = ((FarAdjustment) - Origin) / Direction;
            if (Near > Enter)
            {
                Enter = Near;
                Axis = Index;
                if (Direction > 0f)
                {
                    Side = -1f;
                }
                else
                {
                    Side = 1f;
                }
            }

            Leave = Math.Min(Leave, Far);
            return Enter <= Leave;
        }

        // Brush planes are in chunk-local render space: inside is Normal·Point <= W.
        internal static bool TestBrush(ConvexBrush Brush, Ray Local, ref float Best, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            if (Brush.Planes.Count == 0)
            {
                return false;
            }

            float Enter = float.NegativeInfinity;
            float Leave = Best;
            foreach (Vector4 ActivePlane in Brush.Planes)
            {
                Vector3 Facing = new Vector3(ActivePlane.X, ActivePlane.Y, ActivePlane.Z);
                float Toward = Vector3.Dot(Facing, Local.Direction);
                float Room = ActivePlane.W - Vector3.Dot(Facing, Local.Position);
                if (Math.Abs(Toward) < 0.0000001f)
                {
                    if (Room < 0f)
                    {
                        return false;
                    }

                    continue;
                }

                float Along = Room / Toward;
                if (Toward < 0f)
                {
                    if (Along > Enter)
                    {
                        Enter = Along;
                        Normal = Facing;
                    }
                }
                else
                {
                    Leave = Math.Min(Leave, Along);
                }

                if (Enter > Leave)
                {
                    return false;
                }
            }

            if (Enter < 0f || Normal.LengthSquared() <= 0f)
            {
                return false;
            }

            Best = Enter;
            Normal.Normalize();
            return true;
        }
    }
}
