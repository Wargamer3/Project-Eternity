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
            public int Detail;
            public BoxVolume[] Trunks;
            public BoundsTree Tree;
        }

        struct TrunkVisitor : IBoundsRayVisitor
        {
            public BoxVolume[] Trunks;
            public Ray Local;
            public bool Found;
            public Vector3 Normal;

            public void Visit(int Item, ref float Best)
            {
                if (TestBox(Trunks[Item], Local, ref Best, out Vector3 Face))
                {
                    Found = true;
                    Normal = Face;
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
            Ray = ChunkSurfaceQuery.ValidatedRay(Ray, MaximumDistance);
            Hit = new ChunkSurfaceHit();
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

                if (TestPieces(ActiveChunk, ActiveChunk.LooseFurniture, ActiveChunk.LooseBuildings, null, Ray, Local, HighestFloor, ref Best, ref Hit))
                {
                    Found = true;
                }

                TrunkSet Trunks = TrunksOf(ActiveChunk);
                if (Trunks != null)
                {
                    TrunkVisitor Visitor = new TrunkVisitor();
                    Visitor.Trunks = Trunks.Trunks;
                    Visitor.Local = Local;
                    Trunks.Tree.Raycast(Local, ref Best, ref Visitor);
                    if (Visitor.Found)
                    {
                        Found = true;
                        Hit = new ChunkSurfaceHit(ActiveChunk, Ray.Position + Ray.Direction * Best, Visitor.Normal, Best, null, null);
                    }
                }
            }

            if (ListWorlds.Count == 0)
            {
                return Found;
            }

            // A structure is found from any chunk it reaches into; the hit reports the chunk under the hit point.
            foreach (StructureWorld ActiveWorld in ListWorlds)
            {
                ListNearStructure.Clear();
                ActiveWorld.Overlapping(ListWorldChunk, 0f, ListNearStructure);
                foreach (Structure ActiveStructure in ListNearStructure)
                {
                    BoundingBox Bounds = ActiveStructure.Bounds;
                    BoundingBox Rendered = ChunkSurfaceQuery.Padded(new Vector3(Bounds.Min.X, Bounds.Min.Z, Bounds.Min.Y), new Vector3(Bounds.Max.X, Bounds.Max.Z, Bounds.Max.Y));
                    float? Enter = Ray.Intersects(Rendered);
                    if (!Enter.HasValue || Enter.Value > Best)
                    {
                        continue;
                    }

                    Ray StructureRay = new Ray(Ray.Position - ChunkOrigin.Shift(ActiveStructure.OriginX, ActiveStructure.OriginY), Ray.Direction);
                    if (TestPieces(null, ActiveStructure.Furniture, ActiveStructure.Buildings, ListWorldChunk, Ray, StructureRay, HighestFloor, ref Best, ref Hit))
                    {
                        Found = true;
                    }
                }
            }

            return Found;
        }

        static bool TestPieces(MapInfo Home, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, IList<MapInfo> HitChunks, Ray Ray, Ray Local, int HighestFloor, ref float Best,
            ref ChunkSurfaceHit Hit)
        {
            bool Found = false;
            if (Furniture != null)
            {
                foreach (FurnitureItem ActiveFurniture in Furniture)
                {
                    if (ActiveFurniture == null || ActiveFurniture.Floor > HighestFloor || !TestFurniture(ActiveFurniture, Local, ref Best, out Vector3 Normal))
                    {
                        continue;
                    }

                    Found = true;
                    Vector3 WorldPosition = Ray.Position + Ray.Direction * Best;
                    Hit = new ChunkSurfaceHit(ChunkAt(Home, HitChunks, WorldPosition), WorldPosition, Normal, Best, ActiveFurniture, null);
                }
            }

            if (Buildings != null)
            {
                foreach (BuildingItem ActiveBuilding in Buildings)
                {
                    if (ActiveBuilding == null || ActiveBuilding.Floor > HighestFloor || !TestBuilding(ActiveBuilding, Local, ref Best, out Vector3 Normal))
                    {
                        continue;
                    }

                    Found = true;
                    Vector3 WorldPosition = Ray.Position + Ray.Direction * Best;
                    Hit = new ChunkSurfaceHit(ChunkAt(Home, HitChunks, WorldPosition), WorldPosition, Normal, Best, null, ActiveBuilding);
                }
            }

            return Found;
        }

        static MapInfo ChunkAt(MapInfo Fallback, IList<MapInfo> Candidates, Vector3 WorldPosition)
        {
            if (Candidates == null)
            {
                return Fallback;
            }

            foreach (MapInfo ActiveChunk in Candidates)
            {
                if (ActiveChunk == null || ActiveChunk.MapMapContainer == null)
                {
                    continue;
                }

                double OffsetX = ActiveChunk.MapMapContainer.OffsetX;
                double OffsetY = ActiveChunk.MapMapContainer.OffsetY;
                if (WorldPosition.X >= OffsetX && WorldPosition.Z >= OffsetY && WorldPosition.X < OffsetX + ActiveChunk.MapMapContainer.SpanX
                    && WorldPosition.Z < OffsetY + ActiveChunk.MapMapContainer.SpanY)
                {
                    return ActiveChunk;
                }
            }

            return Fallback;
        }

        static bool TestFurniture(FurnitureItem Item, Ray Local, ref float Best, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            if (Item.Brushes == null || Item.Brushes.Count == 0)
            {
                return TestBox(Item.Body, Local, ref Best, out Normal);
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

        static bool TestBuilding(BuildingItem Item, Ray Local, ref float Best, out Vector3 Normal)
        {
            bool Found = TestBox(Item.Body, Local, ref Best, out Normal);
            if (Item.TryHull(out BoxVolume Hull) && TestBox(Hull, Local, ref Best, out Vector3 Face))
            {
                Found = true;
                Normal = Face;
            }

            return Found;
        }

        static TrunkSet TrunksOf(MapInfo Chunk)
        {
            List<ScatterSpot> ListSource = Chunk.Scatter;
            if (ListSource == null || ListSource.Count == 0)
            {
                return null;
            }

            // Same invalidation physics uses for trunk solids: the scatter list, its size and the tree detail setting.
            if (TrunkSets.TryGetValue(Chunk, out TrunkSet Known) && ReferenceEquals(Known.Source, ListSource) && Known.Count == ListSource.Count && Known.Detail == PictureOptions.Trees)
            {
                if (Known.Trunks.Length == 0)
                {
                    return null;
                }
                else
                {
                    return Known;
                }
            }

            List<BoxVolume> ListTrunks = new List<BoxVolume>();
            foreach (ScatterSpot ActiveSpot in ListSource)
            {
                if (ForestScatter.TrunkOf(ActiveSpot, out BoxVolume Trunk))
                {
                    ListTrunks.Add(Trunk);
                }
            }

            TrunkSet Built = new TrunkSet();
            Built.Source = ListSource;
            Built.Count = ListSource.Count;
            Built.Detail = PictureOptions.Trees;
            Built.Trunks = ListTrunks.ToArray();
            BoundingBox[] ArrayBounds = new BoundingBox[Built.Trunks.Length];
            for (int B = 0; B < ArrayBounds.Length; B++)
            {
                ArrayBounds[B] = BoundsOf(Built.Trunks[B]);
            }

            Built.Tree = new BoundsTree(ArrayBounds);
            TrunkSets.AddOrUpdate(Chunk, Built);
            if (Built.Trunks.Length == 0)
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
        static bool TestBrush(ConvexBrush Brush, Ray Local, ref float Best, out Vector3 Normal)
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
