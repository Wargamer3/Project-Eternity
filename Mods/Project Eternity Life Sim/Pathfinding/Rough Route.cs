using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The outline of a long walk, over squares of 2 m. It goes around the houses, the water, the cliffs and the walls of the great buildings. What is smaller, as a fence and its gate,
    /// is left to the legs of the walk, each found on the shared mesh. A square is looked at only when the search comes to it.
    /// </summary>
    public sealed class RoughRoute
    {
        private const float Side = 2f * PracticeMath.UnitsPerMeter;
        // How far aside of a straight walk a detour is looked for.
        private const float Detour = 64f * PracticeMath.UnitsPerMeter;
        // A lot wider than this is a garden, a terrace or a whole quarter: one walks in it, between its walls.
        private const float WidestHouse = 20f * PracticeMath.UnitsPerMeter;
        // A leg of the walk finds its way around anything shorter.
        private const float ShortestWall = 4f * PracticeMath.UnitsPerMeter;
        // The search stops there: a place closed on every side would have it look at the whole world.
        private const int MostSquares = 6000;
        private const int OpenRingCount = 4;

        private readonly PathWorld World;
        // Null when nothing is built.
        private readonly StructureWorld Buildings;
        private readonly float RoadPreference;
        private readonly Dictionary<long, RoughSquare> DicSquareByKey;
        // What stands on each square, by its key.
        private readonly Dictionary<long, List<BuildingZone>> DicLotByKey;
        private readonly Dictionary<long, List<BoxVolume>> DicWallByKey;
        private readonly Dictionary<long, List<BoxVolume>> DicDeckByKey;
        private readonly Dictionary<long, List<RoadTravel.RoadPatch>> DicRoadByKey;
        // The least a step can cost, so the search never thinks a road farther than it is.
        private float LowestStepCost;

        public RoughRoute(PathWorld World, StructureWorld Buildings, float RoadPreference)
        {
            this.World = World;
            this.Buildings = Buildings;
            this.RoadPreference = RoadPreference;
            DicSquareByKey = new Dictionary<long, RoughSquare>();
            DicLotByKey = new Dictionary<long, List<BuildingZone>>();
            DicWallByKey = new Dictionary<long, List<BoxVolume>>();
            DicDeckByKey = new Dictionary<long, List<BoxVolume>>();
            DicRoadByKey = new Dictionary<long, List<RoadTravel.RoadPatch>>();
            LowestStepCost = 1f;
        }

        // The places and the points are in the space of the world. Empty when no way is found.
        public List<Vector3> GetPoints(Vector3 Start, Vector3 Goal)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            NoteBuildings(Vector3.Min(Start, Goal) - new Vector3(Detour), Vector3.Max(Start, Goal) + new Vector3(Detour));
            RoughSquare FirstSquare = GetOpenSquareNear(GetPlaceOutside(Start));
            RoughSquare LastSquare = GetOpenSquareNear(GetPlaceOutside(Goal));
            if (FirstSquare == null || LastSquare == null || !Connects(FirstSquare, LastSquare))
            {
                return ListPoint;
            }

            ListPoint.Add(Goal);
            for (RoughSquare WalkedSquare = LastSquare; WalkedSquare != null; WalkedSquare = WalkedSquare.Previous)
            {
                ListPoint.Add(WalkedSquare.Middle);
            }

            ListPoint.Add(Start);
            ListPoint.Reverse();
            return ListPoint;
        }

        private bool Connects(RoughSquare FirstSquare, RoughSquare LastSquare)
        {
            PriorityQueue<RoughSquare, float> QueueSquare = new PriorityQueue<RoughSquare, float>();
            FirstSquare.Cost = 0f;
            QueueSquare.Enqueue(FirstSquare, 0f);
            int DoneCount = 0;
            while (QueueSquare.Count > 0 && DoneCount < MostSquares)
            {
                RoughSquare NearestSquare = QueueSquare.Dequeue();
                if (NearestSquare == LastSquare)
                {
                    return true;
                }

                if (!NearestSquare.IsDone)
                {
                    NearestSquare.IsDone = true;
                    DoneCount++;
                    LookAround(NearestSquare, LastSquare, QueueSquare);
                }
            }

            return false;
        }

        private void LookAround(RoughSquare FromSquare, RoughSquare LastSquare, PriorityQueue<RoughSquare, float> QueueSquare)
        {
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    RoughSquare NextSquare = GetSquare(FromSquare.X + X, FromSquare.Y + Y);
                    if (!NextSquare.IsOpen || NextSquare.IsDone || !CanStep(FromSquare, NextSquare))
                    {
                        continue;
                    }

                    // Between two squares that touch by a corner, there must be room beside the corner.
                    bool IsAcrossCorner = X != 0 && Y != 0;
                    if (IsAcrossCorner && (!GetSquare(FromSquare.X + X, FromSquare.Y).IsOpen || !GetSquare(FromSquare.X, FromSquare.Y + Y).IsOpen))
                    {
                        continue;
                    }

                    float Cost = FromSquare.Cost + Vector3.Distance(FromSquare.Middle, NextSquare.Middle) * NextSquare.StepCost;
                    if (Cost < NextSquare.Cost)
                    {
                        NextSquare.Cost = Cost;
                        NextSquare.Previous = FromSquare;
                        QueueSquare.Enqueue(NextSquare, Cost + Vector3.Distance(NextSquare.Middle, LastSquare.Middle) * LowestStepCost);
                    }
                }
            }
        }

        private bool CanStep(RoughSquare FromSquare, RoughSquare NextSquare)
        {
            Vector3 Step = NextSquare.Middle - FromSquare.Middle;
            float Length = new Vector2(Step.X, Step.Y).Length();
            if (Math.Abs(Step.Z) > Length * GetSteepestRise())
            {
                return false;
            }

            List<BoxVolume> ListWall;
            if (DicWallByKey.TryGetValue(GetKey(FromSquare.X, FromSquare.Y), out ListWall))
            {
                // What one steps over or walks under is not in the way.
                Vector3 From = FromSquare.Middle + Vector3.UnitZ * (NavMeshLimits.AgentMaxClimb + 1f);
                Vector3 To = NextSquare.Middle + Vector3.UnitZ * (NavMeshLimits.StandingHeight - 1f);
                foreach (BoxVolume Wall in ListWall)
                {
                    if (Wall.Hits(From, To))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static float GetSteepestRise()
        {
            return MathF.Tan(MathHelper.ToRadians(NavMeshLimits.MaxWalkableSlope));
        }

        private static long GetKey(int X, int Y)
        {
            return WorldStream.Key(X, Y);
        }

        private static int GetIndex(float WorldPosition)
        {
            return Convert.ToInt32(Math.Floor(WorldPosition / Side));
        }

        private RoughSquare GetSquare(int X, int Y)
        {
            long Key = GetKey(X, Y);
            RoughSquare KnownSquare;
            if (!DicSquareByKey.TryGetValue(Key, out KnownSquare))
            {
                KnownSquare = CreateSquare(X, Y, Key);
                DicSquareByKey.Add(Key, KnownSquare);
            }

            return KnownSquare;
        }

        private RoughSquare CreateSquare(int X, int Y, long Key)
        {
            Vector2 Center = new Vector2((X + .5f) * Side, (Y + .5f) * Side);
            MapInfo Chunk = World.GetChunkAt(Center.X, Center.Y);
            if (!PathWorld.HasLand(Chunk) || IsInLot(Key, Center))
            {
                return new RoughSquare(X, Y, new Vector3(Center, 0f), false, 1f);
            }

            Vector2 Local = Center - StructureWorld.OriginOf(Chunk);
            float Height;
            float SlopeX;
            float SlopeY;
            bool IsOpen = Chunk.Heights.Sample(Local.X, Local.Y, out Height, out SlopeX, out SlopeY) && new Vector2(SlopeX, SlopeY).Length() <= GetSteepestRise();
            // The land can't tell the floors of a tunnel apart.
            if (Chunk.Heights.Excavation != null && Chunk.Heights.Excavation.Affects(Local.X - Side * .5f, Local.Y - Side * .5f, Local.X + Side * .5f, Local.Y + Side * .5f))
            {
                IsOpen = false;
            }

            if (LocalPathQuery.IsFlooded(Chunk, Local.X, Local.Y, Height))
            {
                IsOpen = HasDeck(Key, Center, ref Height);
            }

            Vector3 Middle = new Vector3(Center, Height);
            return new RoughSquare(X, Y, Middle, IsOpen, GetStepCost(Key, Middle));
        }

        private bool IsInLot(long Key, Vector2 Center)
        {
            List<BuildingZone> ListLot;
            if (DicLotByKey.TryGetValue(Key, out ListLot))
            {
                foreach (BuildingZone Lot in ListLot)
                {
                    if (Lot.SignedDistanceWorld(Center.X, Center.Y) <= PhysicsManager.CharacterRadius)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Whether a bridge or a ford goes over the water there. Height becomes that of what one walks on.
        private bool HasDeck(long Key, Vector2 Center, ref float Height)
        {
            List<BoxVolume> ListDeck;
            if (DicDeckByKey.TryGetValue(Key, out ListDeck))
            {
                foreach (BoxVolume Deck in ListDeck)
                {
                    if (Deck.FootprintContains(Center.X, Center.Y))
                    {
                        Height = Math.Max(Height, Deck.Position.Z + Deck.Height);
                        return true;
                    }
                }
            }

            return false;
        }

        private float GetStepCost(long Key, Vector3 Middle)
        {
            float Speed = 1f;
            List<RoadTravel.RoadPatch> ListRoad;
            if (DicRoadByKey.TryGetValue(Key, out ListRoad))
            {
                foreach (RoadTravel.RoadPatch Road in ListRoad)
                {
                    if (Road.Contains(Middle, Side * .5f))
                    {
                        Speed = Math.Max(Speed, RoadTravel.Speed(Road.Area));
                    }
                }
            }

            return GetStepCost(Speed);
        }

        // Someone who likes the roads finds them shorter, and longer for someone who avoids them.
        private float GetStepCost(float Speed)
        {
            if (Speed <= 1f || RoadPreference == 0f)
            {
                return 1f;
            }

            float Rate = Speed * MathF.Pow(2f, Math.Abs(RoadPreference));
            if (RoadPreference > 0f)
            {
                return 1f / Rate;
            }

            return Rate;
        }

        // The way into a building and out of it goes by its door.
        private Vector3 GetPlaceOutside(Vector3 Place)
        {
            List<BuildingZone> ListLot;
            if (DicLotByKey.TryGetValue(GetKey(GetIndex(Place.X), GetIndex(Place.Y)), out ListLot))
            {
                foreach (BuildingZone Lot in ListLot)
                {
                    if (Lot.ContainsWorld(Place.X, Place.Y))
                    {
                        return new Vector3(Convert.ToSingle(Lot.OriginX) + Lot.Door.X, Convert.ToSingle(Lot.OriginY) + Lot.Door.Y, Lot.Door.Z);
                    }
                }
            }

            return Place;
        }

        // Null when nothing is open around the place.
        private RoughSquare GetOpenSquareNear(Vector3 Place)
        {
            int PlaceX = GetIndex(Place.X);
            int PlaceY = GetIndex(Place.Y);
            for (int R = 0; R <= OpenRingCount; R++)
            {
                RoughSquare NearestSquare = null;
                for (int X = -R; X <= R; X++)
                {
                    for (int Y = -R; Y <= R; Y++)
                    {
                        RoughSquare NearSquare = GetSquare(PlaceX + X, PlaceY + Y);
                        if (NearSquare.IsOpen && (NearestSquare == null || Vector3.Distance(NearSquare.Middle, Place) < Vector3.Distance(NearestSquare.Middle, Place)))
                        {
                            NearestSquare = NearSquare;
                        }
                    }
                }

                if (NearestSquare != null)
                {
                    return NearestSquare;
                }
            }

            return null;
        }

        private void NoteBuildings(Vector3 Lowest, Vector3 Highest)
        {
            foreach (MapInfo Chunk in World.GetChunks())
            {
                Vector2 Origin = StructureWorld.OriginOf(Chunk);
                if (PathWorld.HasLand(Chunk) && Origin.X <= Highest.X && Origin.Y <= Highest.Y && Origin.X + PathWorld.GetSpan(Chunk).X >= Lowest.X && Origin.Y + PathWorld.GetSpan(Chunk).Y >= Lowest.Y)
                {
                    NoteWays(Chunk.LooseBuildings, new Vector3(Origin, 0f));
                }
            }

            if (Buildings == null)
            {
                return;
            }

            List<Structure> ListBuilding = new List<Structure>();
            Buildings.Overlapping(Lowest.X, Lowest.Y, Highest.X, Highest.Y, ListBuilding);
            foreach (Structure Building in ListBuilding)
            {
                NoteWays(Building.Buildings, new Vector3(Building.Origin, 0f));
                BoundingBox Bounds = Building.Bounds;
                float LongestSide = Math.Max(Bounds.Max.X - Bounds.Min.X, Bounds.Max.Y - Bounds.Min.Y);
                if (Building.Lot != null && Building.Lot.Rects.Count > 0 && LongestSide <= WidestHouse)
                {
                    NoteLot(Building.Lot);
                }
                else if (LongestSide > WidestHouse)
                {
                    NoteWalls(Building);
                }
            }
        }

        // The roads, the bridges and the fords.
        private void NoteWays(List<BuildingItem> ListPiece, Vector3 Shift)
        {
            foreach (BuildingItem Piece in ListPiece)
            {
                SurfaceItem Card = WallCatalog.FittedModel(Piece.Model);
                if (Card != null && Card.GroundConnectedWalkSurface)
                {
                    foreach (BoxVolume Surface in Piece.FloorSurfaces())
                    {
                        NoteBox(DicDeckByKey, Surface, Shift);
                    }
                }
            }

            List<RoadTravel.RoadPatch> ListRoad = new List<RoadTravel.RoadPatch>();
            RoadTravel.AddRoads(ListPiece, Shift, ListRoad);
            foreach (RoadTravel.RoadPatch Road in ListRoad)
            {
                if (Road.Area == NavArea.ShallowWater)
                {
                    NoteBox(DicDeckByKey, Road.Box, Vector3.Zero);
                }
                else if (RoadPreference != 0f)
                {
                    NoteRoad(Road);
                }
            }
        }

        private void NoteRoad(RoadTravel.RoadPatch Road)
        {
            LowestStepCost = Math.Min(LowestStepCost, GetStepCost(RoadTravel.Speed(Road.Area)));
            foreach (long Key in GetKeysUnder(Road.Box))
            {
                List<RoadTravel.RoadPatch> ListRoad;
                if (!DicRoadByKey.TryGetValue(Key, out ListRoad))
                {
                    ListRoad = new List<RoadTravel.RoadPatch>();
                    DicRoadByKey.Add(Key, ListRoad);
                }

                ListRoad.Add(Road);
            }
        }

        private void NoteLot(BuildingZone Lot)
        {
            double MinX;
            double MinY;
            double MaxX;
            double MaxY;
            Lot.Bounds(out MinX, out MinY, out MaxX, out MaxY);
            int LastX = GetIndex(Convert.ToSingle(MaxX)) + 1;
            int LastY = GetIndex(Convert.ToSingle(MaxY)) + 1;
            for (int X = GetIndex(Convert.ToSingle(MinX)) - 1; X <= LastX; X++)
            {
                for (int Y = GetIndex(Convert.ToSingle(MinY)) - 1; Y <= LastY; Y++)
                {
                    List<BuildingZone> ListLot;
                    if (!DicLotByKey.TryGetValue(GetKey(X, Y), out ListLot))
                    {
                        ListLot = new List<BuildingZone>();
                        DicLotByKey.Add(GetKey(X, Y), ListLot);
                    }

                    ListLot.Add(Lot);
                }
            }
        }

        private void NoteWalls(Structure Building)
        {
            List<BoxVolume> ListSolid = new List<BoxVolume>();
            StructureWorld.Solids(Building.Furniture, Building.Buildings, Building.Origin, ListSolid);
            foreach (BoxVolume Solid in ListSolid)
            {
                if (Math.Max(Solid.Width, Solid.Length) >= ShortestWall)
                {
                    NoteBox(DicWallByKey, Solid, Vector3.Zero);
                }
            }
        }

        private static void NoteBox(Dictionary<long, List<BoxVolume>> DicBoxByKey, BoxVolume Box, Vector3 Shift)
        {
            BoxVolume WorldBox = Box;
            WorldBox.Position += Shift;
            foreach (long Key in GetKeysUnder(WorldBox))
            {
                List<BoxVolume> ListBox;
                if (!DicBoxByKey.TryGetValue(Key, out ListBox))
                {
                    ListBox = new List<BoxVolume>();
                    DicBoxByKey.Add(Key, ListBox);
                }

                ListBox.Add(WorldBox);
            }
        }

        // The squares from which one step can meet the box.
        private static List<long> GetKeysUnder(BoxVolume WorldBox)
        {
            float Cose = Math.Abs(MathF.Cos(WorldBox.Angle));
            float Sine = Math.Abs(MathF.Sin(WorldBox.Angle));
            float ReachX = (WorldBox.Width * Cose + WorldBox.Length * Sine) * .5f;
            float ReachY = (WorldBox.Width * Sine + WorldBox.Length * Cose) * .5f;
            List<long> ListKey = new List<long>();
            for (int X = GetIndex(WorldBox.Position.X - ReachX) - 1; X <= GetIndex(WorldBox.Position.X + ReachX) + 1; X++)
            {
                for (int Y = GetIndex(WorldBox.Position.Y - ReachY) - 1; Y <= GetIndex(WorldBox.Position.Y + ReachY) + 1; Y++)
                {
                    ListKey.Add(GetKey(X, Y));
                }
            }

            return ListKey;
        }
    }
}
