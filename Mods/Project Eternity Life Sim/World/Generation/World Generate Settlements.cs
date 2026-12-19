using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class WorldGenerator : ICrossingTerrain
    {
        // The lot width along streets and the lot setback, from the generation settings.
        float HouseSpacing;
        float StreetGap;
        const float TavernRoadHalfLength = 160f;
        int[,] ArrayWetSampleCounts;
        readonly List<Structure> ListRoadsideStructures;
        readonly Dictionary<Vector2, List<RoadCrossing>> DicCrossingsFromBank;
        readonly List<RoadCrossing> ListBuiltCrossings;
        bool BridgeDeckAvailable;

        struct RoadBedSample
        {
            public float Distance;
            public float Height;
        }

        void BuildCities()
        {
            BuildRoadClearanceMap();
            BridgeDeckAvailable = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, VillageDock.Deck)) && File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, VillageDock.Support));
            RoadRibbon.Clear();
            TownBook Book = new TownBook();
            Book.WorldIndex = Slot.Index;
            List<Vector2> ListSites = new List<Vector2>();
            List<float> ListTownRadii = new List<float>();
            PlanTownSites(ListSites, ListTownRadii);

            List<Edge> ListEdges = Delaunay.Edges(ListSites);
            if (ListEdges.Count == 0)
            {
                for (int S = 0; S < ListSites.Count; S++)
                {
                    int Near = -1;
                    float Best = float.MaxValue;
                    for (int J = 0; J < ListSites.Count; J++)
                    {
                        if (S == J)
                        {
                            continue;
                        }

                        float Distance = Vector2.DistanceSquared(ListSites[S], ListSites[J]);
                        if (Distance < Best)
                        {
                            Best = Distance;
                            Near = J;
                        }
                    }

                    if (Near > S)
                    {
                        Edge Fallback = new Edge();
                        Fallback.A = S;
                        Fallback.B = Near;
                        Fallback.Length = (float)Math.Sqrt(Best);
                        ListEdges.Add(Fallback);
                    }
                }
            }

            // These bearings reserve street frontage before the terrain-based road network is planned.
            List<Edge> ListRoads = Spanning.Keep(ListEdges, ListSites.Count);
            List<float>[] ArrayMouths = new List<float>[ListSites.Count];
            for (int S = 0; S < ListSites.Count; S++)
            {
                ArrayMouths[S] = new List<float>();
            }

            for (int R = 0; R < ListRoads.Count; R++)
            {
                Vector2 Delta = ListSites[ListRoads[R].B] - ListSites[ListRoads[R].A];
                float Angle = (float)Math.Atan2(Delta.X, -Delta.Y);
                ArrayMouths[ListRoads[R].A].Add(Angle);
                ArrayMouths[ListRoads[R].B].Add(Angle + (float)Math.PI);
            }

            int MarketTown = GetMarketTown(ListSites.Count);
            VillageRegions Regions = new VillageRegions(ListSites, MarketTown, Settings);
            float[] ArrayReach = new float[ListSites.Count];
            List<Vector2>[] ArrayEntrances = new List<Vector2>[ListSites.Count];
            Vector2[] ArrayWells = new Vector2[ListSites.Count];
            Vector2[] ArrayStreetDirections = new Vector2[ListSites.Count];
            int[] ArrayPlannedResidents = new int[ListSites.Count];
            for (int S = 0; S < ListSites.Count; S++)
            {
                int Houses;
                int Works;
                TownSize(GetTownTier(S), out Houses, out Works);
                if (S == MarketTown)
                {
                    Works = Math.Max(1, Works);
                }
                float Heading;
                if (ArrayMouths[S].Count > 0)
                {
                    Heading = ArrayMouths[S][0];
                }
                else
                {
                    Heading = (Hash(Seed, S + 11) % 628) / 100f;
                }
                ArrayPlannedResidents[S] = 1 + Math.Max(1, Houses / 2);
                ArrayStreetDirections[S] = new Vector2(MathF.Sin(Heading), -MathF.Cos(Heading));
                Vector2 TownSite = ListSites[S];
                ArrayEntrances[S] = new List<Vector2>();
                ArrayReach[S] = StampCity(Book, S, TownSite, Houses, Works, Heading, ArrayMouths[S], Regions, ArrayEntrances[S], out ArrayWells[S]);
            }

            // Town grading can raise shorelines. Survey the finished banks before pricing any road.
            IndexRoadWater(true);
            List<Vector2>[,] ArrayTownRoads = PlanTownRoads(ListSites, ArrayEntrances);
            for (int T = 0; T < ListSites.Count; T++)
            {
                for (int N = T + 1; N < ListSites.Count; N++)
                {
                    List<Vector2> ListRoute = ArrayTownRoads[T, N];
                    if (ListRoute != null)
                    {
                        for (int R = 1; R < ListRoute.Count; R++)
                        {
                            RoadCrossing Crossing = CrossingBetween(ListRoute[R - 1], ListRoute[R]);
                            if (Crossing != null && !ListBuiltCrossings.Contains(Crossing))
                            {
                                PlaceRoadCrossing(Crossing, Regions);
                            }
                        }
                    }
                }
            }
            for (int T = 0; T < ListSites.Count; T++)
            {
                for (int N = T + 1; N < ListSites.Count; N++)
                {
                    if (ArrayTownRoads[T, N] != null)
                    {
                        StampRoad(ArrayTownRoads[T, N], Regions);
                        Book.Link(T, N);
                    }
                }
            }

            BuildRoadsideTavern(RoadRibbon.GeneratedRoutes, Regions);
            BuildRoadsideChurch(RoadRibbon.GeneratedRoutes, Regions);
            for (int S = 0; S < ListSites.Count; S++)
            {
                if (Regions.At(ListSites[S]) == VillageTheme.Abandoned)
                {
                    PlacePier(S, ListSites[S], ArrayReach[S], Regions);
                }
            }

            BuildGranaries(RoadRibbon.GeneratedRoutes, Regions);
            BuildStoneGatehouses(Book, RoadRibbon.GeneratedRoutes, Regions);
            BuildDemonicChapel(RoadRibbon.GeneratedRoutes, Regions);
            BuildBrewhouse(RoadRibbon.GeneratedRoutes, Regions);
            BuildWashhouses(ListSites, ArrayWells, RoadRibbon.GeneratedRoutes, Regions);
            PopulateTownHomes(Book, Regions, ArrayPlannedResidents, ArrayStreetDirections, ArrayWells);
            PlaceFrontPaths(Book, Regions);
            ArrayWetSampleCounts = null;
            DicCrossingsFromBank.Clear();
            GeneratedBook = Book;
            if (!KeepsInMemory)
            {
                Book.Save(Slot.CitiesPath);
                RoadRibbon.Write(Slot);
            }
        }

        // Picks the village sites on dry, gentle ground, as far apart as the settings ask.
        void PlanTownSites(List<Vector2> ListSites, List<float> ListTownRadii)
        {
            float Keep = TownKeep(10, 4) + Settings.WaterClearance;
            int Margin = Math.Max(4, (int)Math.Ceiling(Keep / Slot.Spacing));
            int Span = Global - Margin * 2;
            if (Span < 1)
            {
                Span = 1;
            }

            for (int S = 0; S < Settings.TownCount * 200 && Margin < Global && ListSites.Count < Settings.TownCount; S++)
            {
                int X = Margin + (Hash(S, 3) % Span);
                int Z = Margin + (Hash(S, 9) % Span);
                float Slope = SlopeAt(X, Z);
                if (!ClearOfWater(X, Z, Keep))
                {
                    continue;
                }

                float Elevation = Ocean.Level + (Heights[X, Z] - Ocean.Level) / Slot.ElevationScale;
                if (Elevation < Ocean.Level + 3f || Elevation > 36f || Slope > 0.42f || Moisture[X, Z] > 0.82f)
                {
                    continue;
                }

                Vector2 Site = new Vector2(ToWorld(X), ToWorld(Z));
                int Houses;
                int Works;
                TownSize(GetTownTier(ListSites.Count), out Houses, out Works);
                float Radius = TownKeep(Houses, Works);
                bool Far = true;
                for (int I = 0; I < ListSites.Count; I++)
                {
                    float Separation = Math.Max(Slot.ChunkSize * Settings.TownGapChunks, ListTownRadii[I] + Radius);
                    if (Vector2.DistanceSquared(ListSites[I], Site) < Separation * Separation)
                    {
                        Far = false;
                        break;
                    }
                }

                if (Far)
                {
                    ListSites.Add(Site);
                    ListTownRadii.Add(Radius);
                }
            }
        }

        // The size tier of the village at this index. The order is turned by the seed so the largest village moves between maps.
        int GetTownTier(int Town)
        {
            return Settings.GetTier((Hash(Seed, 23) % Settings.TownCount + Town * 5) % Settings.TownCount);
        }

        // The village with the most work lots holds the market and the Tavern region.
        int GetMarketTown(int TownCount)
        {
            int MarketTown = 0;
            int MostWorkLots = -1;
            for (int S = 0; S < TownCount; S++)
            {
                int Houses;
                int Works;
                TownSize(GetTownTier(S), out Houses, out Works);
                if (Works > MostWorkLots)
                {
                    MostWorkLots = Works;
                    MarketTown = S;
                }
            }
            return MarketTown;
        }

        void BuildStoneGatehouses(TownBook Book, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            for (int T = 0; T < Book.Towns.Count; T++)
            {
                TownRecord Town = Book.Towns[T];
                Vector2 Square = new Vector2(Town.X, Town.Z);
                if (Regions.At(Square) != VillageTheme.Abandoned)
                {
                    continue;
                }

                float Near = Math.Max(7f * Meter, Town.Radius - 5f * Meter);
                float Far = Town.Radius + 9f * Meter;
                PlaceStoneGatehouse(T, Square, Near * Near, Far * Far, Roads, Regions);
            }
        }

        void PlaceStoneGatehouse(int Town, Vector2 Square, float NearSquared, float FarSquared, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            foreach (Vector2[] Road in Roads)
            {
                for (int R = 1; R < Road.Length; R++)
                {
                    Vector2 Center = (Road[R - 1] + Road[R]) * 0.5f;
                    float Distance = Vector2.DistanceSquared(Center, Square);
                    if (Distance < NearSquared || Distance > FarSquared || Regions.At(Center) != VillageTheme.Abandoned)
                    {
                        continue;
                    }

                    Vector2 Run = Road[R] - Road[R - 1];
                    if (Run.LengthSquared() < 1f)
                    {
                        continue;
                    }

                    Vector2 Direction = Vector2.Normalize(Run);
                    if (!HasStraightGateApproach(Road, R, 1, Center, Direction) || !HasStraightGateApproach(Road, R - 1, -1, Center, -Direction))
                    {
                        continue;
                    }

                    Vector2 Inward = Direction;
                    if (Vector2.Dot(Inward, Square - Center) < 0f)
                    {
                        Inward = -Inward;
                    }

                    Vector2 Along = new Vector2(Inward.Y, -Inward.X);
                    float Angle = MathF.Atan2(Along.Y, Along.X);
                    Vector2 Half = StoneGatehouseLayout.LotHalf;
                    LotRect Footprint = new LotRect(Center, Half, Angle);
                    LotRect Apron = new LotRect(Center, new Vector2(Half.X, StoneGatehouseLayout.Approach), Angle);
                    float Level = SampleWorld(Center.X, Center.Y);
                    Vector2 Outside = Center - Inward * StoneGatehouseLayout.Approach;
                    Vector2 Inside = Center + Inward * StoneGatehouseLayout.Approach;
                    if (!LotInRegion(Regions, VillageTheme.Abandoned, Center, Half, Angle) || !LotGroundIsClear(Apron, Level)
                        || Math.Abs(SampleWorld(Outside.X, Outside.Y) - Level) > 0.36f * Meter
                        || Math.Abs(SampleWorld(Inside.X, Inside.Y) - Level) > 0.36f * Meter
                        || !RoadsideSpaceIsClear(Footprint, new LotRect(Center, Half + new Vector2(Meter), Angle), Roads, null, Road))
                    {
                        continue;
                    }

                    StoneGatehouseLayout Gatehouse = new StoneGatehouseLayout();
                    if (!Gatehouse.Build())
                    {
                        return;
                    }

                    FlattenLot(Apron, Level);
                    Structure Owner = StakeRoadsideLandmark(StoneGatehouseLayout.Name, Center, Vector2.Zero, Half, Angle, Outside);
                    Owner.Lot.Town = Town;
                    foreach (BuildingItem Building in Gatehouse.ListBuildings)
                    {
                        PlaceLandmarkPiece(Building, Owner, Along, Inward, Angle, Owner.Lot.Level);
                    }
                    foreach (FurnitureItem Fixture in Gatehouse.ListFurniture)
                    {
                        PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Angle, Owner.Lot.Level);
                    }
                    return;
                }
            }
        }

        static bool HasStraightGateApproach(Vector2[] Road, int Start, int Step, Vector2 Center, Vector2 Direction)
        {
            Vector2 Across = new Vector2(-Direction.Y, Direction.X);
            float Previous = 0f;
            for (int R = Start; R >= 0 && R < Road.Length; R += Step)
            {
                Vector2 Offset = Road[R] - Center;
                float Distance = Vector2.Dot(Offset, Direction);
                if (Distance <= Previous || Math.Abs(Vector2.Dot(Offset, Across)) > 0.25f * PracticeMath.UnitsPerMeter)
                {
                    return false;
                }
                if (Distance >= StoneGatehouseLayout.Approach)
                {
                    return true;
                }
                Previous = Distance;
            }
            return false;
        }

        void BuildGranaries(IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            List<BuildingZone> ListNeighbors = new List<BuildingZone>();
            foreach (Structure TownBuilding in Structures.Structures)
            {
                BuildingZone Lot = TownBuilding.Lot;
                if (Lot != null && Lot.Town >= 0 && TownBuilding.Buildings.Count > 0 && (Lot.Name == "Mill" || Lot.Name == FarmsteadLayout.Name))
                {
                    ListNeighbors.Add(Lot);
                }
            }

            HashSet<int> SetGranaryTowns = new HashSet<int>();
            foreach (BuildingZone Neighbor in ListNeighbors)
            {
                if (!SetGranaryTowns.Contains(Neighbor.Town) && PlaceGranary(Neighbor, Roads, Regions))
                {
                    SetGranaryTowns.Add(Neighbor.Town);
                }
            }
        }

        bool PlaceGranary(BuildingZone Neighbor, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 NeighborOrigin = new Vector2((float)Neighbor.OriginX, (float)Neighbor.OriginY);
            LotRect NeighborLot = Neighbor.Rects[0];
            Vector2 NeighborCenter = NeighborOrigin + NeighborLot.Center;
            if (Regions.At(NeighborCenter) != VillageTheme.Abandoned)
            {
                return false;
            }

            for (int D = 0; D < 4; D++)
            {
                float Angle = NeighborLot.Angle + D * MathHelper.PiOver2;
                Vector2 Along = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
                Vector2 Inward = new Vector2(-Along.Y, Along.X);
                float NeighborDepth = NeighborLot.Half.Y;
                if (D % 2 != 0)
                {
                    NeighborDepth = NeighborLot.Half.X;
                }

                for (int G = 0; G < 2; G++)
                {
                    float Distance = NeighborDepth + GranaryLayout.LotHalf.Y - GranaryLayout.LotCenter.Y + (1.4f + G * 2.4f) * Meter;
                    for (int S = 0; S < 3; S++)
                    {
                        float Offset = 0f;
                        if (S == 1)
                        {
                            Offset = -3.4f * Meter;
                        }
                        else if (S == 2)
                        {
                            Offset = 3.4f * Meter;
                        }

                        Vector2 Site = NeighborCenter + Inward * Distance + Along * Offset;
                        if (PlaceGranaryAt(Neighbor.Town, Site, Along, Inward, Angle, Roads, Regions))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        bool PlaceGranaryAt(int Town, Vector2 Site, Vector2 Along, Vector2 Inward, float Angle, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Offset = Inward * GranaryLayout.LotCenter.Y;
            Vector2 Center = Site + Offset;
            Vector2 Half = GranaryLayout.LotHalf;
            LotRect Footprint = new LotRect(Center, Half, Angle);
            LotRect RoadClearance = new LotRect(Center, Half + new Vector2(Meter), Angle);
            float Level = SampleWorld(Site.X, Site.Y);
            if (!LotInRegion(Regions, VillageTheme.Abandoned, Center, Half, Angle) || !LotGroundIsClear(Footprint, Level)
                || !RoadsideSpaceIsClear(Footprint, RoadClearance, Roads, null))
            {
                return false;
            }

            GranaryLayout Layout = new GranaryLayout();
            if (!Layout.Build())
            {
                return false;
            }

            FlattenLot(Footprint, Level);
            Vector2 Entry = Site + Inward * ((GranaryLayout.Front - 0.65f) * Meter);
            Structure Owner = StakeRoadsideLandmark(GranaryLayout.Name, Site, Offset, Half, Angle, Entry);
            Owner.Lot.Town = Town;

            foreach (BuildingItem Building in Layout.ListBuildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Angle, Level);
            }
            foreach (FurnitureItem Prop in Layout.ListFurniture)
            {
                PlaceLandmarkPiece(Prop, Owner, Along, Inward, Angle, Level);
            }
            return true;
        }

        void BuildRoadsideTavern(IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            TavernLayout Layout = new TavernLayout();
            if (!Layout.Build())
            {
                return;
            }

            foreach (Vector2[] ActiveRoad in Roads)
            {
                for (int P = 1; P < ActiveRoad.Length; P++)
                {
                    Vector2 Start = ActiveRoad[P - 1];
                    Vector2 Run = ActiveRoad[P] - Start;
                    float Length = Run.Length();
                    if (Length < 1f)
                    {
                        continue;
                    }

                    Vector2 Along = Run / Length;
                    int Stops = Math.Max(1, Convert.ToInt32(Math.Ceiling(Length / 64f)));
                    for (int S = 0; S < Stops; S++)
                    {
                        Vector2 Roadside = Start + Run * ((S + 0.5f) / Stops);
                        if (PlaceRoadsideTavern(Layout, Roads, Roadside, Along, false, Regions) || PlaceRoadsideTavern(Layout, Roads, Roadside, -Along, false, Regions))
                        {
                            return;
                        }
                    }
                }
            }

            // Small worlds can lack a town road. Look for a dry lot and enough room for a short paved road.
            int Edge = Convert.ToInt32(Math.Ceiling(256f / Slot.Spacing)) + 1;
            int Span = Global - 2 * Edge;
            if (Span <= 0)
            {
                return;
            }

            for (int S = 0; S < 1600; S++)
            {
                int X = Edge + Hash(S, 41) % Span;
                int Z = Edge + Hash(S, 83) % Span;
                Vector2 Roadside = new Vector2(ToWorld(X), ToWorld(Z));
                if (PlaceRoadsideTavern(Layout, Roads, Roadside, Vector2.UnitX, true, Regions) || PlaceRoadsideTavern(Layout, Roads, Roadside, Vector2.UnitY, true, Regions))
                {
                    return;
                }
            }
        }

        bool PlaceRoadsideTavern(TavernLayout Layout, IReadOnlyList<Vector2[]> Roads, Vector2 Roadside, Vector2 Along, bool NewRoad, VillageRegions Regions)
        {
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 Center = Roadside + Inward * TavernLayout.RoadSetback;
            if (Regions.At(Center) != VillageTheme.Tavern)
            {
                return false;
            }

            float Angle = MathF.Atan2(Along.Y, Along.X);
            float BuildingRadius = new Vector2(TavernLayout.HalfWidth, TavernLayout.HalfDepth).Length();
            float LevelRadius = Math.Max(BuildingRadius, TavernLayout.RoadSetback) + Slot.Spacing;
            float PadRadius = LevelRadius + Slot.Spacing * 2f;
            if (Center.X - PadRadius < ToWorld(0) || Center.X + PadRadius > ToWorld(Global - 1)
                || Center.Y - PadRadius < ToWorld(0) || Center.Y + PadRadius > ToWorld(Global - 1))
            {
                return false;
            }

            int X = FromWorld(Center.X);
            int Z = FromWorld(Center.Y);
            float Base = SampleWorld(Center.X, Center.Y);
            float RoadHeight = SampleWorld(Roadside.X, Roadside.Y);
            if (Base < Ocean.Level + 3f || SlopeAt(X, Z) > 0.4f || Math.Abs(Base - RoadHeight) > 18f || !ClearOfWater(X, Z, LevelRadius))
            {
                return false;
            }

            Vector2 HalfLot = new Vector2(TavernLayout.HalfWidth + 12f, (TavernLayout.HalfDepth + TavernLayout.RoadSetback) * 0.5f);
            Vector2 LotOffset = Inward * (TavernLayout.HalfDepth - HalfLot.Y);
            LotRect Footprint = new LotRect(Center + LotOffset, HalfLot, Angle);
            if (!TavernSpaceIsClear(Footprint, Roads, Center, Roadside, NewRoad))
            {
                return false;
            }

            if (NewRoad)
            {
                Vector2 Start = Roadside - Along * TavernRoadHalfLength;
                Vector2 End = Roadside + Along * TavernRoadHalfLength;
                if (!RoadGroundIsDry(Start, End, RoadTile.PavedWidth * 0.5f + 1f))
                {
                    return false;
                }
                for (int P = 0; P <= 10; P++)
                {
                    Vector2 Point = Vector2.Lerp(Start, End, P * 0.1f);
                    if (SampleWorld(Point.X, Point.Y) < Ocean.Level + 2f || !ClearOfWater(FromWorld(Point.X), FromWorld(Point.Y), Slot.Spacing + 20f))
                    {
                        return false;
                    }

                    foreach (BuildingZone ExistingLot in Lots.Lots)
                    {
                        if (ExistingLot.ContainsWorld(Point.X, Point.Y))
                        {
                            return false;
                        }
                    }
                }
            }

            FlattenPad(Center.X, Center.Y, LevelRadius, PadRadius);
            if (NewRoad)
            {
                LaySpan(Roadside - Along * TavernRoadHalfLength, Roadside + Along * TavernRoadHalfLength, VillageTheme.Tavern);
            }


            Vector2 Entry = Center - Inward * (TavernLayout.HalfDepth + 22f);
            Structure Owner = StakeRoadsideLandmark(TavernLife.LotName, Center, LotOffset, HalfLot, Angle, Entry);
            float Ground = Owner.Lot.Level;
            foreach (BuildingItem TavernBuilding in Layout.Buildings)
            {
                PlaceLandmarkPiece(TavernBuilding, Owner, Along, Inward, Angle, Ground);
            }

            foreach (FurnitureItem TavernFurniture in Layout.Furniture)
            {
                PlaceLandmarkPiece(TavernFurniture, Owner, Along, Inward, Angle, Ground);
            }

            return true;
        }

        bool TavernSpaceIsClear(LotRect Footprint, IReadOnlyList<Vector2[]> Roads, Vector2 Center, Vector2 Roadside, bool NewRoad)
        {
            LotRect BuildingAndVerge = new LotRect(Center, new Vector2(TavernLayout.HalfWidth + 22f, TavernLayout.HalfDepth + 24f), Footprint.Angle);
            LotRect? PavedStrip = null;
            if (NewRoad)
            {
                PavedStrip = new LotRect(Roadside, new Vector2(TavernRoadHalfLength + 20f, 30f), Footprint.Angle);
            }

            return RoadsideSpaceIsClear(Footprint, BuildingAndVerge, Roads, PavedStrip);
        }

        bool RoadsideSpaceIsClear(LotRect Footprint, LotRect Verge, IReadOnlyList<Vector2[]> Roads, LotRect? NewRoadStrip, Vector2[] RoadThroughLot = null)
        {
            BoxVolume Clearance = FootprintVolume(Verge);
            foreach (RoadCrossing Crossing in ListBuiltCrossings)
            {
                if (Clearance.FootprintOverlaps(Crossing.Footprint))
                {
                    return false;
                }
            }
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            Footprint.Bounds(out MinX, out MinY, out MaxX, out MaxY);
            if (!LotSpaceIsClear(Footprint))
            {
                return false;
            }

            foreach (Vector2[] ActiveRoad in Roads)
            {
                if (ActiveRoad == RoadThroughLot)
                {
                    continue;
                }

                for (int P = 1; P < ActiveRoad.Length; P++)
                {
                    Vector2 Start = ActiveRoad[P - 1];
                    Vector2 End = ActiveRoad[P];
                    if (Math.Max(Start.X, End.X) < MinX - 190f || Math.Min(Start.X, End.X) > MaxX + 190f
                        || Math.Max(Start.Y, End.Y) < MinY - 190f || Math.Min(Start.Y, End.Y) > MaxY + 190f)
                    {
                        continue;
                    }

                    int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(Start, End) / 16f)));
                    for (int S = 0; S <= Steps; S++)
                    {
                        Vector2 Point = Vector2.Lerp(Start, End, S / (float)Steps);
                        if (Verge.Contains(Point.X, Point.Y) || (NewRoadStrip.HasValue && NewRoadStrip.Value.Contains(Point.X, Point.Y)))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        bool LotSpaceIsClear(LotRect Footprint)
        {
            Footprint.Bounds(out float MinX, out float MinY, out float MaxX, out float MaxY);
            foreach (BuildingZone ExistingLot in Lots.Lots)
            {
                double Left;
                double Top;
                double Right;
                double Bottom;
                if (ExistingLot.Bounds(out Left, out Top, out Right, out Bottom) && MinX < Right && Left < MaxX && MinY < Bottom && Top < MaxY)
                {
                    return false;
                }
            }

            return true;
        }

        void BuildRoadsideChurch(IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            ChurchLayout Layout = new ChurchLayout();
            if (!Layout.Build())
            {
                return;
            }

            foreach (Vector2[] Road in Roads)
            {
                for (int P = 1; P < Road.Length; P++)
                {
                    Vector2 Start = Road[P - 1];
                    Vector2 Run = Road[P] - Start;
                    float Length = Run.Length();
                    if (Length < 1f)
                    {
                        continue;
                    }

                    Vector2 Along = Run / Length;
                    int Stops = Math.Max(1, (int)Math.Ceiling(Length / 64f));
                    for (int S = 0; S < Stops; S++)
                    {
                        Vector2 Roadside = Start + Run * ((S + 0.5f) / Stops);
                        if (PlaceRoadsideChurch(Layout, Roads, Roadside, Along, Regions) || PlaceRoadsideChurch(Layout, Roads, Roadside, -Along, Regions))
                        {
                            return;
                        }
                    }
                }
            }
        }

        bool PlaceRoadsideChurch(ChurchLayout Layout, IReadOnlyList<Vector2[]> Roads, Vector2 Roadside, Vector2 Along, VillageRegions Regions)
        {
            float Meter = ChurchLayout.Meter;
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 Origin = Roadside + Inward * (ChurchLayout.RoadSetback * Meter);
            if (Regions.At(Origin) != VillageTheme.Abandoned)
            {
                return false;
            }

            Vector2 LotOffset = Along * (4f * Meter) - Inward * (1f * Meter);
            Vector2 LotCenter = Origin + LotOffset;
            Vector2 LotHalf = new Vector2(14f * Meter, 11.7f * Meter);
            float Angle = MathF.Atan2(Along.Y, Along.X);
            LotRect Footprint = new LotRect(LotCenter, LotHalf, Angle);
            float RoadHeight = SampleWorld(Roadside.X, Roadside.Y);
            if (UnderWater(Roadside) || !LotGroundIsClear(Footprint, RoadHeight))
            {
                return false;
            }

            LotRect Verge = new LotRect(LotCenter, LotHalf + new Vector2(8f), Angle);
            if (!RoadsideSpaceIsClear(Footprint, Verge, Roads, null))
            {
                return false;
            }

            FlattenLot(Footprint, RoadHeight);
            Vector2 Entry = Origin - Inward * ((ChurchLayout.HalfDepth + 1f) * Meter);
            Structure Owner = StakeRoadsideLandmark(ChurchLayout.LotName, Origin, LotOffset, LotHalf, Angle, Entry);
            foreach (BuildingItem ChurchBuilding in Layout.Buildings)
            {
                PlaceLandmarkPiece(ChurchBuilding, Owner, Along, Inward, Angle, Owner.Lot.Level);
            }

            foreach (FurnitureItem ChurchFurniture in Layout.Furniture)
            {
                PlaceLandmarkPiece(ChurchFurniture, Owner, Along, Inward, Angle, Owner.Lot.Level);
            }

            return true;
        }

        void BuildDemonicChapel(IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            if (Hash(Seed, 413) % 3 != 0)
            {
                return;
            }

            DemonicChapelLayout Chapel = new DemonicChapelLayout();
            if (!Chapel.Build())
            {
                return;
            }

            foreach (Vector2[] Road in Roads)
            {
                for (int P = 1; P < Road.Length; P++)
                {
                    Vector2 Run = Road[P] - Road[P - 1];
                    float Length = Run.Length();
                    if (Length < 1f)
                    {
                        continue;
                    }

                    Vector2 Along = Run / Length;
                    int Stops = Math.Max(1, Convert.ToInt32(Math.Ceiling(Length / 64f)));
                    for (int S = 0; S < Stops; S++)
                    {
                        Vector2 Roadside = Road[P - 1] + Run * ((S + 0.5f) / Stops);
                        if (PlaceDemonicChapel(Chapel, Roads, Roadside, Along, Regions) || PlaceDemonicChapel(Chapel, Roads, Roadside, -Along, Regions))
                        {
                            return;
                        }
                    }
                }
            }
        }

        bool PlaceDemonicChapel(DemonicChapelLayout Chapel, IReadOnlyList<Vector2[]> Roads, Vector2 Roadside, Vector2 Along, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            if (Regions.At(Roadside) != VillageTheme.Demonic || UnderWater(Roadside))
            {
                return false;
            }

            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 Origin = Roadside + Inward * (DemonicChapelLayout.RoadSetback * Meter);
            Vector2 Offset = Inward * (DemonicChapelLayout.LotCenterZ * Meter);
            float Face = MathF.Atan2(Along.Y, Along.X);
            Vector2 Half = DemonicChapelLayout.LotHalf;
            LotRect Footprint = new LotRect(Origin + Offset, Half, Face);
            Vector2 Entry = Origin + Inward * ((DemonicChapelLayout.EntranceZ - 0.48f) * Meter);
            Vector2 Start = Roadside + Inward * (0.65f * Meter);
            Vector2 PathEnd = Origin + Inward * (DemonicChapelLayout.EntranceZ * Meter);
            Vector2 PathHalf = new Vector2(1.25f * Meter, Vector2.Distance(Start, PathEnd) * 0.5f);
            LotRect Approach = new LotRect((Start + PathEnd) * 0.5f, PathHalf, Face);
            if (!LotInRegion(Regions, VillageTheme.Demonic, Footprint.Center, Half, Face)
                || !LotInRegion(Regions, VillageTheme.Demonic, Approach.Center, Approach.Half, Face))
            {
                return false;
            }

            float Level = SampleWorld(Roadside.X, Roadside.Y);
            LotRect Verge = new LotRect(Footprint.Center, Footprint.Half + new Vector2(0.7f * Meter), Face);
            if (!LotGroundIsClear(Footprint, Level) || !LotGroundIsClear(Approach, Level)
                || !RoadsideSpaceIsClear(Footprint, Verge, Roads, null) || !LotSpaceIsClear(Approach))
            {
                return false;
            }

            FlattenLot(Footprint, Level);
            FlattenLot(Approach, Level);
            // Stop the stone path before the last board at the threshold.
            Vector2 PathFinish = PathEnd - Inward * (0.17f * Meter);
            Vector2 Middle = (Start + PathFinish) * 0.5f;
            PlaceRoadTile(Start, Middle, false, VillageTheme.Demonic);
            PlaceRoadTile(Middle, PathFinish, false, VillageTheme.Demonic);

            Structure Owner = StakeRoadsideLandmark(DemonicChapelLayout.Name, Origin, Offset, Half, Face, Entry);
            Owner.Lot.Level = Level;
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Level);
            Owner.Lot.Rects.Add(new LotRect(Approach.Center - Origin, Approach.Half, Face));
            foreach (BuildingItem Building in Chapel.ListBuildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Level);
            }
            foreach (FurnitureItem Fixture in Chapel.ListFurniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Level);
            }
            return true;
        }

        void BuildBrewhouse(IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            List<Structure> ListInns = new List<Structure>();
            Structure Tavern = null;
            foreach (Structure Landmark in Structures.Structures)
            {
                if (Landmark.Lot == null || Landmark.Buildings.Count == 0)
                {
                    continue;
                }

                if (Landmark.Lot.Name == InnLayout.WorkName)
                {
                    ListInns.Add(Landmark);
                }
                else if (Landmark.Lot.Name == TavernLife.LotName)
                {
                    Tavern = Landmark;
                }
            }

            if (Tavern != null)
            {
                ListInns.Add(Tavern);
            }
            if (ListInns.Count == 0)
            {
                return;
            }

            BrewhouseLayout Brewhouse = new BrewhouseLayout();
            if (!Brewhouse.Build())
            {
                return;
            }

            foreach (Structure Inn in ListInns)
            {
                if (PlaceBrewhouseByInn(Brewhouse, Inn, Roads, Regions))
                {
                    return;
                }
            }
        }

        bool PlaceBrewhouseByInn(BrewhouseLayout Brewhouse, Structure Inn, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Reach = 26f * PracticeMath.UnitsPerMeter;
            foreach (Vector2[] Road in Roads)
            {
                for (int P = 1; P < Road.Length; P++)
                {
                    Vector2 Start = Road[P - 1];
                    Vector2 End = Road[P];
                    if (Inn.Origin.X < Math.Min(Start.X, End.X) - Reach || Inn.Origin.X > Math.Max(Start.X, End.X) + Reach
                        || Inn.Origin.Y < Math.Min(Start.Y, End.Y) - Reach || Inn.Origin.Y > Math.Max(Start.Y, End.Y) + Reach)
                    {
                        continue;
                    }

                    Vector2 Run = End - Start;
                    float Length = Run.Length();
                    if (Length < 1f)
                    {
                        continue;
                    }

                    Vector2 Along = Run / Length;
                    int Stops = Math.Max(1, Convert.ToInt32(Math.Ceiling(Length / 48f)));
                    for (int S = 0; S < Stops; S++)
                    {
                        Vector2 Roadside = Start + Run * ((S + 0.5f) / Stops);
                        if (Regions.At(Roadside) != VillageTheme.Tavern || UnderWater(Roadside))
                        {
                            continue;
                        }
                        if (PlaceBrewhouseAt(Brewhouse, Inn, Roads, Regions, Roadside, Along, Reach)
                            || PlaceBrewhouseAt(Brewhouse, Inn, Roads, Regions, Roadside, -Along, Reach))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        bool PlaceBrewhouseAt(BrewhouseLayout Brewhouse, Structure Inn, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions,
            Vector2 Roadside, Vector2 Along, float InnReach)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 Site = Roadside + Inward * (5.3f * Meter);
            if (Vector2.DistanceSquared(Site, Inn.Origin) > InnReach * InnReach)
            {
                return false;
            }

            float Face = MathF.Atan2(Along.Y, Along.X);
            Vector2 Half = BrewhouseLayout.LotHalf;
            LotRect Footprint = new LotRect(Site, Half, Face);
            Vector2 PathStart = Roadside + Inward * (0.76f * Meter);
            Vector2 Doorway = Site + Inward * (BrewhouseLayout.Front * Meter);
            Vector2 PathHalf = new Vector2(1.25f * Meter, Vector2.Distance(PathStart, Doorway) * 0.5f);
            LotRect Approach = new LotRect((PathStart + Doorway) * 0.5f, PathHalf, Face);
            if (!LotInRegion(Regions, VillageTheme.Tavern, Site, Half, Face)
                || !LotInRegion(Regions, VillageTheme.Tavern, Approach.Center, Approach.Half, Face))
            {
                return false;
            }

            float Level = SampleWorld(Roadside.X, Roadside.Y);
            LotRect Verge = new LotRect(Site, Half + new Vector2(0.8f * Meter), Face);
            if (!LotGroundIsClear(Footprint, Level) || !LotGroundIsClear(Approach, Level)
                || !RoadsideSpaceIsClear(Footprint, Verge, Roads, null) || !LotSpaceIsClear(Approach))
            {
                return false;
            }

            FlattenLot(Footprint, Level);
            FlattenLot(Approach, Level);
            PlaceRoadTile(PathStart, Doorway - Inward * (0.08f * Meter), true, VillageTheme.Tavern);

            Vector2 Entry = Doorway - Inward * (0.42f * Meter);
            Structure Owner = StakeRoadsideLandmark(BrewhouseLayout.Name, Site, Vector2.Zero, Half, Face, Entry);
            Owner.Lot.Town = Inn.Lot.Town;
            Owner.Lot.Level = Level;
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Level);
            Owner.Lot.Rects.Add(new LotRect(Approach.Center - Site, Approach.Half, Face));
            foreach (BuildingItem Building in Brewhouse.Room.Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Level);
            }
            foreach (FurnitureItem Fixture in Brewhouse.Room.Furniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Level);
            }
            return true;
        }

        void BuildWashhouses(List<Vector2> ListTowns, Vector2[] ArrayWells, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            for (int T = 0; T < ListTowns.Count; T++)
            {
                Vector2 Well = ArrayWells[T];
                if (Regions.At(ListTowns[T]) != VillageTheme.Abandoned || Regions.At(Well) != VillageTheme.Abandoned || UnderWater(Well))
                {
                    continue;
                }

                WashhouseLayout Washhouse = new WashhouseLayout();
                if (!Washhouse.Build())
                {
                    return;
                }
                PlaceWashhouseNearWell(Washhouse, T, Well, Roads, Regions);
            }
        }

        void PlaceWashhouseNearWell(WashhouseLayout Washhouse, int Town, Vector2 Well, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            float Level = SampleWorld(Well.X, Well.Y);
            for (float Distance = 5.5f; Distance <= 16f; Distance += 1.05f)
            {
                for (int D = -16; D < 16; D++)
                {
                    float Turn = D * MathHelper.Pi / 16f;
                    Vector2 Inward = new Vector2(MathF.Sin(Turn), MathF.Cos(Turn));
                    if (PlaceWashhouseAt(Washhouse, Town, Well, Inward, Distance * Meter, Level, Roads, Regions))
                    {
                        return;
                    }
                }
            }
        }

        bool PlaceWashhouseAt(WashhouseLayout Washhouse, int Town, Vector2 Well, Vector2 Inward, float Distance,
            float Level, IReadOnlyList<Vector2[]> Roads, VillageRegions Regions)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Along = new Vector2(Inward.Y, -Inward.X);
            float Angle = MathF.Atan2(Along.Y, Along.X);
            Vector2 SideOffset = Along * (WashhouseLayout.AisleX * Meter);
            Vector2 Site = Well + Inward * Distance;
            Vector2 PathStart = Well + Inward * (1.88f * Meter) + SideOffset;
            Vector2 Threshold = Site + Inward * (WashhouseLayout.Front * Meter) + SideOffset;
            Vector2 PathEnd = Threshold + Inward * (0.33f * Meter);
            LotRect Footprint = new LotRect(Site, WashhouseLayout.LotHalf, Angle);
            Vector2 PathHalf = new Vector2(0.93f * Meter, Vector2.Distance(PathStart, PathEnd) * 0.5f);
            LotRect Approach = new LotRect((PathStart + PathEnd) * 0.5f, PathHalf, Angle);
            if (!LotInRegion(Regions, VillageTheme.Abandoned, Site, Footprint.Half, Angle)
                || !LotInRegion(Regions, VillageTheme.Abandoned, Approach.Center, Approach.Half, Angle))
            {
                return false;
            }

            LotRect Verge = new LotRect(Site, Footprint.Half + new Vector2(0.75f * Meter), Angle);
            if (!RoadsideSpaceIsClear(Footprint, Verge, Roads, null)
                || !SiteClearsExistingPieces(Footprint, Approach, Level) || !LotGroundIsClear(Footprint, Level) || !LotGroundIsClear(Approach, Level))
            {
                return false;
            }

            FlattenLot(Footprint, Level);
            FlattenLot(Approach, Level);
            Vector2 WalkEnd = Site + SideOffset - Inward * ((WashhouseLayout.Front + 0.12f) * Meter);
            for (Vector2 Start = PathStart; Vector2.Dot(WalkEnd - Start, Inward) > 0.5f;)
            {
                Vector2 End = Start + Inward * Math.Min(2f * Meter, Vector2.Dot(WalkEnd - Start, Inward));
                PlaceRoadTile(Start, End, false, VillageTheme.Abandoned);
                Start = End;
            }

            Vector2 Entry = Threshold - Inward * (0.30f * Meter);
            Structure Owner = StakeRoadsideLandmark(WashhouseLayout.Name, Site, Vector2.Zero, Footprint.Half, Angle, Entry);
            Owner.Lot.Town = Town;
            Owner.Lot.Level = Level;
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Level);
            foreach (BuildingItem Building in Washhouse.Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Angle, Level);
            }
            foreach (FurnitureItem Fixture in Washhouse.Furniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Angle, Level);
            }
            return true;
        }

        bool SiteClearsExistingPieces(LotRect Footprint, LotRect Approach, float Level, FurnitureItem EntranceDoor = null)
        {
            const float Margin = 3.5f * PracticeMath.UnitsPerMeter;
            Footprint.Bounds(out float Left, out float Top, out float Right, out float Bottom);
            Approach.Bounds(out float PathLeft, out float PathTop, out float PathRight, out float PathBottom);
            BoxVolume BuildingSpace = FootprintVolume(Footprint);
            BoxVolume WalkingSpace = FootprintVolume(Approach);
            List<Structure> ListNearby = new List<Structure>();
            Structures.Overlapping(PathLeft, PathTop, PathRight, PathBottom, ListNearby);
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            foreach (Structure Nearby in ListNearby)
            {
                StructureWorld.Solids(Nearby.Furniture, Nearby.Buildings, Nearby.Origin, ListSolids, EntranceDoor);
            }
            foreach (BoxVolume Solid in ListSolids)
            {
                if (Solid.Position.Z < Level + PhysicsManager.CharacterLength && Solid.Position.Z + Solid.Height > Level && WalkingSpace.FootprintOverlaps(Solid))
                {
                    return false;
                }
            }

            int StartX = ChunkOf(Math.Min(Left, PathLeft) - Margin);
            int EndX = ChunkOf(Math.Max(Right, PathRight) + Margin);
            int StartZ = ChunkOf(Math.Min(Top, PathTop) - Margin);
            int EndZ = ChunkOf(Math.Max(Bottom, PathBottom) + Margin);
            for (int Z = StartZ; Z <= EndZ; Z++)
            {
                for (int X = StartX; X <= EndX; X++)
                {
                    if (!Holds(X, Z))
                    {
                        continue;
                    }

                    foreach (BuildingItem Prop in ChunkBuildings[Pack(X, Z)])
                    {
                        if (RoadTile.IsTile(Prop))
                        {
                            continue;
                        }

                        BoxVolume WorldProp = Prop.Body;
                        WorldProp.Position += new Vector3(X * Slot.ChunkSize, Z * Slot.ChunkSize, 0f);
                        if (BuildingSpace.FootprintOverlaps(WorldProp) || WalkingSpace.FootprintOverlaps(WorldProp))
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        static BoxVolume FootprintVolume(LotRect Lot)
        {
            BoxVolume Volume = new BoxVolume();
            Volume.Position = new Vector3(Lot.Center, 0f);
            Volume.Angle = Lot.Angle;
            Volume.Width = Lot.Half.X * 2f;
            Volume.Length = Lot.Half.Y * 2f;
            return Volume;
        }

        bool LotGroundIsClear(LotRect Footprint, float? GradeHeight)
        {
            if (GradeHeight.HasValue && GradeHeight.Value <= Ocean.Level)
            {
                return false;
            }
            float MinX;
            float MinZ;
            float MaxX;
            float MaxZ;
            Footprint.Bounds(out MinX, out MinZ, out MaxX, out MaxZ);
            float Margin = Math.Min(Slot.Spacing, PracticeMath.UnitsPerMeter);
            if (MinZ - Margin < ToWorld(0)
                || MinX - Margin < ToWorld(0) || MaxX + Margin > ToWorld(Global - 1)
                || MaxZ + Margin > ToWorld(Global - 1))
            {
                return false;
            }

            int StartX = FromWorld(MinX - Margin);
            int StartZ = FromWorld(MinZ - Margin);
            int EndX = FromWorld(MaxX + Margin);
            int EndZ = FromWorld(MaxZ + Margin);
            for (int Z = StartZ; Z <= EndZ; Z++)
            {
                for (int X = StartX; X <= EndX; X++)
                {
                    if (Footprint.SignedDistance(ToWorld(X), ToWorld(Z)) > Margin)
                    {
                        continue;
                    }

                    if (Heights[X, Z] <= Ocean.Level || HoldsBank(X, Z) || (GradeHeight.HasValue && Math.Abs(Heights[X, Z] - GradeHeight.Value) > PracticeMath.UnitsPerMeter * 1.5f))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        Structure StakeRoadsideLandmark(string Name, Vector2 Origin, Vector2 LotOffset, Vector2 HalfLot, float Angle, Vector2 Entry)
        {
            BuildingZone Lot = new BuildingZone();
            Lot.Name = Name;
            Lot.Public = true;
            Lot.Graded = true;
            Lot.OriginX = Origin.X;
            Lot.OriginY = Origin.Y;
            Lot.Level = SampleWorld(Origin.X, Origin.Y);
            Lot.Rects.Add(new LotRect(LotOffset, HalfLot, Angle));
            Lot.SetDoor(Entry.X, Entry.Y, Lot.Level);
            Lots.Add(Lot, null);

            int ChunkX = ChunkOf(Origin.X);
            int ChunkZ = ChunkOf(Origin.Y);
            MapInfo Home = new MapInfo(new MapContainer(ChunkX + "_" + ChunkZ, null), null, null);
            Home.ChunkX = ChunkX;
            Home.ChunkZ = ChunkZ;
            ChunkFile.Place(Slot, Home);
            return Structures.Create(Lot, Home);
        }

        void PlaceLandmarkPiece(PlacedPiece Piece, Structure Owner, Vector2 Along, Vector2 Inward, float Angle, float Ground)
        {
            Vector2 At = Along * Piece.Position.X + Inward * Piece.Position.Y;
            Piece.Position = new Vector3(At, Piece.Position.Z + Ground);
            Piece.Angle += Angle;
            Structures.Add(Owner, Piece);
        }

        public static void TownSize(int Tier, out int Houses, out int Works)
        {
            switch (Tier)
            {
                case 0:
                    Houses = 2;
                    Works = 0;
                    break;

                case 1:
                    Houses = 3;
                    Works = 0;
                    break;

                case 2:
                    Houses = 3;
                    Works = 1;
                    break;

                case 3:
                    Houses = 4;
                    Works = 1;
                    break;

                case 4:
                    Houses = 5;
                    Works = 1;
                    break;

                case 5:
                    Houses = 6;
                    Works = 1;
                    break;

                case 6:
                    Houses = 6;
                    Works = 2;
                    break;

                case 7:
                    Houses = 7;
                    Works = 2;
                    break;

                case 8:
                    Houses = 8;
                    Works = 2;
                    break;

                case 9:
                    Houses = 8;
                    Works = 3;
                    break;

                case 10:
                    Houses = 10;
                    Works = 3;
                    break;

                default:
                    Houses = 10;
                    Works = 4;
                    break;
            }
        }

        float StampCity(TownBook Book, int Index, Vector2 Site, int Houses, int Works, float Heading, List<float> Mouths, VillageRegions Regions, List<Vector2> ListEntrances, out Vector2 Well)
        {
            VillageTheme Theme = Regions.At(Site);
            Vector2 Along = new Vector2((float)Math.Sin(Heading), (float)-Math.Cos(Heading));
            Vector2 Side = new Vector2(Along.Y, -Along.X);
            bool Street = Houses >= 5;
            // Tavern villages keep the authored order. The others turn it so neighboring villages differ.
            int WorkShift = 0;
            if (Theme != VillageTheme.Tavern)
            {
                WorkShift = Hash(Seed, Index + 8);
            }
            string[] ArrayWorkNames = Settings.GetWorkTypes(Theme, Street, WorkShift);
            Works = Math.Min(Works, ArrayWorkNames.Length);
            WorkShift = 0;
            List<Vector2> ListSpots = new List<Vector2>();
            List<float> ListFaces = new List<float>();
            List<string> ListWorks = new List<string>();
            if (Street)
            {
                LayStreet(Site, Along, Side, Houses, Works, WorkShift, ArrayWorkNames, ListSpots, ListFaces, ListWorks);
            }
            else
            {
                LayRing(Site, Index, Houses, Works, WorkShift, ArrayWorkNames, Mouths, ListSpots, ListFaces, ListWorks);
            }

            if (Theme == VillageTheme.Abandoned)
            {
                KeepMarketInRegion(Regions, Site, Side, Street, Houses, ListSpots, ListFaces, ListWorks);
            }

            ApothecaryLayout Apothecary = null;
            int ApothecarySlot = ListWorks.IndexOf(ApothecaryLayout.WorkName);
            if (ApothecarySlot >= 0)
            {
                ApothecaryLayout Layout = new ApothecaryLayout();
                Vector2 SiteHalf = ApothecaryLayout.PadHalf * PracticeMath.UnitsPerMeter;
                if (LotInRegion(Regions, Theme, ListSpots[ApothecarySlot], SiteHalf, ListFaces[ApothecarySlot]) && Layout.Build())
                {
                    Apothecary = Layout;
                }
                else
                {
                    ListSpots.RemoveAt(ApothecarySlot);
                    ListFaces.RemoveAt(ApothecarySlot);
                    ListWorks.RemoveAt(ApothecarySlot);
                }
            }

            PotterShopLayout Potter = null;
            int PotterSlot = ListWorks.IndexOf(PotterShopLayout.WorkName);
            if (PotterSlot >= 0)
            {
                const float ShopMeter = PracticeMath.UnitsPerMeter;
                Vector2 ShopSite = ListSpots[PotterSlot];
                float ShopFace = ListFaces[PotterSlot];
                Vector2 ShopInward = new Vector2(-MathF.Sin(ShopFace), MathF.Cos(ShopFace));
                Vector2 ShopHalf = PotterShopLayout.PadHalf * ShopMeter;
                PotterShopLayout Layout = new PotterShopLayout();
                if (Regions.At(ShopSite - ShopInward * StreetGap) == Theme && LotInRegion(Regions, Theme, ShopSite, ShopHalf, ShopFace) && Layout.Build())
                {
                    Potter = Layout;
                }
                else
                {
                    ListSpots.RemoveAt(PotterSlot);
                    ListFaces.RemoveAt(PotterSlot);
                    ListWorks.RemoveAt(PotterSlot);
                }
            }

            VillageHallLayout Hall = null;
            int HallSlot = -1;
            if (Theme == VillageTheme.Demonic && Houses >= VillageHallLayout.MinimumHomes)
            {
                VillageHallLayout Layout = new VillageHallLayout();
                if (Layout.Build())
                {
                    HallSlot = ReserveVillageHall(Site, Side, Heading, Houses, Mouths, Regions, ListSpots, ListFaces);
                    if (HallSlot >= 0)
                    {
                        Hall = Layout;
                    }
                }
            }

            FarmsteadLayout Farmstead = null;
            int FarmsteadIndex = -1;
            Vector2 FarmsteadLocation = Vector2.Zero;
            for (int W = Houses; W < ListSpots.Count; W++)
            {
                if (ListWorks[W] != FarmsteadLayout.WorkName)
                {
                    continue;
                }

                Vector2 FarmSite = FarmsteadSite(Site, ListSpots[W], ListFaces[W], Street);
                if (FarmsteadFits(FarmSite, ListFaces, ListSpots, W, Houses))
                {
                    FarmsteadLayout Layout = new FarmsteadLayout();
                    if (Layout.Build())
                    {
                        Farmstead = Layout;
                        FarmsteadIndex = W;
                        FarmsteadLocation = FarmSite;
                    }
                }

                break;
            }

            float Furthest = 80f;
            for (int S = 0; S < ListSpots.Count; S++)
            {
                Furthest = Math.Max(Furthest, Vector2.Distance(Site, ListSpots[S]));
            }

            Furthest += 70f;
            PaintDisc(Site, Furthest * 0.5f, new Color(86, 78, 64));
            FlattenPad(Site.X, Site.Y, Furthest * 0.82f, Furthest + 36f);
            int Town = Book.AddTown(TownBook.TownName(Book.Towns.Count), Site.X, Site.Y, SampleWorld(Site.X, Site.Y), ChunkOf(Site.X), ChunkOf(Site.Y));
            Book.Towns[Town].Radius = Furthest + 36f;
            if (Farmstead != null)
            {
                float FarmsteadReach = Vector2.Distance(Site, FarmsteadLocation) + FarmsteadLayout.SiteRadius;
                Book.Towns[Town].Radius = Math.Max(Book.Towns[Town].Radius, FarmsteadReach);
            }
            for (int S = 0; S < ListSpots.Count; S++)
            {
                if (S == HallSlot)
                {
                    continue;
                }

                if (S == FarmsteadIndex)
                {
                    PlaceFarmstead(Farmstead, Town, FarmsteadLocation, ListFaces[S]);
                    continue;
                }

                string Work = ListWorks[S];
                Structure Owner = StakeLot(Town, ListSpots[S], ListFaces[S], Work);
                if (Owner == null)
                {
                    continue;
                }
                switch (Work)
                {
                    case ApothecaryLayout.WorkName:
                        PlaceSmallPublicBuilding(Owner, ListFaces[S], ApothecaryLayout.PadHalf, ApothecaryLayout.Front, Apothecary.Shop.Buildings, Apothecary.Shop.Furniture);
                        break;

                    case BakeryLayout.WorkName:
                        PlaceBakery(Owner, ListFaces[S]);
                        break;

                    case CoveredMarketLayout.WorkName:
                        PlaceCoveredMarket(Owner, ListFaces[S]);
                        break;

                    case InnLayout.WorkName:
                        PlaceInn(Owner, ListFaces[S]);
                        break;

                    case PotterShopLayout.WorkName:
                        PlacePotterShop(Owner, ListFaces[S], Potter);
                        break;

                    case SmithyLayout.WorkName:
                        PlaceSmithy(Owner, ListFaces[S]);
                        break;

                    case "Mill":
                        PlaceWindmill(Owner, ListFaces[S]);
                        break;

                    case FarmsteadLayout.WorkName:
                        PlaceStable(Owner, ListFaces[S]);
                        break;

                    case SawmillLayout.WorkName:
                        PlaceSawmill(Owner, ListFaces[S]);
                        break;

                    case BellTowerLayout.WorkName:
                        PlaceBellTower(Owner, ListFaces[S]);
                        break;

                    default:
                        // Wide roofs need a narrower neighbor along a row. Small rings take one wide home.
                        bool RoomForWideHouse = (Street && (S + Index) % 2 == 0) || (!Street && S == Index % Houses);
                        if (Theme == VillageTheme.Abandoned && RoomForWideHouse)
                        {
                            RoomForWideHouse = BroadFrontFits(Owner.Lot.Rects[0], ListSpots, S);
                        }
                        PlaceHouse(ListSpots[S], ListFaces[S], Owner, Hash(Seed, Index * 13 + S), RoomForWideHouse, Theme);
                        break;
                }
            }

            if (Hall != null)
            {
                PlaceVillageHall(Hall, Town, ListSpots[HallSlot], ListFaces[HallSlot]);
            }

            Vector2 SquareSide = Side;
            if (HallSlot >= 0 && Vector2.Dot(ListSpots[HallSlot] - Site, Side) > 0f)
            {
                SquareSide = -Side;
            }

            if (Street)
            {
                Well = Site + SquareSide * 48f;
            }
            else
            {
                Well = Site;
            }
            float Meter = PracticeMath.UnitsPerMeter;
            PlaceSquareProp(Well, VillageProps.Well(Theme), Heading);
            PlaceSquareProp(Well + SquareSide * (2.2f * Meter), VillageProps.Barrel(Theme), Heading, 0.84f);
            if (Houses >= 3)
            {
                Vector2 Bench = Well + Along * (3.2f * Meter);
                PlaceSquareProp(Bench, VillageProps.Bench(Theme), Heading);
                PlaceSquareProp(Bench + SquareSide * Meter, VillageProps.Lamp(Theme), Heading);
            }

            if (Houses >= 5)
            {
                Vector2 Stall = Well - Along * (4.5f * Meter);
                PlaceSquareProp(Stall, VillageProps.Stall(Theme), Heading + MathHelper.Pi);
                PlaceSquareProp(Stall + SquareSide * (1.6f * Meter), VillageProps.Container(Theme, Hash(Seed, Index * 19 + 6)), Heading);
            }
            if (Street)
            {
                Vector2 Start = Site - Along * Furthest;
                Vector2 End = Site + Along * Furthest;
                if (!LaySpan(Start, End, Theme, ListEntrances))
                {
                    LayTownStreet(Site, Start, Theme, ListEntrances);
                    LayTownStreet(Site, End, Theme, ListEntrances);
                }
            }

            for (int M = 0; M < Mouths.Count; M++)
            {
                float Turn = Mouths[M];
                if (Street && Math.Abs(WrapAngle(Turn - Heading)) < 0.4f)
                {
                    continue;
                }

                if (Street && Math.Abs(WrapAngle(Turn - Heading - (float)Math.PI)) < 0.4f)
                {
                    continue;
                }

                Vector2 Way = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn));
                float Inner;
                if (Street)
                {
                    Inner = 48f;
                }
                else
                {
                    Inner = Furthest * 0.38f;
                    LayRingEntrance(Site, Turn, Inner, Furthest, Theme, ListEntrances);
                    continue;
                }
                Vector2 Entrance = Site + Way * Furthest;
                LayTownStreet(Site + Way * Inner, Entrance, Theme, ListEntrances);
            }

            if (Houses >= 8)
            {
                PlaceTownCart(Site, Along, Side, Heading, Index, Theme);
            }

            return Furthest;
        }

        /// <summary>
        /// One lot per town building, turned to face the street. Works are public and named after their trade, houses are private.
        /// The town pad is already flat so the lot is graded at the ground under the building.
        /// </summary>
        Structure StakeLot(int Town, Vector2 Spot, float Face, string Work)
        {
            Vector2 Half = new Vector2(80f);
            float DoorReach = 48f;
            if (Work == null)
            {
                Half = new Vector2(176f);
                DoorReach = 24f;
            }
            else if (Work == ApothecaryLayout.WorkName)
            {
                Half = ApothecaryLayout.PadHalf * PracticeMath.UnitsPerMeter;
            }
            else if (Work == CoveredMarketLayout.WorkName)
            {
                Half = CoveredMarketLayout.PadHalf * PracticeMath.UnitsPerMeter;
            }
            else if (Work == PotterShopLayout.WorkName)
            {
                Half = PotterShopLayout.PadHalf * PracticeMath.UnitsPerMeter;
            }
            else if (Work == InnLayout.WorkName || Work == BakeryLayout.WorkName)
            {
                Half = new Vector2(InnLayout.HalfWidth + 0.25f, 2.9f) * PracticeMath.UnitsPerMeter;
            }

            float Level = SampleWorld(Spot.X, Spot.Y);
            if (Level <= Ocean.Level || !LotGroundIsClear(new LotRect(Spot, Half, Face), null))
            {
                return null;
            }
            BuildingZone Lot = new BuildingZone();
            Lot.Town = Town;
            Lot.OriginX = Spot.X;
            Lot.OriginY = Spot.Y;
            Lot.Rects.Add(new LotRect(Vector2.Zero, Half, Face));
            Lot.Public = Work != null;
            if (Work != null)
            {
                Lot.Name = Work;
            }
            else
            {
                Lot.Name = "House";
            }
            Lot.Level = Level;
            Lot.Graded = true;
            Vector2 Facing = new Vector2((float)Math.Sin(Face), (float)-Math.Cos(Face));
            Vector2 DoorAt = Spot + Facing * DoorReach;
            Lot.SetDoor(DoorAt.X, DoorAt.Y, SampleWorld(DoorAt.X, DoorAt.Y));
            Lots.Add(Lot, null);
            int ChunkX = ChunkOf(Spot.X);
            int ChunkZ = ChunkOf(Spot.Y);
            MapInfo Home = new MapInfo(new MapContainer(ChunkX + "_" + ChunkZ, null), null, null);
            Home.ChunkX = ChunkX;
            Home.ChunkZ = ChunkZ;
            ChunkFile.Place(Slot, Home);
            return Structures.Create(Lot, Home);
        }

        static Vector2 FarmsteadSite(Vector2 Town, Vector2 Stable, float Face, bool Street)
        {
            Vector2 Side = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Back = new Vector2(-Side.Y, Side.X);
            if (!Street)
            {
                return Stable + Back * (4f * FarmsteadLayout.Meter);
            }

            float Away = Math.Sign(Vector2.Dot(Stable - Town, Side));
            return Stable + (Side * (5f * Away) + Back * 4.5f) * FarmsteadLayout.Meter;
        }

        bool FarmsteadFits(Vector2 Site, List<float> Faces, List<Vector2> Spots, int Stable, int Houses)
        {
            float Face = Faces[Stable];
            Vector2 Side = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Back = new Vector2(-Side.Y, Side.X);
            Vector2 Center = Site + Side * FarmsteadLayout.LotCenter.X + Back * FarmsteadLayout.LotCenter.Y;
            LotRect Plot = new LotRect(Center, FarmsteadLayout.LotHalf, Face);
            if (!LotGroundIsClear(Plot, null))
            {
                return false;
            }

            for (int S = 0; S < Spots.Count; S++)
            {
                if (S == Stable)
                {
                    continue;
                }

                float Half = 80f;
                if (S < Houses)
                {
                    Half = 176f;
                }

                float Turn = Faces[S] - Face;
                float Reach = Half * (Math.Abs(MathF.Cos(Turn)) + Math.Abs(MathF.Sin(Turn)));
                Vector2 FromCenter = Spots[S] - Center;
                if (Math.Abs(Vector2.Dot(FromCenter, Side)) < Plot.Half.X + Reach && Math.Abs(Vector2.Dot(FromCenter, Back)) < Plot.Half.Y + Reach)
                {
                    return false;
                }
            }

            return true;
        }

        void PlaceFarmstead(FarmsteadLayout Layout, int Town, Vector2 Site, float Face)
        {
            Vector2 Side = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Back = new Vector2(-Side.Y, Side.X);
            Vector2 Offset = Side * FarmsteadLayout.LotCenter.X + Back * FarmsteadLayout.LotCenter.Y;
            Vector2 Center = Site + Offset;
            Vector2 Entry = Site + (Side * FarmsteadLayout.EntranceX + Back * (FarmsteadLayout.EntranceZ - 1.2f)) * FarmsteadLayout.Meter;
            LotRect Plot = new LotRect(Center, FarmsteadLayout.LotHalf, Face);
            FlattenLot(Plot, SampleWorld(Entry.X, Entry.Y));
            Structure Owner = StakeRoadsideLandmark(FarmsteadLayout.Name, Site, Offset, FarmsteadLayout.LotHalf, Face, Entry);
            Owner.Lot.Town = Town;

            foreach (BuildingItem FarmBuilding in Layout.Buildings)
            {
                PlaceLandmarkPiece(FarmBuilding, Owner, Side, Back, Face, Owner.Lot.Level);
            }

            foreach (FurnitureItem FarmProp in Layout.Furniture)
            {
                PlaceLandmarkPiece(FarmProp, Owner, Side, Back, Face, Owner.Lot.Level);
            }
        }

        static string StarterAt(int Index)
        {
            string[] ArrayNames = new string[]
            {
                "Wren", "Ada", "Bea", "Cora", "Nell", "Ida", "Mae", "Ruth", "Lark", "Fern", "Joy", "Tess",
            };
            return ArrayNames[Math.Abs(Index) % ArrayNames.Length];
        }

        static void KeepMarketInRegion(VillageRegions Regions, Vector2 Town, Vector2 StreetSide, bool Street, int Houses,
            List<Vector2> ListSpots, List<float> ListFaces, List<string> ListWorks)
        {
            int Market = ListWorks.IndexOf(CoveredMarketLayout.WorkName);
            if (Market < 0 || MarketFitsRegion(Regions, ListSpots[Market], ListFaces[Market]))
            {
                return;
            }

            for (int W = Houses; W < ListWorks.Count; W++)
            {
                if (W == Market)
                {
                    continue;
                }

                float Face = ListFaces[W];
                if (Street)
                {
                    Vector2 Facing = StreetSide * -Math.Sign(Vector2.Dot(ListSpots[W] - Town, StreetSide));
                    Face = MathF.Atan2(Facing.X, -Facing.Y);
                }

                if (MarketFitsRegion(Regions, ListSpots[W], Face))
                {
                    ListWorks[Market] = ListWorks[W];
                    ListWorks[W] = CoveredMarketLayout.WorkName;
                    ListFaces[W] = Face;
                    return;
                }
            }

            if (!ListWorks.Contains("Mill"))
            {
                ListWorks[Market] = "Mill";
            }
            else if (!ListWorks.Contains(FarmsteadLayout.WorkName))
            {
                ListWorks[Market] = FarmsteadLayout.WorkName;
            }
            else
            {
                ListSpots.RemoveAt(Market);
                ListFaces.RemoveAt(Market);
                ListWorks.RemoveAt(Market);
            }
        }

        static bool MarketFitsRegion(VillageRegions Regions, Vector2 Center, float Face)
        {
            return LotInRegion(Regions, VillageTheme.Abandoned, Center, CoveredMarketLayout.PadHalf * PracticeMath.UnitsPerMeter, Face);
        }

        static bool LotInRegion(VillageRegions Regions, VillageTheme Theme, Vector2 Center, Vector2 Half, float Face)
        {
            Vector2 Side = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Back = new Vector2(-Side.Y, Side.X);
            for (int X = -1; X <= 1; X += 2)
            {
                for (int Z = -1; Z <= 1; Z += 2)
                {
                    Vector2 Corner = Center + Side * (X * Half.X) + Back * (Z * Half.Y);
                    if (Regions.At(Corner) != Theme)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        int ReserveVillageHall(Vector2 Town, Vector2 StreetSide, float Heading, int Houses, List<float> Mouths, VillageRegions Regions,
            List<Vector2> ListSpots, List<float> ListFaces)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            const float Setback = 7f * Meter;
            Vector2 StreetDirection = new Vector2(-StreetSide.Y, StreetSide.X);
            Vector2 LotHalf = VillageHallLayout.LotHalf * Meter;
            for (int D = -1; D <= 1; D += 2)
            {
                Vector2 Inward = StreetSide * D;
                float Face = MathF.Atan2(-Inward.X, Inward.Y);
                // Start on the half of the row where the off-center entrance is closer to the square.
                for (int H = 0; H < Houses; H++)
                {
                    int Slot = H;
                    if (D > 0)
                    {
                        Slot = Houses - 1 - H;
                    }

                    Vector2 FromTown = ListSpots[Slot] - Town;
                    if (Vector2.Dot(FromTown, Inward) < 0f || Math.Abs(Vector2.Dot(FromTown, StreetDirection)) > HouseSpacing * 0.5f + 1f)
                    {
                        continue;
                    }

                    Vector2 Site = ListSpots[Slot] + Inward * (Setback - StreetGap);
                    LotRect Footprint = new LotRect(Site, LotHalf, Face);
                    LotRect RoadClearance = new LotRect(Site, LotHalf + new Vector2(Meter), Face);
                    if (!LotInRegion(Regions, VillageTheme.Demonic, Site, LotHalf, Face) || !LotGroundIsClear(Footprint, null)
                        || !HallClearsSideStreets(Town, Heading, Mouths, RoadClearance))
                    {
                        continue;
                    }

                    ListSpots[Slot] = Site;
                    ListFaces[Slot] = Face;
                    return Slot;
                }
            }

            return -1;
        }

        static bool HallClearsSideStreets(Vector2 Town, float Heading, List<float> Mouths, LotRect Clearance)
        {
            float Reach = Vector2.Distance(Town, Clearance.Center) + Clearance.Half.Length();
            foreach (float Mouth in Mouths)
            {
                if (Math.Abs(WrapAngle(Mouth - Heading)) < 0.4f || Math.Abs(WrapAngle(Mouth - Heading - MathHelper.Pi)) < 0.4f)
                {
                    continue;
                }

                Vector2 Along = new Vector2(MathF.Sin(Mouth), -MathF.Cos(Mouth));
                for (float Distance = 48f; Distance <= Reach; Distance += 16f)
                {
                    Vector2 Point = Town + Along * Distance;
                    if (Clearance.Contains(Point.X, Point.Y))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        void LayRing(Vector2 Site, int Index, int Houses, int Works, int WorkShift, string[] WorkNames, List<float> Mouths, List<Vector2> Spots, List<float> Faces, List<string> LotWorks)
        {
            int Slots = Houses + Works;
            float Spin = (Hash(Seed, Index + 4) % 1000) / 1000f * (float)(Math.PI * 2.0);
            // Road openings take up frontage just like lots. Put each lot in the widest remaining arc between openings.
            List<float> ListFacings = new List<float>();
            foreach (float Mouth in Mouths)
            {
                ListFacings.Add(WrapAngle(Mouth));
            }
            ListFacings.Sort();
            float Ring = HouseSpacing / (2f * MathF.Sin(MathHelper.Pi / Slots));
            if (ListFacings.Count > 0)
            {
                Ring += RoadTile.PavedWidth;
            }
            for (int I = 0; I < Slots; I++)
            {
                float Turn = Spin + I * (float)(Math.PI * 2.0) / Slots;
                if (ListFacings.Count > 0)
                {
                    float Widest = -1f;
                    float Previous = ListFacings[ListFacings.Count - 1] - MathHelper.TwoPi;
                    foreach (float Facing in ListFacings)
                    {
                        float Gap = Facing - Previous;
                        if (Gap > Widest)
                        {
                            Widest = Gap;
                            Turn = Previous + Gap * 0.5f;
                        }
                        Previous = Facing;
                    }
                    ListFacings.Add(WrapAngle(Turn));
                    ListFacings.Sort();
                }
                Vector2 Offset = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn)) * Ring;
                Spots.Add(Site + Offset);
                Faces.Add((float)Math.Atan2(-Offset.X, Offset.Y));
                if (I >= Houses)
                {
                    LotWorks.Add(WorkNames[(WorkShift + I - Houses) % WorkNames.Length]);
                }
                else
                {
                    LotWorks.Add(null);
                }
            }
        }

        void LayStreet(Vector2 Site, Vector2 Along, Vector2 Side, int Houses, int Works, int WorkShift, string[] WorkNames, List<Vector2> Spots, List<float> Faces, List<string> LotWorks)
        {
            int Left = (Houses + 1) / 2;
            int Right = Houses / 2;
            float Lot = HouseSpacing;
            float Gap = StreetGap;
            float Mid = (Math.Max(Left, Right) - 1) * 0.5f;
            for (int I = 0; I < Houses; I++)
            {
                bool OnLeft = I < Left;
                int Slot;
                if (OnLeft)
                {
                    Slot = I;
                }
                else
                {
                    Slot = I - Left;
                }
                float AlongAt = (Slot - Mid) * Lot;
                float SideSign;
                if (OnLeft)
                {
                    SideSign = -1f;
                }
                else
                {
                    SideSign = 1f;
                }
                Spots.Add(Site + Along * AlongAt + Side * (Gap * SideSign));
                Vector2 FaceDir = Side * -SideSign;
                Faces.Add((float)Math.Atan2(FaceDir.X, -FaceDir.Y));
                LotWorks.Add(null);
            }

            float End = Mid * Lot + HouseSpacing * 0.5f + 64f;
            for (int W = 0; W < Works; W++)
            {
                float AlongAtAdjustment;

                if (W % 2 == 0)
                {
                    AlongAtAdjustment = -1f;
                }
                else
                {
                    AlongAtAdjustment = 1f;
                }

                float AlongAt = (AlongAtAdjustment) * End;
                float SideSign;
                if ((W / 2) % 2 == 0)
                {
                    SideSign = -1f;
                }
                else
                {
                    SideSign = 1f;
                }
                Spots.Add(Site + Along * AlongAt + Side * (Gap * SideSign));
                float FaceDirAdjustment;

                if (AlongAt >= 0f)
                {
                    FaceDirAdjustment = -1f;
                }
                else
                {
                    FaceDirAdjustment = 1f;
                }

                string Work = WorkNames[(WorkShift + W) % WorkNames.Length];
                Vector2 FaceDir = Along * FaceDirAdjustment;
                if (Work == BakeryLayout.WorkName || Work == InnLayout.WorkName || Work == SmithyLayout.WorkName || Work == SawmillLayout.WorkName
                    || Work == CoveredMarketLayout.WorkName || Work == ApothecaryLayout.WorkName || Work == PotterShopLayout.WorkName)
                {
                    FaceDir = Side * -SideSign;
                }
                Faces.Add((float)Math.Atan2(FaceDir.X, -FaceDir.Y));
                LotWorks.Add(Work);
            }
        }

        void LayRingEntrance(Vector2 Site, float Bearing, float Inner, float Outer, VillageTheme Theme, List<Vector2> ListEntrances)
        {
            // Leave the square between buildings, with room for the incoming road beyond the last street tile.
            for (int B = 0; B <= 12; B++)
            {
                for (int S = -1; S <= 1; S += 2)
                {
                    float Angle = Bearing + S * B * MathHelper.Pi / 36f;
                    Vector2 Along = new Vector2(MathF.Sin(Angle), -MathF.Cos(Angle));
                    Vector2 Start = Site + Along * Inner;
                    Vector2 End = Site + Along * Outer;
                    Vector2 Outside = End + Along * RoadTile.PavedWidth;
                    if (RoadClearsBuildings(Start, End, RoadTile.PavedWidth, 1f) && RoadLegIsClear(End, Outside) && LaySpan(Start, End, Theme, ListEntrances))
                    {
                        return;
                    }
                    if (B == 0)
                    {
                        break;
                    }
                }
            }
        }

        void LayTownStreet(Vector2 From, Vector2 To, VillageTheme Theme, List<Vector2> ListEntrances)
        {
            int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(From, To) / 64f)));
            for (int S = Steps; S > 0; S--)
            {
                Vector2 End = Vector2.Lerp(From, To, S / Convert.ToSingle(Steps));
                if (LaySpan(From, End, Theme, ListEntrances))
                {
                    return;
                }
            }
        }

        bool LaySpan(Vector2 From, Vector2 To, VillageTheme Theme, List<Vector2> ListEntrances = null)
        {
            float Length = Vector2.Distance(From, To);
            if (Length < 8f || !RoadGroundIsDry(From, To, RoadTile.PavedWidth * 0.5f + 1f))
            {
                return false;
            }

            int Steps = Math.Max(1, (int)Math.Ceiling(Length / 64f));
            List<Vector2> ListRun = new List<Vector2>();
            ListRun.Add(From);
            Vector2 Previous = From;
            for (int I = 1; I <= Steps; I++)
            {
                Vector2 At = Vector2.Lerp(From, To, I / (float)Steps);
                PlaceRoadTile(Previous, At, true, Theme);
                ListRun.Add(At);
                Previous = At;
            }

            RoadRibbon.Add(ListRun);
            if (ListEntrances != null)
            {
                int Stops = Math.Max(1, Convert.ToInt32(Math.Ceiling(Length / 48f)));
                for (int S = 0; S <= Stops; S++)
                {
                    ListEntrances.Add(Vector2.Lerp(From, To, S / Convert.ToSingle(Stops)));
                }
            }
            return true;
        }

        void BuildRoadClearanceMap()
        {
            IndexRoadWater(false);
        }

        void IndexRoadWater(bool AfterTownGrading)
        {
            // Include the vertices supporting the whole tile, even where a road grazes a shoreline.
            for (int Z = 0; Z < Global; Z++)
            {
                int RowTotal = 0;
                for (int X = 0; X < Global; X++)
                {
                    bool Wet = Heights[X, Z] <= Ocean.Level;
                    if (AfterTownGrading)
                    {
                        if (!Wet)
                        {
                            Wet = Heights[X, Z] < CrossingWaterLevel(new Vector2(ToWorld(X), ToWorld(Z)));
                        }
                    }
                    else
                    {
                        Wet |= WaterCells[Z * Global + X] || ArrayWetSampleCounts[X + 1, Z + 1] != 0;
                    }
                    if (Wet)
                    {
                        RowTotal++;
                    }
                    ArrayWetSampleCounts[X + 1, Z + 1] = RowTotal + ArrayWetSampleCounts[X + 1, Z];
                }
            }
        }

        internal bool RoadGroundIsDry(Vector2 From, Vector2 To, float Margin)
        {
            float Origin = ToWorld(0);
            int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(From, To) / Math.Max(64f, Slot.Spacing))));
            Vector2 Start = From;
            for (int S = 1; S <= Steps; S++)
            {
                Vector2 End = Vector2.Lerp(From, To, S / Convert.ToSingle(Steps));
                Vector2 Minimum = Vector2.Min(Start, End);
                Vector2 Maximum = Vector2.Max(Start, End);
                int Left = Convert.ToInt32(Math.Floor((Minimum.X - Margin - Origin) / Slot.Spacing));
                int Top = Convert.ToInt32(Math.Floor((Minimum.Y - Margin - Origin) / Slot.Spacing));
                int Right = Convert.ToInt32(Math.Ceiling((Maximum.X + Margin - Origin) / Slot.Spacing)) + 1;
                int Bottom = Convert.ToInt32(Math.Ceiling((Maximum.Y + Margin - Origin) / Slot.Spacing)) + 1;
                if (Left < 0 || Top < 0 || Right > Global || Bottom > Global)
                {
                    return false;
                }
                if (ArrayWetSampleCounts[Right, Bottom] - ArrayWetSampleCounts[Left, Bottom] != ArrayWetSampleCounts[Right, Top] - ArrayWetSampleCounts[Left, Top])
                {
                    return false;
                }
                Start = End;
            }
            return true;
        }

        bool RoadLegIsClear(Vector2 From, Vector2 To)
        {
            return LandRoadCost(From, To) < float.PositiveInfinity;
        }

        internal float LandRoadCost(Vector2 From, Vector2 To)
        {
            if (!RoadGroundIsDry(From, To, RoadTile.DirtWidth * 0.5f + 4f) || !RoadClearsBuildings(From, To))
            {
                return float.PositiveInfinity;
            }
            float Distance = Vector2.Distance(From, To);
            float Rise = 0f;
            int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Distance / Slot.Spacing)));
            float Limit = Distance / Steps * 0.55f;
            float Previous = SampleWorld(From.X, From.Y);
            for (int S = 1; S <= Steps; S++)
            {
                Vector2 Site = Vector2.Lerp(From, To, S / Convert.ToSingle(Steps));
                float Height = SampleWorld(Site.X, Site.Y);
                float Change = Math.Abs(Height - Previous);
                if (Change > Limit)
                {
                    return float.PositiveInfinity;
                }
                Rise += Change;
                Previous = Height;
            }
            return Distance + 3f * Rise;
        }

        bool RoadClearsBuildings(Vector2 From, Vector2 To, float Width = RoadTile.DirtWidth, float Overhang = 4f)
        {
            float Margin = Width * 0.5f + Overhang;
            ListRoadsideStructures.Clear();
            Structures.Overlapping(Math.Min(From.X, To.X) - Margin, Math.Min(From.Y, To.Y) - Margin, Math.Max(From.X, To.X) + Margin, Math.Max(From.Y, To.Y) + Margin, ListRoadsideStructures);
            if (ListRoadsideStructures.Count > 0)
            {
                BoxVolume Roadbed = new BoxVolume();
                Roadbed.Position = new Vector3((From + To) * 0.5f, 0f);
                Roadbed.Angle = MathF.Atan2(From.X - To.X, To.Y - From.Y);
                Roadbed.Width = Width;
                Roadbed.Length = Vector2.Distance(From, To) + 2f * Overhang;
                foreach (Structure RoadsideStructure in ListRoadsideStructures)
                {
                    foreach (BuildingItem BuildingPiece in RoadsideStructure.Buildings)
                    {
                        BoxVolume Footprint = BuildingPiece.Reach();
                        Footprint.Position += new Vector3(RoadsideStructure.Origin, 0f);
                        if (Roadbed.FootprintOverlaps(Footprint))
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        void StampRoad(List<Vector2> ListRoute, VillageRegions Regions)
        {
            List<Vector2> ListRun = new List<Vector2>();
            ListRun.Add(ListRoute[0]);
            for (int R = 1; R < ListRoute.Count; R++)
            {
                Vector2 Start = ListRoute[R - 1];
                Vector2 End = ListRoute[R];
                RoadCrossing Crossing = CrossingBetween(Start, End);
                if (Crossing != null)
                {
                    FinishDirtRoad(ListRun);
                    ListRun.Clear();
                    ListRun.Add(End);
                    continue;
                }
                int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(Start, End) / Math.Max(32f, Slot.Spacing))));
                for (int S = 1; S <= Steps; S++)
                {
                    Vector2 Next = Vector2.Lerp(Start, End, S / Convert.ToSingle(Steps));
                    Vector2 Previous = ListRun[ListRun.Count - 1];
                    PlaceRoadTile(Previous, Next, false, Regions.At((Previous + Next) * 0.5f));
                    ListRun.Add(Next);
                }
            }
            FinishDirtRoad(ListRun);
            RoadRibbon.AddTownRoad(ListRoute);
        }

        RoadCrossing CrossingBetween(Vector2 Start, Vector2 End)
        {
            if (DicCrossingsFromBank.TryGetValue(Start, out List<RoadCrossing> ListCrossings))
            {
                foreach (RoadCrossing Crossing in ListCrossings)
                {
                    if (Crossing.Start == End || Crossing.End == End)
                    {
                        return Crossing;
                    }
                }
            }
            return null;
        }

        void PlaceRoadCrossing(RoadCrossing Crossing, VillageRegions Regions)
        {
            ListBuiltCrossings.Add(Crossing);
            int Sections = Crossing.SectionCount();
            Vector2 Previous = Crossing.Start;
            for (int S = 1; S <= Sections; S++)
            {
                Vector2 Next = Vector2.Lerp(Crossing.Start, Crossing.End, S / Convert.ToSingle(Sections));
                Vector2 Center = (Previous + Next) * 0.5f;
                int ChunkX = ChunkOf(Center.X);
                int ChunkZ = ChunkOf(Center.Y);
                Vector2 Local = Center - new Vector2(ChunkX, ChunkZ) * Slot.ChunkSize;
                ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Crossing.CreateSection(Local, Next - Previous, Regions.At(Center), SampleWorld(Center.X, Center.Y)));
                if (Crossing.Kind == RoadCrossing.CrossingKinds.Bridge)
                {
                    float Bed = SampleWorld(Center.X, Center.Y) - 2f;
                    if (Crossing.DeckLevel - Bed > 8f)
                    {
                        ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Crossing.CreateSupport(Local, Bed));
                    }
                }
                PaintRoad(Previous, Next, Crossing.Footprint.Width, new Color(123, 98, 69));
                Previous = Next;
            }
        }

        internal IReadOnlyList<RoadCrossing> CrossingsFromBank(Point Cell, float Step)
        {
            Vector2 Start = Cell.ToVector2() * Step;
            if (DicCrossingsFromBank.TryGetValue(Start, out List<RoadCrossing> ListCrossings))
            {
                return ListCrossings;
            }
            const float Margin = RoadTile.DirtWidth * 0.5f + 4f;
            if (Step > RoadCrossing.MaximumSpan || !RoadGroundIsDry(Start, Start, Margin) || RoadGroundIsDry(Start, Start, Step + Margin))
            {
                return Array.Empty<RoadCrossing>();
            }
            for (int Z = -1; Z <= 1; Z++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    Vector2 Offset = new Vector2(X, Z) * Step;
                    Vector2 Neighbor = new Vector2(Cell.X + X, Cell.Y + Z) * Step;
                    if (Offset == Vector2.Zero || RoadGroundIsDry(Start, Neighbor, Margin))
                    {
                        continue;
                    }
                    int Steps = Convert.ToInt32(Math.Floor(RoadCrossing.MaximumSpan / Offset.Length()));
                    for (int S = 1; S <= Steps; S++)
                    {
                        Vector2 End = new Vector2(Cell.X + X * S, Cell.Y + Z * S) * Step;
                        if (!RoadGroundIsDry(End, End, Margin))
                        {
                            continue;
                        }
                        RoadCrossing Crossing = SurveyCrossing(Start, End);
                        if (Crossing != null)
                        {
                            if (ListCrossings == null)
                            {
                                ListCrossings = new List<RoadCrossing>();
                                DicCrossingsFromBank.Add(Start, ListCrossings);
                            }
                            ListCrossings.Add(Crossing);
                        }
                        break;
                    }
                }
            }
            if (ListCrossings == null)
            {
                return Array.Empty<RoadCrossing>();
            }
            return ListCrossings;
        }

        RoadCrossing SurveyCrossing(Vector2 Start, Vector2 End)
        {
            foreach (RoadCrossing BuiltCrossing in ListBuiltCrossings)
            {
                if ((BuiltCrossing.Start == Start && BuiltCrossing.End == End) || (BuiltCrossing.Start == End && BuiltCrossing.End == Start))
                {
                    return BuiltCrossing;
                }
            }
            if (!RoadClearsBuildings(Start, End))
            {
                return null;
            }
            RoadCrossing Crossing = RoadCrossing.Survey(this, Start, End, RoadCrossing.CrossingKinds.Automatic, BridgeDeckAvailable, out _);
            if (Crossing == null)
            {
                return null;
            }
            foreach (RoadCrossing BuiltCrossing in ListBuiltCrossings)
            {
                if (Crossing.Footprint.FootprintOverlaps(BuiltCrossing.Footprint))
                {
                    return null;
                }
            }
            return Crossing;
        }

        bool ICrossingTerrain.CrossingSample(Vector2 Site, out float Ground, out float Surface)
        {
            Ground = SampleWorld(Site.X, Site.Y);
            Surface = CrossingWaterLevel(Site);
            return true;
        }

        float CrossingWaterLevel(Vector2 Site)
        {
            float Surface = Ocean.Level;
            if (ChunkWater != null)
            {
                int ChunkX = ChunkOf(Site.X);
                int ChunkZ = ChunkOf(Site.Y);
                Vector2 Local = Site - new Vector2(ChunkX, ChunkZ) * Slot.ChunkSize;
                foreach (WaterVolume Water in ChunkWater[Pack(ChunkX, ChunkZ)])
                {
                    if (Water.Footprint(Local.X, Local.Y, out float WaterLevel, out Vector2 Flow))
                    {
                        Surface = Math.Max(Surface, WaterLevel);
                    }
                    else if (Water.Kind == WaterKind.River && Water.DistanceToCourse(Local.X, Local.Y) <= Water.Width * 0.55f)
                    {
                        Surface = Math.Max(Surface, Water.SurfaceAt(Local.X, Local.Y));
                    }
                }
            }
            return Surface;
        }

        bool SupportsCrossing(float X, float Z)
        {
            foreach (RoadCrossing Crossing in ListBuiltCrossings)
            {
                BoxVolume Bounds = Crossing.Footprint;
                Bounds.MapToLocal(X, Z, out float Across, out float Along);
                float Margin = Slot.Spacing * 1.42f;
                if (Math.Abs(Across) <= Bounds.Width * 0.5f + Margin && Math.Abs(Along) <= Bounds.Length * 0.5f + Margin)
                {
                    return true;
                }
            }
            return false;
        }

        List<Vector2>[,] PlanTownRoads(List<Vector2> ListSites, List<Vector2>[] ArrayEntrances)
        {
            TownRoadNetwork Network = new TownRoadNetwork(this);
            DicCrossingsFromBank.Clear();
            List<Vector2>[,] ArrayRoutes = Network.Plan(ListSites, ArrayEntrances);
            DicCrossingsFromBank.Clear();
            foreach (RoadCrossing Crossing in Network.ListSelectedCrossings)
            {
                RegisterRoadBank(Crossing.Start, Crossing);
                RegisterRoadBank(Crossing.End, Crossing);
            }
            foreach (List<Vector2> ListRoute in ArrayRoutes)
            {
                if (ListRoute != null)
                {
                    RoundTownRoad(ListRoute);
                }
            }
            return ArrayRoutes;
        }

        void RegisterRoadBank(Vector2 Bank, RoadCrossing Crossing)
        {
            if (!DicCrossingsFromBank.TryGetValue(Bank, out List<RoadCrossing> ListSpans))
            {
                ListSpans = new List<RoadCrossing>();
                DicCrossingsFromBank.Add(Bank, ListSpans);
            }
            ListSpans.Add(Crossing);
        }

        void RoundTownRoad(List<Vector2> ListRoute)
        {
            if (ListRoute.Count < 3)
            {
                return;
            }

            List<Vector2> ListRounded = new List<Vector2> { ListRoute[0] };
            for (int R = 1; R < ListRoute.Count - 1; R++)
            {
                Vector2 Previous = ListRoute[R - 1];
                Vector2 Bend = ListRoute[R];
                Vector2 Next = ListRoute[R + 1];
                bool FromCrossing = CrossingBetween(Previous, Bend) != null;
                bool ToCrossing = CrossingBetween(Bend, Next) != null;
                float EntryRoom = Vector2.Distance(Previous, Bend) * 0.45f;
                float ExitRoom = Vector2.Distance(Bend, Next) * 0.45f;
                if (R == 1)
                {
                    EntryRoom *= 2f;
                }
                if (R == ListRoute.Count - 2)
                {
                    ExitRoom *= 2f;
                }
                if (!RoundRoadBend(ListRounded, Previous, Bend, Next, FromCrossing, ToCrossing, Math.Min(EntryRoom, ExitRoom)))
                {
                    ListRounded.Add(Bend);
                }
            }
            ListRounded.Add(ListRoute[ListRoute.Count - 1]);

            // Shortening the straight between two bends changes where the ground is sampled.
            for (int R = 1; R < ListRounded.Count; R++)
            {
                if (CrossingBetween(ListRounded[R - 1], ListRounded[R]) == null && !RoadLegIsClear(ListRounded[R - 1], ListRounded[R]))
                {
                    return;
                }
            }
            ListRoute.Clear();
            ListRoute.AddRange(ListRounded);
        }

        bool RoundRoadBend(List<Vector2> ListRounded, Vector2 Previous, Vector2 Bend, Vector2 Next, bool FromCrossing, bool ToCrossing, float AvailableReach)
        {
            Vector2 Incoming = Bend - Previous;
            Vector2 Outgoing = Next - Bend;
            float ShorterLeg = Math.Min(Incoming.Length(), Outgoing.Length());
            if (ShorterLeg < 1f || (FromCrossing && ToCrossing))
            {
                return false;
            }
            Incoming.Normalize();
            Outgoing.Normalize();
            float Turn = MathF.Acos(Math.Clamp(Vector2.Dot(Incoming, Outgoing), -1f, 1f));
            bool AtBank = FromCrossing || ToCrossing;
            if (Turn < MathHelper.ToRadians(5f) || Turn > MathHelper.ToRadians(150f) || (AtBank && Turn > MathHelper.ToRadians(100f)))
            {
                return false;
            }

            float Reach = Math.Min(RoadTile.DirtWidth * 4f, AvailableReach);
            int Steps = Math.Max(2, Convert.ToInt32(MathF.Ceiling(Turn / MathHelper.ToRadians(12f))));
            if (AtBank)
            {
                Reach = Math.Min(Reach, RoadTile.DirtWidth * 3f);
                Steps = Math.Max(3, Convert.ToInt32(MathF.Ceiling(Turn / MathHelper.ToRadians(4f))));
            }
            List<Vector2> ListCurve = new List<Vector2>(Steps + 1);
            while (Reach >= RoadTile.DirtWidth * 0.25f)
            {
                Vector2 Entry = Bend - Incoming * Reach;
                Vector2 Exit = Bend + Outgoing * Reach;
                Vector2 EntryTangent = Incoming * (2f * Reach);
                Vector2 ExitTangent = Outgoing * (2f * Reach);
                // At a crossing put the tangent along the deck and fit the entire curve on the dry bank.
                if (FromCrossing)
                {
                    Entry = Bend;
                    EntryTangent = Incoming * (1.2f * Reach);
                    ExitTangent = Outgoing * (1.05f * Reach);
                }
                else if (ToCrossing)
                {
                    Exit = Bend;
                    EntryTangent = Incoming * (1.05f * Reach);
                    ExitTangent = Outgoing * (1.2f * Reach);
                }

                ListCurve.Clear();
                ListCurve.Add(Entry);
                for (int S = 1; S <= Steps; S++)
                {
                    Vector2 Point = Exit;
                    if (S < Steps)
                    {
                        Point = Vector2.Hermite(Entry, EntryTangent, Exit, ExitTangent, S / Convert.ToSingle(Steps));
                    }
                    if (!RoadLegIsClear(ListCurve[S - 1], Point))
                    {
                        break;
                    }
                    ListCurve.Add(Point);
                }
                if (ListCurve.Count == Steps + 1 && (FromCrossing || RoadLegIsClear(ListRounded[ListRounded.Count - 1], Entry)) && (ToCrossing || RoadLegIsClear(Exit, Next)))
                {
                    ListRounded.AddRange(ListCurve);
                    return true;
                }
                Reach *= 0.5f;
            }
            return false;
        }

        void FinishDirtRoad(List<Vector2> Route)
        {
            if (Route.Count < 2)
            {
                return;
            }

            float[] ArrayHeights = new float[Route.Count];
            for (int P = 0; P < Route.Count; P++)
            {
                ArrayHeights[P] = SampleWorld(Route[P].X, Route[P].Y);
            }

            // Grade one continuous bed. Set each height sample from its nearest point along the route.
            float RoadbedHalf = RoadTile.DirtWidth * 0.5f + Math.Min(Slot.Spacing, 16f);
            float Verge = RoadbedHalf + Math.Min(Slot.Spacing * 1.5f, 48f);
            Dictionary<int, RoadBedSample> DicRoadbed = new Dictionary<int, RoadBedSample>();
            for (int P = 1; P < Route.Count; P++)
            {
                Vector2 Start = Route[P - 1];
                Vector2 End = Route[P];
                Vector2 Delta = End - Start;
                float LengthSquared = Delta.LengthSquared();
                int MinX = Math.Max(0, FromWorld(Math.Min(Start.X, End.X) - Verge) - 1);
                int MaxX = Math.Min(Global - 1, FromWorld(Math.Max(Start.X, End.X) + Verge) + 1);
                int MinZ = Math.Max(0, FromWorld(Math.Min(Start.Y, End.Y) - Verge) - 1);
                int MaxZ = Math.Min(Global - 1, FromWorld(Math.Max(Start.Y, End.Y) + Verge) + 1);
                for (int Z = MinZ; Z <= MaxZ; Z++)
                {
                    for (int X = MinX; X <= MaxX; X++)
                    {
                        Vector2 At = new Vector2(ToWorld(X), ToWorld(Z));
                        float Along = MathHelper.Clamp(Vector2.Dot(At - Start, Delta) / LengthSquared, 0f, 1f);
                        float Distance = Vector2.Distance(At, Start + Delta * Along);
                        int Index = Z * Global + X;
                        if (Distance >= Verge || HoldsBank(X, Z) || SupportsCrossing(At.X, At.Y) || (DicRoadbed.TryGetValue(Index, out RoadBedSample Prior) && Prior.Distance <= Distance))
                        {
                            continue;
                        }

                        DicRoadbed[Index] = new RoadBedSample { Distance = Distance, Height = MathHelper.Lerp(ArrayHeights[P - 1], ArrayHeights[P], Along) };
                    }
                }
            }

            foreach (KeyValuePair<int, RoadBedSample> Sample in DicRoadbed)
            {
                int X = Sample.Key % Global;
                int Z = Sample.Key / Global;
                float Weight = 1f - Fade(Sample.Value.Distance, RoadbedHalf, Verge);
                Heights[X, Z] = MathHelper.Lerp(Heights[X, Z], Sample.Value.Height, Weight);
            }

        }

        void PlaceRoadTile(Vector2 From, Vector2 To, bool Paved, VillageTheme Theme)
        {
            Vector2 Center = (From + To) * 0.5f;
            int ChunkX = ChunkOf(Center.X);
            int ChunkZ = ChunkOf(Center.Y);
            if (!Holds(ChunkX, ChunkZ))
            {
                return;
            }

            Vector2 Local = Center - new Vector2(ChunkX * Slot.ChunkSize, ChunkZ * Slot.ChunkSize);
            BuildingItem Tile = RoadTile.Create(Local, To - From, Paved, Theme);
            ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Tile);
            PaintRoad(From, To, Tile.Width, new Color(60, 58, 54));
        }

        static float WrapAngle(float Angle)
        {
            while (Angle > (float)Math.PI)
            {
                Angle -= (float)(Math.PI * 2.0);
            }

            while (Angle < -(float)Math.PI)
            {
                Angle += (float)(Math.PI * 2.0);
            }

            return Angle;
        }

        void PaintDisc(Vector2 At, float Radius, Color Ink)
        {
            int CX = FromWorld(At.X);
            int CZ = FromWorld(At.Y);
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int X = CX + I;
                    int Z = CZ + D;
                    if (X < 0 || Z < 0 || X >= Global || Z >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Dist <= Radius)
                    {
                        Picture[Z * Global + X] = Ink;
                    }
                }
            }
        }

        void PlaceMeters(Vector2 At, string Model, float Wide, float Tall, float Deep, float Angle, Structure Owner = null)
        {
            float Scale = PracticeMath.UnitsPerMeter;
            PlaceModel(At, Model, Tall, Tall * Scale, Angle, Owner, default, BuildingKind.Floor, Wide * Scale, Deep * Scale, 0f);
        }

        void PlaceSquareProp(Vector2 At, VillageProp Prop, float Angle, float Scale = 1f)
        {
            if (Prop != null)
            {
                PlaceSquareProp(At, Prop.Model, Angle + Prop.Angle, Prop.Bounds.Min, Prop.Bounds.Max, Scale);
            }
        }

        void PlaceTownCart(Vector2 Site, Vector2 Along, Vector2 Side, float Heading, int Town, VillageTheme Theme)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            VillageProp Prop = VillageProps.Cart(Theme, Hash(Seed, Town * 23 + 8));
            if (Prop == null)
            {
                return;
            }

            Vector3 Extent = Prop.Bounds.Max - Prop.Bounds.Min;
            float Angle = Heading + Prop.Angle;
            Vector2 Half = new Vector2(Extent.X, Extent.Z) * (Meter * 0.5f);
            List<Structure> ListNearby = new List<Structure>();
            float[] ArrayBays = new float[] { -8.75f, 8.75f, -10.25f, 10.25f };
            foreach (float SideOffset in ArrayBays)
            {
                for (int A = -2; A <= 2; A++)
                {
                    Vector2 At = Site + (Along * (A * 3.0f) + Side * SideOffset) * Meter;
                    LotRect Bay = new LotRect(At, Half + new Vector2(0.3f * Meter), Angle);
                    Bay.Bounds(out float MinX, out float MinZ, out float MaxX, out float MaxZ);
                    ListNearby.Clear();
                    Structures.Overlapping(MinX, MinZ, MaxX, MaxZ, ListNearby);
                    if (ListNearby.Count != 0 || !LotGroundIsClear(Bay, SampleWorld(At.X, At.Y)) || !CartBayClearsRoads(Bay))
                    {
                        continue;
                    }

                    if (PlaceSquareProp(At, Prop.Model, Angle, Prop.Bounds.Min, Prop.Bounds.Max))
                    {
                        return;
                    }
                }
            }
        }

        static bool CartBayClearsRoads(LotRect Bay)
        {
            foreach (Vector2[] Route in RoadRibbon.GeneratedRoutes)
            {
                for (int P = 1; P < Route.Length; P++)
                {
                    Vector2 From = Route[P - 1];
                    Vector2 Delta = Route[P] - From;
                    float Fraction = MathHelper.Clamp(Vector2.Dot(Bay.Center - From, Delta) / Delta.LengthSquared(), 0f, 1f);
                    Vector2 Nearest = From + Delta * Fraction;
                    if (Bay.SignedDistance(Nearest.X, Nearest.Y) < PracticeMath.UnitsPerMeter)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        bool PlaceSquareProp(Vector2 At, string Model, float Angle, Vector3 Min, Vector3 Max, float Scale = 1f, float LiftMeters = 0f)
        {
            if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model)))
            {
                return false;
            }

            float Meter = PracticeMath.UnitsPerMeter;
            Vector3 Dimensions = Max - Min;
            Vector3 Mid = (Min + Max) * 0.5f;
            Vector3 Shift = new Vector3(-Mid.X, -Min.Y, -Mid.Z);
            PlaceModel(At, Model, Dimensions.Y, Dimensions.Y * Meter * Scale, Angle, null, Shift,
                BuildingKind.Floor, Dimensions.X * Meter * Scale, Dimensions.Z * Meter * Scale, LiftMeters * Meter);
            return true;
        }

        void PlacePier(int Town, Vector2 Site, float Reach, VillageRegions Regions)
        {
            float Step = Math.Max(16f, Slot.Spacing);
            VillageDock Dock = new VillageDock();
            bool HasDock = Dock.Build();
            const int OldPierSteps = 16;
            int SearchSteps = OldPierSteps;
            if (HasDock)
            {
                SearchSteps = Math.Max(OldPierSteps, (int)Math.Ceiling(512f / Step));
            }

            DocksideWarehouseLayout Warehouse = new DocksideWarehouseLayout();
            bool HasWarehouse = HasDock && Warehouse.Build();
            Vector2? OldPier = null;
            Vector2 OldDirection = Vector2.Zero;
            for (int P = 0; P < 2; P++)
            {
                DocksideWarehouseLayout RequiredWarehouse = null;
                if (P == 0)
                {
                    if (!HasWarehouse)
                    {
                        continue;
                    }
                    RequiredWarehouse = Warehouse;
                }

                for (int I = 0; I < 8; I++)
                {
                    float Turn = I * MathHelper.PiOver4;
                    Vector2 Direction = new Vector2((float)Math.Sin(Turn), (float)-Math.Cos(Turn));
                    Vector2 At = Site + Direction * Reach;
                    for (int S = 0; S < SearchSteps; S++)
                    {
                        Vector2 Next = At + Direction * Step;
                        if (!OldPier.HasValue && S < OldPierSteps && UnderWater(Next) && !UnderWater(At))
                        {
                            OldPier = At;
                            OldDirection = Direction;
                        }

                        if (HasDock && DockWater(Next) && !DockWater(At) && PlaceVillageDock(Dock, Town, At, Next, Direction, Regions, RequiredWarehouse))
                        {
                            return;
                        }

                        At = Next;
                    }
                }
            }

            if (OldPier.HasValue)
            {
                PlaceOldPier(OldPier.Value, OldDirection);
            }
        }

        bool DockWater(Vector2 At)
        {
            float Ground = SampleWorld(At.X, At.Y);
            if (Ocean.Covers(Ground))
            {
                return true;
            }

            if (!UnderWater(At) || WaterSurface == null)
            {
                return false;
            }

            int Index = FromWorld(At.Y) * Global + FromWorld(At.X);
            return WaterSurface[Index] > Ground + 0.2f;
        }

        bool PlaceVillageDock(VillageDock Layout, int Town, Vector2 Bank, Vector2 Water, Vector2 Inward, VillageRegions Regions, DocksideWarehouseLayout Warehouse)
        {
            const float Meter = VillageDock.Meter;
            Vector2 Origin = Bank - Inward * (1.9f * Meter);
            Vector2 Along = new Vector2(Inward.Y, -Inward.X);
            Vector2 OuterDeck = Origin + Inward * ((VillageDock.Length - 1f) * Meter);
            if (DockWater(Origin + Along * (0.9f * Meter)) || DockWater(Origin - Along * (0.9f * Meter)) || !DockWater(OuterDeck))
            {
                return false;
            }

            float Height = SampleWorld(Origin.X, Origin.Y) + 0.8f;
            int WaterIndex = FromWorld(Water.Y) * Global + FromWorld(Water.X);
            float WaterLevel = Ocean.Level;
            if (WaterSurface != null && float.IsFinite(WaterSurface[WaterIndex]))
            {
                WaterLevel = WaterSurface[WaterIndex];
            }

            Height = Math.Max(Height, WaterLevel + 0.16f * Meter);
            Vector2 Approach = Origin - Inward * (0.75f * Meter);
            if (DockWater(Approach) || Math.Abs(SampleWorld(Approach.X, Approach.Y) - Height) > 0.3f * Meter)
            {
                return false;
            }

            float Angle = MathF.Atan2(Along.Y, Along.X);
            Vector2 Half = new Vector2(VillageDock.HalfWidth + 0.16f, VillageDock.Length * 0.5f) * Meter;
            Vector2 Offset = Inward * Half.Y;
            LotRect Footprint = new LotRect(Origin + Offset, Half, Angle);
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            Footprint.Bounds(out MinX, out MinY, out MaxX, out MaxY);
            if (MinX < ToWorld(0) || MinY < ToWorld(0) || MaxX > ToWorld(Global - 1) || MaxY > ToWorld(Global - 1)
                || !RoadsideSpaceIsClear(Footprint, Footprint, Array.Empty<Vector2[]>(), null))
            {
                return false;
            }

            if (!DockDeckClearsGround(Origin, Along, Inward, Height))
            {
                return false;
            }

            LotRect WarehouseLot = default;
            LotRect WarehousePassage = default;
            if (Warehouse != null && !FindWarehouseSite(Origin, -Along, -Inward, Height, Regions, out WarehouseLot, out WarehousePassage))
            {
                return false;
            }

            LotRect Apron = new LotRect(Origin, new Vector2(1.05f * Meter, 0.7f * Meter), Angle);
            FlattenLot(Apron, Height);
            Vector2 Entry = Origin + Inward * (0.4f * Meter);
            Structure Owner = StakeRoadsideLandmark(VillageDock.Name, Origin, Offset, Half, Angle, Entry);
            Owner.Lot.Level = Height;
            Owner.Lot.Graded = false;
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Height);
            foreach (BuildingItem Piece in Layout.Buildings)
            {
                PlaceLandmarkPiece(Piece, Owner, Along, Inward, Angle, Height);
            }
            if (Warehouse != null)
            {
                PlaceDocksideWarehouse(Warehouse, Town, WarehouseLot, WarehousePassage, -Along, -Inward, Height);
            }
            return true;
        }

        bool FindWarehouseSite(Vector2 Landing, Vector2 Along, Vector2 Inward, float Level, VillageRegions Regions,
            out LotRect Footprint, out LotRect Passage)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            const float LaneStart = 0.3f * Meter;
            float Face = MathF.Atan2(Along.Y, Along.X);
            Vector2 LotOffset = Inward * DocksideWarehouseLayout.LotCenter.Y;
            Vector2 LotHalf = DocksideWarehouseLayout.LotHalf;

            for (int B = 0; B < 3; B++)
            {
                float Setback = (9.3f + B * 1.2f) * Meter;
                Vector2 Center = Landing + Inward * Setback + LotOffset;
                Footprint = new LotRect(Center, LotHalf, Face);
                float LaneEnd = Setback + (DocksideWarehouseLayout.Front + 0.50f) * Meter;
                Vector2 LaneCenter = Landing + Inward * ((LaneStart + LaneEnd) * 0.5f);
                Vector2 LaneHalf = new Vector2(DocksideWarehouseLayout.LaneHalfWidth * Meter, (LaneEnd - LaneStart) * 0.5f);
                Passage = new LotRect(LaneCenter, LaneHalf, Face);
                LotRect RoadClearance = new LotRect(Center, LotHalf + new Vector2(Meter), Face);
                if (LotInRegion(Regions, VillageTheme.Abandoned, Center, LotHalf, Face) && LotInRegion(Regions, VillageTheme.Abandoned, LaneCenter, LaneHalf, Face)
                    && LotGroundIsClear(Footprint, Level) && LotGroundIsClear(Passage, Level) && LotSpaceIsClear(Passage)
                    && RoadsideSpaceIsClear(Footprint, RoadClearance, RoadRibbon.GeneratedRoutes, null))
                {
                    return true;
                }
            }

            Footprint = default;
            Passage = default;
            return false;
        }

        void PlaceDocksideWarehouse(DocksideWarehouseLayout Warehouse, int Town, LotRect Footprint, LotRect Passage, Vector2 Along, Vector2 Inward, float Level)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 LotOffset = Inward * DocksideWarehouseLayout.LotCenter.Y;
            Vector2 Site = Footprint.Center - LotOffset;
            FlattenLot(Footprint, Level);
            FlattenLot(Passage, Level);
            Vector2 Door = Site + Inward * ((DocksideWarehouseLayout.Front - 0.58f) * Meter);
            Structure Owner = StakeRoadsideLandmark(DocksideWarehouseLayout.Name, Site, LotOffset, Footprint.Half, Footprint.Angle, Door);
            Owner.Lot.Town = Town;
            Owner.Lot.Level = Level;
            Owner.Lot.SetDoor(Door.X, Door.Y, Level);
            Owner.Lot.Rects.Add(new LotRect(Passage.Center - Site, Passage.Half, Passage.Angle));

            foreach (BuildingItem Building in Warehouse.ListBuildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Footprint.Angle, Level);
            }
            foreach (FurnitureItem Cargo in Warehouse.ListFurniture)
            {
                PlaceLandmarkPiece(Cargo, Owner, Along, Inward, Footprint.Angle, Level);
            }
        }

        bool DockDeckClearsGround(Vector2 Origin, Vector2 Along, Vector2 Inward, float Height)
        {
            const float Meter = VillageDock.Meter;
            for (float Z = 0.5f; Z < VillageDock.Length; Z += 0.5f)
            {
                for (float X = -0.9f; X <= 0.91f; X += 0.9f)
                {
                    Vector2 At = Origin + (Along * X + Inward * Z) * Meter;
                    if (SampleWorld(At.X, At.Y) > Height + 0.04f * Meter)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        void PlaceOldPier(Vector2 At, Vector2 Direction)
        {
            string Town = Path.Combine(WorldSlot.ModelsRoot(), "Town");
            float Meter = PracticeMath.UnitsPerMeter;
            float Angle = MathF.Atan2(Direction.X, -Direction.Y);
            Vector2 Side = new Vector2(-Direction.Y, Direction.X);
            PlaceMeters(At, Path.Combine(Town, "Quay.glb"), 4.95f, 3.35f, 1.72f, Angle);
            PlaceMeters(At + Direction * (2.2f * Meter), Path.Combine(Town, "Gangplank.glb"), 1.15f, 0.34f, 4.2f, Angle);
            PlaceMeters(At + Side * (2f * Meter), Path.Combine(Town, "Bollard.glb"), 1.22f, 1.03f, 0.81f, Angle);
        }

        void PlaceModel(Vector2 At, string Model, float Meters, float Height, float Angle = 0f, Structure Owner = null, Vector3 ModelShift = default,
            BuildingKind Kind = BuildingKind.Floor, float Span = 32f, float Depth = 32f, float Lift = 0f)
        {
            int ChunkX = ChunkOf(At.X);
            int ChunkZ = ChunkOf(At.Y);
            if (Owner == null && !Holds(ChunkX, ChunkZ))
            {
                return;
            }

            float Ground = SampleWorld(At.X, At.Y) + Lift;
            BuildingItem Item = new BuildingItem();
            Item.Kind = Kind;
            Item.Model = Model;
            Item.ModelMeters = Meters;
            Item.ModelShift = ModelShift;
            if (Owner == null)
            {
                Item.Position = new Vector3(At.X - ChunkX * Slot.ChunkSize, At.Y - ChunkZ * Slot.ChunkSize, Ground);
            }
            else
            {
                Item.Position = new Vector3((float)(At.X - Owner.OriginX), (float)(At.Y - Owner.OriginY), Ground);
            }
            Item.Width = Span;
            Item.Length = Depth;
            Item.Height = Height;
            Item.Angle = Angle;
            Item.Swatch = new Vector3(0.62f, 0.52f, 0.38f);
            if (Owner == null)
            {
                ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Item);
            }
            else
            {
                Structures.Add(Owner, Item);
            }
        }

        void PlaceVillageHall(VillageHallLayout Hall, int Town, Vector2 Site, float Face)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 FloorCenter = Site + (Along * VillageHallLayout.FloorPadCenter.X + Inward * VillageHallLayout.FloorPadCenter.Y) * Meter;
            float Level = SampleWorld(Site.X, Site.Y) + 0.24f * Meter;
            FlattenLot(new LotRect(FloorCenter, VillageHallLayout.FloorPadHalf * Meter, Face), Level);
            Vector2 Entry = Site + (Along * VillageHallLayout.EntranceX + Inward * VillageHallLayout.EntranceZ) * Meter;
            Structure Owner = StakeRoadsideLandmark(VillageHallLayout.Name, Site, Vector2.Zero, VillageHallLayout.LotHalf * Meter, Face, Entry);
            Owner.Lot.Town = Town;
            Owner.Lot.Level = Level;
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Level);

            foreach (BuildingItem Building in Hall.ListBuildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Level);
            }
            foreach (FurnitureItem Fixture in Hall.ListFurniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Level);
            }
        }

        void PlaceBakery(Structure Owner, float Face)
        {
            BakeryLayout Bakery = new BakeryLayout();
            if (Bakery.Build())
            {
                PlaceSmallPublicBuilding(Owner, Face, new Vector2(BakeryLayout.HalfWidth + 0.25f, 2.9f), BakeryLayout.Front, Bakery.Buildings, Bakery.Furniture);
            }
        }

        void PlaceCoveredMarket(Structure Owner, float Face)
        {
            CoveredMarketLayout Market = new CoveredMarketLayout();
            if (Market.Build())
            {
                PlaceSmallPublicBuilding(Owner, Face, CoveredMarketLayout.PadHalf, CoveredMarketLayout.Front, Market.ListBuildings, Market.ListFurniture);
            }
        }

        void PlaceInn(Structure Owner, float Face)
        {
            InnLayout Inn = new InnLayout();
            if (Inn.Build())
            {
                PlaceSmallPublicBuilding(Owner, Face, new Vector2(InnLayout.HalfWidth + 0.25f, 2.9f), InnLayout.Front, Inn.Buildings, Inn.Furniture);
            }
        }

        void PlaceStable(Structure Owner, float Face)
        {
            StableLayout Stable = new StableLayout();
            if (Stable.Build())
            {
                PlaceSmallPublicBuilding(Owner, Face, StableLayout.PadHalf, StableLayout.Front, Stable.Buildings, Stable.Furniture);
            }
        }

        void PlaceSmallPublicBuilding(Structure Owner, float Face, Vector2 HalfMeters, float FrontMeters, List<BuildingItem> Buildings, List<FurnitureItem> Furniture)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Site = new Vector2((float)Owner.OriginX, (float)Owner.OriginY);
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            GradePublicEntrance(Site, Inward, Face, HalfMeters, Owner.Lot.Level);
            Vector2 Entry = Site + Inward * ((FrontMeters - 0.35f) * Meter);
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Owner.Lot.Level);

            foreach (BuildingItem Building in Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
            foreach (FurnitureItem Fixture in Furniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
        }

        void PlacePotterShop(Structure Owner, float Face, PotterShopLayout Potter)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            PlaceSmallPublicBuilding(Owner, Face, PotterShopLayout.PadHalf, PotterShopLayout.Front, Potter.Buildings, Potter.Furniture);
            Vector2 Inward = new Vector2(-MathF.Sin(Face), MathF.Cos(Face));
            Vector2 PathStart = Owner.Origin - Inward * (StreetGap - 1.02f * Meter);
            Vector2 PathEnd = Owner.Origin + Inward * ((PotterShopLayout.Front - 0.12f) * Meter);
            PlaceRoadTile(PathStart, PathEnd, true, VillageTheme.Demonic);
        }

        void PlaceSmithy(Structure Owner, float Face)
        {
            SmithyLayout Smithy = new SmithyLayout();
            if (!Smithy.Build())
            {
                return;
            }

            const float Meter = SmithyLayout.Meter;
            Vector2 Site = new Vector2((float)Owner.OriginX, (float)Owner.OriginY);
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            GradePublicEntrance(Site, Inward, Face, new Vector2(2.8f, 3f), Owner.Lot.Level);
            Vector2 Entry = Site + Inward * ((SmithyLayout.Front + 0.35f) * Meter);
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Owner.Lot.Level);

            foreach (BuildingItem SmithyBuilding in Smithy.Buildings)
            {
                PlaceLandmarkPiece(SmithyBuilding, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
            foreach (FurnitureItem SmithyFixture in Smithy.Furniture)
            {
                PlaceLandmarkPiece(SmithyFixture, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
        }

        void PlaceSawmill(Structure Owner, float Face)
        {
            SawmillLayout Sawmill = new SawmillLayout();
            if (!Sawmill.Build())
            {
                return;
            }

            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Site = new Vector2((float)Owner.OriginX, (float)Owner.OriginY);
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            GradePublicEntrance(Site, Inward, Face, new Vector2(2.55f, 2.9f), Owner.Lot.Level);
            Vector2 Entry = Site + Inward * ((SawmillLayout.Front + 0.35f) * Meter);
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Owner.Lot.Level);

            foreach (BuildingItem Building in Sawmill.Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
            foreach (FurnitureItem Fixture in Sawmill.Furniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
        }

        void PlaceBellTower(Structure Owner, float Face)
        {
            BellTowerLayout BellTower = new BellTowerLayout();
            if (!BellTower.Build())
            {
                return;
            }

            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Site = new Vector2((float)Owner.OriginX, (float)Owner.OriginY);
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            LotRect Pad = new LotRect(Site, new Vector2(1.6f, 2.1f) * Meter, Face);
            FlattenLot(Pad, Owner.Lot.Level);
            Vector2 Entry = Site + Inward * ((BellTowerLayout.Front - 0.3f) * Meter);
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Owner.Lot.Level);

            foreach (BuildingItem Building in BellTower.Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Owner.Lot.Level);
            }
        }

        void PlaceWindmill(Structure Owner, float Face)
        {
            if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, WallCatalog.WindmillModel)))
            {
                return;
            }

            Vector2 Site = new Vector2((float)Owner.OriginX, (float)Owner.OriginY);
            LotRect Platform = new LotRect(Site, new Vector2(2.35f * PracticeMath.UnitsPerMeter), Face);
            FlattenLot(Platform, Owner.Lot.Level);
            BuildingItem Mill = new BuildingItem();
            Mill.Kind = BuildingKind.Floor;
            BoundingBox Bounds = WallCatalog.WindmillBounds;
            Mill.FitModel(WallCatalog.WindmillModel, Vector3.Zero, Bounds.Min, Bounds.Max, -MathHelper.PiOver2, new Vector3(0.6f, 0.52f, 0.39f));
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            PlaceLandmarkPiece(Mill, Owner, Along, Inward, Face, Owner.Lot.Level);
        }

        private void PlaceFrontPaths(TownBook Book, VillageRegions Regions)
        {
            foreach (BuildingZone Lot in Lots.Lots)
            {
                if (Lot.Name == "House" && Lot.Structure != null)
                {
                    ReserveStreetFront(Lot);
                }
            }
            foreach (BuildingZone Lot in Lots.Lots)
            {
                if (Lot.Name == "House" && Lot.Structure != null)
                {
                    PlaceFrontPath(Lot.Structure, Book.Towns[Lot.Town], Regions);
                }
            }
        }

        private void ReserveStreetFront(BuildingZone Home)
        {
            LotRect Plot = Home.Rects[0];
            Vector2 Along = new Vector2(MathF.Cos(Plot.Angle), MathF.Sin(Plot.Angle));
            Vector2 Outward = new Vector2(Along.Y, -Along.X);
            foreach (BuildingZone Neighbor in Lots.Lots)
            {
                if (Neighbor == Home || Neighbor.Name != "House" || Neighbor.Town != Home.Town)
                {
                    continue;
                }
                Vector2 Offset = Neighbor.Structure.Origin - Home.Structure.Origin;
                float AcrossStreet = Vector2.Dot(Offset, Outward);
                if (AcrossStreet <= 0f || AcrossStreet >= Plot.Half.Y * 2f || MathF.Abs(Vector2.Dot(Offset, Along)) > 1f
                    || MathF.Cos(Neighbor.Rects[0].Angle - Plot.Angle) > -.999f)
                {
                    continue;
                }
                // Leave space beside the street for walking. The doorstep only needs its own width of frontage.
                float Front = AcrossStreet * .5f - RoadTile.PavedWidth * .5f - RoadTile.FrontPathWidth;
                foreach (BuildingItem Piece in Home.Structure.Buildings)
                {
                    Front = Math.Max(Front, FrontExtent(Piece, Outward));
                }
                foreach (FurnitureItem Fixture in Home.Structure.Furniture)
                {
                    Front = Math.Max(Front, FrontExtent(Fixture, Outward));
                }
                float Trim = Math.Max(0f, Plot.Half.Y - Front) * .5f;
                Plot.Center -= Outward * Trim;
                Plot.Half.Y -= Trim;
                Home.Rects[0] = Plot;
                Vector2 Landing = new Vector2(Home.Door.X, Home.Door.Y);
                float Apron = Vector2.Dot(Landing, Outward) - Front;
                if (Apron > 0f)
                {
                    Home.Rects.Add(new LotRect(Landing - Outward * (Apron * .5f), new Vector2(RoadTile.FrontPathWidth * .5f, Apron * .5f), Plot.Angle));
                }
                return;
            }
        }

        private static float FrontExtent(PlacedPiece Piece, Vector2 Outward)
        {
            Vector2 WidthAxis = new Vector2(MathF.Cos(Piece.Angle), MathF.Sin(Piece.Angle));
            Vector2 LengthAxis = new Vector2(-WidthAxis.Y, WidthAxis.X);
            return Vector2.Dot(new Vector2(Piece.Position.X, Piece.Position.Y), Outward)
                + .5f * (Piece.Width * MathF.Abs(Vector2.Dot(WidthAxis, Outward)) + Piece.Length * MathF.Abs(Vector2.Dot(LengthAxis, Outward)));
        }

        private void PlaceFrontPath(Structure Home, TownRecord Town, VillageRegions Regions)
        {
            float Angle = Home.Lot.Rects[0].Angle;
            Vector2 Outward = new Vector2(MathF.Sin(Angle), -MathF.Cos(Angle));
            Vector2 Entry = new Vector2(Home.Lot.Door.X, Home.Lot.Door.Y);
            Vector2 Start = Entry;
            FurnitureItem EntranceDoor = null;
            float NearestDoor = float.MaxValue;
            foreach (FurnitureItem Fixture in Home.Furniture)
            {
                if (Fixture.Kind != BoxKind.DoorLeaf || Fixture.Floor != 0)
                {
                    continue;
                }
                Vector2 Center = new Vector2(Fixture.Position.X, Fixture.Position.Y);
                float Distance = Vector2.DistanceSquared(Entry, Center);
                if (Distance < NearestDoor)
                {
                    NearestDoor = Distance;
                    EntranceDoor = Fixture;
                    Start = Center + Outward * (Fixture.Length * .5f + 1f);
                }
            }
            Start += Home.Origin;
            Vector2 Finish = GetPathDestination(Home, EntranceDoor, Town, Start, Outward, out bool OnStreet);
            if (Finish == Start && !OnStreet && EntranceDoor != null)
            {
                // Keep the first stride perpendicular to the frame when a diagonal would clip a jamb.
                float Depth = Math.Max(RoadTile.FrontPathWidth * .65f, Vector2.Dot(Home.Origin + Entry - Start, Outward));
                Vector2 Landing = Start + Outward * Depth;
                float Cost = float.MaxValue;
                Vector2 FirstEnd = Start;
                CheckFrontPath(Home, EntranceDoor, Start, Outward, Landing, ref Cost, ref FirstEnd);
                if (FirstEnd != Start)
                {
                    Finish = GetPathDestination(Home, EntranceDoor, Town, Landing, Outward, out OnStreet);
                    if (Finish != Landing || OnStreet)
                    {
                        PlacePathTile(Start, Landing, Regions.At(Home.Origin));
                        Start = Landing;
                    }
                    else
                    {
                        Finish = Start;
                    }
                }
            }
            if (Finish != Start)
            {
                PlacePathTile(Start, Finish, Regions.At(Home.Origin));
            }
        }

        private Vector2 GetPathDestination(Structure Home, FurnitureItem EntranceDoor, TownRecord Town, Vector2 Start, Vector2 Outward, out bool OnStreet)
        {
            OnStreet = false;
            float Reach = Math.Min(16f * PracticeMath.UnitsPerMeter, Town.Radius);
            Vector2 Finish = Start;
            float Best = Reach * Reach;
            for (int Z = Math.Max(MinChunk, ChunkOf(Start.Y - Reach)); Z <= Math.Min(MinChunk + Chunks - 1, ChunkOf(Start.Y + Reach)); Z++)
            {
                for (int X = Math.Max(MinChunk, ChunkOf(Start.X - Reach)); X <= Math.Min(MinChunk + Chunks - 1, ChunkOf(Start.X + Reach)); X++)
                {
                    Vector2 Origin = new Vector2(X * Slot.ChunkSize, Z * Slot.ChunkSize);
                    foreach (BuildingItem Road in ChunkBuildings[Pack(X, Z)])
                    {
                        if (Road.Interaction != "Paved Road" && Road.Interaction != "Dirt Road")
                        {
                            continue;
                        }
                        Vector2 Center = Origin + new Vector2(Road.Position.X, Road.Position.Y);
                        Vector2 Side = new Vector2(MathF.Cos(Road.Angle), MathF.Sin(Road.Angle));
                        Vector2 Run = new Vector2(-Side.Y, Side.X);
                        Vector2 Offset = Start - Center;
                        float Across = Math.Clamp(Vector2.Dot(Offset, Side), -Road.Width * .5f, Road.Width * .5f);
                        float HalfLength = Road.Length * .5f;
                        float Along = Math.Clamp(Vector2.Dot(Offset, Run), -HalfLength, HalfLength);
                        Vector2 Closest = Center + Across * Side + Along * Run;
                        if (Vector2.DistanceSquared(Closest, Start) < 1f)
                        {
                            OnStreet = true;
                            return Start;
                        }
                        if (Vector2.DistanceSquared(Closest, Start) >= Best)
                        {
                            continue;
                        }
                        // Carry the whole path mouth onto the street, including when approaching the end of a road tile.
                        float Inset = RoadTile.FrontPathWidth * .5f;
                        float InnerSide = Math.Max(0f, Road.Width * .5f - Inset);
                        HalfLength = Math.Max(0f, HalfLength - Inset);
                        Across = Math.Clamp(Across, -InnerSide, InnerSide);
                        Along = Math.Clamp(Along, -HalfLength, HalfLength);
                        Closest = Center + Across * Side + Along * Run;
                        CheckFrontPath(Home, EntranceDoor, Start, Outward, Closest, ref Best, ref Finish);
                        CheckFrontPath(Home, EntranceDoor, Start, Outward, Center + Across * Side + Run * HalfLength, ref Best, ref Finish);
                        CheckFrontPath(Home, EntranceDoor, Start, Outward, Center + Across * Side - Run * HalfLength, ref Best, ref Finish);
                        // A near-perpendicular approach only needs a shallow overlap on the street-facing edge.
                        Vector2 Mouth = Closest;
                        for (int M = 0; M < 4; M++)
                        {
                            Vector2 Heading = Vector2.Normalize(Mouth - Start);
                            Vector2 Shoulder = new Vector2(-Heading.Y, Heading.X) * Inset;
                            float SideRoom = Road.Width * .5f - MathF.Abs(Vector2.Dot(Shoulder, Side)) - 1f;
                            float RunRoom = Road.Length * .5f - MathF.Abs(Vector2.Dot(Shoulder, Run)) - 1f;
                            if (SideRoom < 0f || RunRoom < 0f)
                            {
                                break;
                            }
                            Vector2 Next = Center + Math.Clamp(Vector2.Dot(Offset, Side), -SideRoom, SideRoom) * Side + Math.Clamp(Vector2.Dot(Offset, Run), -RunRoom, RunRoom) * Run;
                            if (Vector2.DistanceSquared(Next, Mouth) < .01f)
                            {
                                CheckFrontPath(Home, EntranceDoor, Start, Outward, Mouth, ref Best, ref Finish);
                                break;
                            }
                            Mouth = Next;
                        }
                    }
                }
            }
            if (Finish == Start)
            {
                // A ring or a short street can open directly onto the town square.
                Vector2 Square = new Vector2(Town.X, Town.Z);
                Vector2 ToSquare = Square - Start;
                if (ToSquare.LengthSquared() > 1f)
                {
                    float SquareRadius = Math.Min(2f * PracticeMath.UnitsPerMeter, ToSquare.Length());
                    CheckFrontPath(Home, EntranceDoor, Start, Outward, Square - Vector2.Normalize(ToSquare) * SquareRadius, ref Best, ref Finish);
                }
            }
            return Finish;
        }

        private void PlacePathTile(Vector2 Start, Vector2 Finish, VillageTheme Theme)
        {
            Vector2 Midpoint = (Start + Finish) * .5f;
            int ChunkX = ChunkOf(Midpoint.X);
            int ChunkZ = ChunkOf(Midpoint.Y);
            Vector2 Local = Midpoint - new Vector2(ChunkX * Slot.ChunkSize, ChunkZ * Slot.ChunkSize);
            BuildingItem Path = RoadTile.Create(Local, Finish - Start, false, Theme);
            Path.Interaction = RoadTile.FrontPathName;
            Path.Width = RoadTile.FrontPathWidth;
            Path.Length = Vector2.Distance(Start, Finish);
            ChunkBuildings[Pack(ChunkX, ChunkZ)].Add(Path);
        }

        private void CheckFrontPath(Structure Home, FurnitureItem EntranceDoor, Vector2 Start, Vector2 Outward, Vector2 End, ref float Best, ref Vector2 Finish)
        {
            Vector2 Delta = End - Start;
            float Length = Delta.Length();
            if (Length < 1f || Length * Length >= Best || Vector2.Dot(Delta, Outward) < Length * .2f)
            {
                return;
            }
            Vector2 Direction = Delta / Length;
            float HalfWidth = RoadTile.FrontPathWidth * .5f;
            float Angle = MathF.Atan2(-Direction.X, Direction.Y);
            LotRect Path = new LotRect((Start + End) * .5f, new Vector2(HalfWidth, Length * .5f), Angle);
            BoxVolume Strip = FootprintVolume(Path);
            foreach (BuildingZone Neighbor in Lots.Lots)
            {
                if (Neighbor == Home.Lot)
                {
                    continue;
                }
                foreach (LotRect LocalPlot in Neighbor.Rects)
                {
                    LotRect Plot = LocalPlot;
                    Plot.Center += new Vector2(Convert.ToSingle(Neighbor.OriginX), Convert.ToSingle(Neighbor.OriginY));
                    if (Strip.FootprintOverlaps(FootprintVolume(Plot)))
                    {
                        return;
                    }
                }
            }
            if (!LotGroundIsClear(Path, null) || !FrontPathGradeIsClear(Start, End, Direction, HalfWidth)
                || !SiteClearsExistingPieces(Path, Path, Home.Lot.Level, EntranceDoor))
            {
                return;
            }
            Best = Delta.LengthSquared();
            Finish = End;
        }

        private bool FrontPathGradeIsClear(Vector2 Start, Vector2 End, Vector2 Direction, float HalfWidth)
        {
            Vector2 Side = new Vector2(-Direction.Y, Direction.X) * HalfWidth;
            int Steps = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(Start, End) / (Slot.Spacing * .5f))));
            float Run = Vector2.Distance(Start, End) / Steps;
            for (int E = -1; E <= 1; E++)
            {
                Vector2 Edge = Start + E * Side;
                float Previous = SampleWorld(Edge.X, Edge.Y);
                for (int S = 0; S <= Steps; S++)
                {
                    Vector2 Point = Edge + Direction * (Run * S);
                    float Ground = SampleWorld(Point.X, Point.Y);
                    if (UnderWater(Point) || MathF.Abs(Ground - Previous) > Run * .4f)
                    {
                        return false;
                    }
                    Previous = Ground;
                }
            }
            return true;
        }

        private void PopulateTownHomes(TownBook Book, VillageRegions Regions, int[] ArrayPlannedResidents, Vector2[] ArrayStreetDirections, Vector2[] ArrayWells)
        {
            for (int T = 0; T < Book.Towns.Count; T++)
            {
                TownRecord Town = Book.Towns[T];
                int Population = ArrayPlannedResidents[T];
                List<FurnitureItem> ListBeds = new List<FurnitureItem>();
                foreach (Structure Home in Structures.Structures)
                {
                    if (Home.Lot != null && Home.Lot.Town == T && Home.Lot.Name == "House")
                    {
                        CollectHomeBeds(Home, ListBeds);
                    }
                }
                if (ListBeds.Count < Population)
                {
                    PlaceMissingHomes(Town, T, Regions, Population, ListBeds);
                }
                for (int R = 0; R < Population && R < ListBeds.Count; R++)
                {
                    Vector2 Along = ArrayStreetDirections[T];
                    Vector2 Spawn = ArrayWells[T] + Along * 40f;
                    string Name = StarterAt(T);
                    if (R > 0)
                    {
                        int Neighbor = R - 1;
                        float Distance = 52f + (Neighbor / 2) * 44f;
                        if (Neighbor % 2 != 0)
                        {
                            Distance = -Distance;
                        }
                        Spawn = new Vector2(Town.X, Town.Z) + Along * Distance;
                        Name = TownBook.NeighborName(Hash(Seed, T * 19 + Neighbor + 3));
                    }
                    TownPerson Resident = Book.Admit(Name, T, Spawn.X, Spawn.Y, R == 0);
                    FurnitureItem Bed = ListBeds[R];
                    Resident.HomeLotId = Bed.Structure.Lot.Id;
                    Resident.HomeBedPosition = Bed.Position;
                }
            }
        }

        private static void CollectHomeBeds(Structure Home, List<FurnitureItem> ListBeds)
        {
            foreach (FurnitureItem Fixture in Home.Furniture)
            {
                if (FurnitureUse.IsBed(Fixture) && Fixture.Interaction != "Tent")
                {
                    ListBeds.Add(Fixture);
                }
            }
        }

        private void PlaceMissingHomes(TownRecord Town, int TownIndex, VillageRegions Regions, int Residents, List<FurnitureItem> ListBeds)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Square = new Vector2(Town.X, Town.Z);
            VillageTheme Theme = Regions.At(Square);
            Vector2 Half = new Vector2(3.75f, 4f) * Meter;
            float StartAngle = (Hash(Seed, TownIndex) % 360) * MathHelper.Pi / 180f;
            float Limit = Town.Radius + HouseSpacing;
            for (float Radius = 7f * Meter; Radius <= Limit; Radius += 2f * Meter)
            {
                for (int D = 0; D < 24; D++)
                {
                    float Face = StartAngle + D * MathHelper.TwoPi / 24f;
                    Vector2 Inward = new Vector2(-MathF.Sin(Face), MathF.Cos(Face));
                    Vector2 Site = Square + Inward * Radius;
                    LotRect Plot = new LotRect(Site, Half, Face);
                    LotRect Verge = new LotRect(Site, Half + new Vector2(RoadTile.DirtWidth * .5f), Face);
                    if (!LotInRegion(Regions, Theme, Site, Half, Face) || !LotGroundIsClear(Plot, SampleWorld(Site.X, Site.Y))
                        || !RoadsideSpaceIsClear(Plot, Verge, RoadRibbon.GeneratedRoutes, null) || !RoadLegIsClear(Square, Site - Inward * Half.Y))
                    {
                        continue;
                    }
                    Structure Home = StakeRoadsideLandmark("House", Site, Vector2.Zero, Half, Face, Site - Inward * Half.Y);
                    Home.Lot.Town = TownIndex;
                    Home.Lot.Public = false;
                    PlaceHouse(Site, Face, Home, Hash(Seed, Home.Lot.Id), false, Theme, Residents - ListBeds.Count);
                    CollectHomeBeds(Home, ListBeds);
                    Town.Radius = Math.Max(Town.Radius, Radius);
                    if (ListBeds.Count >= Residents)
                    {
                        return;
                    }
                }
            }
        }

        private static bool BroadFrontFits(LotRect Lot, List<Vector2> ListSites, int HomeIndex)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            float HalfWidth = CottageLayout.BroadPadHalfWidth * Meter;
            float FrontReach = (0.8f - CottageLayout.BroadFront) * Meter;
            float RearReach = (CottageLayout.BroadCenterZ + CottageLayout.BroadPadHalfDepth) * Meter;
            if (Lot.Half.X < HalfWidth || Lot.Half.Y < MathF.Max(FrontReach, RearReach))
            {
                return false;
            }

            // Keep the entire roof, pad and street approach on this site's side of each midpoint.
            Vector2 Along = new Vector2(MathF.Cos(Lot.Angle), MathF.Sin(Lot.Angle));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            for (int S = 0; S < ListSites.Count; S++)
            {
                if (S == HomeIndex)
                {
                    continue;
                }
                Vector2 Offset = ListSites[S] - ListSites[HomeIndex];
                float Depth = Vector2.Dot(Offset, Inward);
                float Reach = HalfWidth * MathF.Abs(Vector2.Dot(Offset, Along)) + MathF.Max(Depth * RearReach, -Depth * FrontReach);
                if (2f * Reach >= Offset.LengthSquared())
                {
                    return false;
                }
            }
            return true;
        }

        void PlaceHouse(Vector2 Spot, float Face, Structure Owner, int Salt, bool RoomForWideHouse, VillageTheme Theme, int Beds = 1)
        {
            if (Theme == VillageTheme.Demonic)
            {
                if (RoomForWideHouse && Salt % 3 != 0)
                {
                    SlateHouseLayout Slate = new SlateHouseLayout();
                    if (Slate.Build())
                    {
                        Vector2 Entry = new Vector2(SlateHouseLayout.EntranceX, SlateHouseLayout.EntranceZ);
                        PlaceHome(Owner, Face, Salt, SlateHouseLayout.PadCenter, SlateHouseLayout.PadHalf, Entry, Slate.Buildings, Slate.Furniture, Theme);
                        return;
                    }
                }

                DemonicCottageLayout Cottage = new DemonicCottageLayout();
                if (Cottage.Build())
                {
                    Vector2 Entry = new Vector2(DemonicCottageLayout.EntranceX, DemonicCottageLayout.EntranceZ);
                    PlaceHome(Owner, Face, Salt, DemonicCottageLayout.PadCenter, DemonicCottageLayout.PadHalf, Entry, Cottage.Buildings, Cottage.Furniture, Theme);
                    return;
                }
            }
            else if (Theme == VillageTheme.Tavern)
            {
                InnLayout Home = new InnLayout(true);
                if (Home.Build(Beds))
                {
                    PlaceHome(Owner, Face, Salt, Vector2.Zero, new Vector2(InnLayout.HalfWidth + 0.25f, 2.95f), new Vector2(0f, InnLayout.Front - 0.6f),
                        Home.Buildings, Home.Furniture, Theme);
                    return;
                }
            }
            else
            {
                if (RoomForWideHouse)
                {
                    CottageLayout Broad = new CottageLayout();
                    if (Broad.BuildBroadFront())
                    {
                        Vector2 Pad = new Vector2(CottageLayout.BroadPadHalfWidth, CottageLayout.BroadPadHalfDepth);
                        PlaceHome(Owner, Face, Salt, new Vector2(0f, CottageLayout.BroadCenterZ), Pad, new Vector2(0f, CottageLayout.BroadFront - .8f), Broad.Buildings, Broad.Furniture, Theme);
                        return;
                    }
                }
                if ((Salt & 1) == 0)
                {
                    AbandonedHouseLayout Plaster = new AbandonedHouseLayout();
                    if (Plaster.Build())
                    {
                        Vector2 Entry = new Vector2(AbandonedHouseLayout.EntranceX, AbandonedHouseLayout.EntranceZ);
                        PlaceHome(Owner, Face, Salt, AbandonedHouseLayout.PadCenter, AbandonedHouseLayout.PadHalf, Entry, Plaster.Buildings, Plaster.Furniture, Theme);
                        return;
                    }
                }

                CottageLayout Timber = new CottageLayout((Salt & 2) == 0);
                if (Timber.Build())
                {
                    Vector2 Entry = new Vector2(Timber.EntranceX, CottageLayout.Front - 0.8f);
                    PlaceHome(Owner, Face, Salt, new Vector2(0f, 0.6f), new Vector2(2.95f, 3.2f), Entry, Timber.Buildings, Timber.Furniture, Theme);
                    return;
                }
            }

            string Root = Path.Combine(WorldSlot.ModelsRoot(), "House Parts");
            bool DoorLeft = (Salt & 1) == 0;
            float DoorX = -3.2f;
            float WindowX = 0f;
            if (!DoorLeft)
            {
                DoorX = 0f;
                WindowX = -3.2f;
            }

            float ChimneyX = 1.6f;
            if ((Salt & 2) == 0)
            {
                ChimneyX = -1.6f;
            }

            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Floor.glb"), Vector3.Zero, new Vector3(-3.04f, -0.34f, -4f), new Vector3(3.04f, 0f, 0f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Ceiling.glb"), Vector3.Zero, new Vector3(-3.1f, 2.85f, -3.59f), new Vector3(3.1f, 3.05f, -0.41f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall Door.glb"), new Vector3(DoorX, 0f, 0f), new Vector3(0f, 0f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), 0f, BuildingKind.Door);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall Window.glb"), new Vector3(WindowX, 0f, 0f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 3.2.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 3.2.glb"), new Vector3(0f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(3.2f, 3.22f, 0.05f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 4.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(0f, 0.38f, -0.45f), new Vector3(4f, 3.22f, 0.05f), MathHelper.PiOver2, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Wall 4.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(0f, 0.38f, -0.45f), new Vector3(4f, 3.22f, 0.05f), -MathHelper.PiOver2, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation Door.glb"), new Vector3(DoorX, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.34f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(WindowX, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 3.2.glb"), new Vector3(0f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(3.2f, 0.37f, 0.02f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 4.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(0f, -0.8f, -0.34f), new Vector3(4f, 0.37f, 0.02f), MathHelper.PiOver2, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Foundation 4.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(0f, -0.8f, -0.34f), new Vector3(4f, 0.37f, 0.02f), -MathHelper.PiOver2, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(-3.2f, 0f, 0f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(3.2f, 0f, 0f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(-3.2f, 0f, -4f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Post.glb"), new Vector3(3.2f, 0f, -4f), new Vector3(-0.27f, -0.8f, -0.27f), new Vector3(0.27f, 3.18f, 0.27f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Gable.glb"), Vector3.Zero, new Vector3(-3.2f, 2.88f, -0.38f), new Vector3(3.2f, 5.68f, 0.04f), 0f, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Gable.glb"), new Vector3(0f, 0f, -4f), new Vector3(-3.2f, 2.88f, -0.38f), new Vector3(3.2f, 5.68f, 0.04f), MathHelper.Pi, BuildingKind.Wall);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof.glb"), Vector3.Zero, new Vector3(-3.77f, 2.68f, -4f), new Vector3(3.77f, 6.02f, 0f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof End.glb"), Vector3.Zero, new Vector3(-3.83f, 2.68f, -0.59f), new Vector3(3.83f, 6.02f, 0.05f), 0f, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Roof End.glb"), new Vector3(0f, 0f, -4f), new Vector3(-3.83f, 2.68f, -0.59f), new Vector3(3.83f, 6.02f, 0.05f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Door.glb"), new Vector3(DoorX + 1.6f, 0f, 0.05f), new Vector3(-0.77f, 0f, -0.1f), new Vector3(0.77f, 2.55f, 0.21f), MathHelper.Pi, BuildingKind.Door);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Window.glb"), new Vector3(WindowX + 1.6f, 1f, 0f), new Vector3(-0.73f, 0.03f, -0.3f), new Vector3(0.73f, 1.65f, 0.13f), MathHelper.Pi, BuildingKind.Window);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Awning.glb"), new Vector3(0f, 2.55f, 0.05f), new Vector3(-2.05f, 0f, -1.76f), new Vector3(2.05f, 1.41f, 0.16f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Sign.glb"), new Vector3(DoorX + 2.7f, 1.8f, 0.2f), new Vector3(-0.08f, 0f, -1.04f), new Vector3(0.08f, 0.8f, 0.14f), MathHelper.Pi, BuildingKind.Floor);
            PlacePart(Spot, Face, Owner, Path.Combine(Root, "Chimney.glb"), new Vector3(ChimneyX, 4.3f, -2f), new Vector3(-0.46f, 0f, -0.46f), new Vector3(0.46f, 1.75f, 0.46f), 0f, BuildingKind.Floor);
        }

        void PlaceHome(Structure Owner, float Face, int Salt, Vector2 PadCenter, Vector2 PadHalf, Vector2 Entrance, List<BuildingItem> Buildings, List<FurnitureItem> Furniture, VillageTheme Theme)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector2 Spot = Owner.Origin;
            Vector2 Along = new Vector2(MathF.Cos(Face), MathF.Sin(Face));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Vector2 Entry = Spot + (Along * Entrance.X + Inward * Entrance.Y) * Meter;
            Vector2 Center = Spot + (Along * PadCenter.X + Inward * PadCenter.Y) * Meter;
            FlattenLot(new LotRect(Center, PadHalf * Meter, Face), Owner.Lot.Level);
            Owner.Lot.SetDoor(Entry.X, Entry.Y, Owner.Lot.Level);

            foreach (BuildingItem Building in Buildings)
            {
                PlaceLandmarkPiece(Building, Owner, Along, Inward, Face, Owner.Lot.Level);
            }

            foreach (FurnitureItem Fixture in Furniture)
            {
                PlaceLandmarkPiece(Fixture, Owner, Along, Inward, Face, Owner.Lot.Level);
            }

            if (Salt % 4 != 0)
            {
                VillageProp Prop = VillageProps.Yard(Theme, Salt / 7);
                Vector3 Dimensions = Prop.Bounds.Max - Prop.Bounds.Min;
                float LocalZ = PadCenter.Y + PadHalf.Y + 0.16f + Dimensions.Z * 0.5f;
                float LocalX = 1.7f;
                if ((Salt & 1) == 0)
                {
                    LocalX = -LocalX;
                }
                Vector2 Yard = Spot + (Along * LocalX + Inward * LocalZ) * Meter;
                if (LocalZ + Dimensions.Z * 0.5f < 5.5f)
                {
                    PlaceVillageYardProp(Owner, Prop, Face, Yard);
                }
            }
        }

        void PlaceVillageYardProp(Structure Owner, VillageProp Prop, float Angle, Vector2 At)
        {
            if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Prop.Model)))
            {
                return;
            }

            const float Meter = PracticeMath.UnitsPerMeter;
            Vector3 Size = Prop.Bounds.Max - Prop.Bounds.Min;
            LotRect Plot = new LotRect(At, new Vector2(Size.X, Size.Z) * (Meter * 0.5f), Angle + Prop.Angle);
            float Ground = SampleWorld(At.X, At.Y);
            if (!LotGroundIsClear(Plot, Ground))
            {
                return;
            }

            float CornerReach = Plot.Half.Length();
            if (Math.Abs(SampleWorld(At.X - CornerReach, At.Y) - SampleWorld(At.X + CornerReach, At.Y)) > 0.20f * Meter
                || Math.Abs(SampleWorld(At.X, At.Y - CornerReach) - SampleWorld(At.X, At.Y + CornerReach)) > 0.20f * Meter)
            {
                return;
            }

            float Yaw = Angle + Prop.Angle;
            Vector3 Middle = (Prop.Bounds.Min + Prop.Bounds.Max) * 0.5f;
            Vector2 Offset = (At - Owner.Origin) / Meter;
            float C = MathF.Cos(Yaw);
            float S = MathF.Sin(Yaw);
            Vector3 Pivot = new Vector3(Offset.X - Middle.X * C + Middle.Z * S, Ground / Meter - Prop.Bounds.Min.Y, Offset.Y - Middle.X * S - Middle.Z * C);
            FurnitureItem Fixture = new FurnitureItem();
            Fixture.Kind = BoxKind.SmallCube;
            Fixture.FitModel(Prop.Model, Pivot, Prop.Bounds.Min, Prop.Bounds.Max, Yaw, new Vector3(0.59f, 0.52f, 0.45f));
            Structures.Add(Owner, Fixture);
        }

        void PlacePart(Vector2 Spot, float Face, Structure Owner, string Model, Vector3 Origin, Vector3 Min, Vector3 Max, float Turn, BuildingKind Kind)
        {
            Vector3 Center = (Min + Max) * 0.5f;
            Vector3 Size = Max - Min;
            if (Size.Y < 0.01f)
            {
                return;
            }

            float Cos = (float)Math.Cos(Turn);
            float Sin = (float)Math.Sin(Turn);
            float HouseX = Origin.X + Center.X * Cos - Center.Z * Sin;
            float HouseZ = Origin.Z + Center.X * Sin + Center.Z * Cos;
            Vector2 Step = HousePoint(HouseX, HouseZ, Face);
            float Scale = PracticeMath.UnitsPerMeter;
            PlaceModel(Spot + Step * Scale, Model, Size.Y, Size.Y * Scale, Face + MathHelper.Pi + Turn, Owner, new Vector3(-Center.X, -Min.Y, -Center.Z), Kind, Size.X * Scale, Size.Z * Scale, (Origin.Y + Min.Y) * Scale);
        }

        static Vector2 HousePoint(float X, float Z, float Face)
        {
            float Sin = (float)Math.Sin(Face);
            float Cos = (float)Math.Cos(Face);
            return new Vector2(Z * Sin - X * Cos, -X * Sin - Z * Cos);
        }

        void PaintRoad(Vector2 From, Vector2 To, float Width, Color Ink)
        {
            Vector2 Run = To - From;
            float LengthSquared = Run.LengthSquared();
            if (LengthSquared <= 0f)
            {
                return;
            }
            float Radius = Width * 0.5f;
            float Reach = Radius + Slot.Spacing * 0.5f;
            int Left = FromWorld(Math.Min(From.X, To.X) - Reach);
            int Right = FromWorld(Math.Max(From.X, To.X) + Reach);
            int Top = FromWorld(Math.Min(From.Y, To.Y) - Reach);
            int Bottom = FromWorld(Math.Max(From.Y, To.Y) + Reach);
            for (int Z = Top; Z <= Bottom; Z++)
            {
                for (int X = Left; X <= Right; X++)
                {
                    Vector2 Site = new Vector2(ToWorld(X), ToWorld(Z));
                    float Along = Math.Clamp(Vector2.Dot(Site - From, Run) / LengthSquared, 0f, 1f);
                    float Distance = Vector2.Distance(Site, From + Run * Along);
                    if (Distance < Reach)
                    {
                        int Pixel = Z * Global + X;
                        Picture[Pixel] = Color.Lerp(Picture[Pixel], Ink, Math.Min(1f, (Reach - Distance) / Slot.Spacing));
                    }
                }
            }
        }

        float TownKeep(int Houses, int Works)
        {
            const float Verge = 106f;
            if (Houses < 5)
            {
                return HouseSpacing / (2f * MathF.Sin(MathHelper.Pi / (Houses + Works))) + RoadTile.PavedWidth + Verge;
            }

            float End = ((Houses + 1) / 2 - 1) * 0.5f * HouseSpacing;
            if (Works > 0)
            {
                End += HouseSpacing * 0.5f + 64f;
            }
            return new Vector2(End, StreetGap).Length() + Verge;
        }

        void GradePublicEntrance(Vector2 Site, Vector2 Inward, float Face, Vector2 HalfMeters, float Level)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            const float HalfExtension = 0.6f * Meter;
            LotRect Foundation = new LotRect(Site - Inward * HalfExtension, HalfMeters * Meter + new Vector2(0f, HalfExtension), Face);
            float Blend = Math.Max(Slot.Spacing, Meter * 1.5f);
            GradePad(Foundation.Center.X, Foundation.Center.Y, 0f, Blend, Foundation.Half.Length() + Blend, Foundation, Level);
        }

        void FlattenLot(LotRect Footprint, float Height)
        {
            float Blend = Math.Min(Slot.Spacing, PracticeMath.UnitsPerMeter);
            GradePad(Footprint.Center.X, Footprint.Center.Y, 0f, Blend, Footprint.Half.Length() + Blend, Footprint, Height);
        }

        void FlattenPad(float WorldX, float WorldY, float Hard, float Soft)
        {
            Hard = Math.Max(Hard, Slot.Spacing);
            Soft = Math.Max(Soft, Hard + Slot.Spacing);
            if (Soft < Hard + 1f)
            {
                Soft = Hard + 1f;
            }

            GradePad(WorldX, WorldY, Hard, Soft, Soft, null, Heights[FromWorld(WorldX), FromWorld(WorldY)]);
        }

        void GradePad(float WorldX, float WorldY, float Hard, float Soft, float Radius, LotRect? Footprint, float Height)
        {
            int CX = FromWorld(WorldX);
            int CZ = FromWorld(WorldY);
            int Reach = Math.Max(1, (int)Math.Ceiling(Radius / Slot.Spacing));
            for (int D = -Reach; D <= Reach; D++)
            {
                for (int I = -Reach; I <= Reach; I++)
                {
                    int NX = CX + I;
                    int NZ = CZ + D;
                    if (NX < 0 || NZ < 0 || NX >= Global || NZ >= Global)
                    {
                        continue;
                    }

                    float Dist = (float)Math.Sqrt(I * I + D * D) * Slot.Spacing;
                    if (Footprint.HasValue)
                    {
                        Dist = Footprint.Value.SignedDistance(ToWorld(NX), ToWorld(NZ));
                    }
                    if (Dist > Soft || HoldsBank(NX, NZ) || SupportsCrossing(ToWorld(NX), ToWorld(NZ)))
                    {
                        continue;
                    }

                    float GradedHeight = Height;
                    if (Dist > Hard)
                    {
                        float T = (Dist - Hard) / (Soft - Hard);
                        float Weight = (1f - T) * (1f - T);
                        GradedHeight = MathHelper.Lerp(Heights[NX, NZ], Height, Weight);
                    }
                    // Grading a neighboring lot must keep an existing dry road above the ocean.
                    if (GradedHeight > Ocean.Level || Heights[NX, NZ] <= Ocean.Level)
                    {
                        Heights[NX, NZ] = GradedHeight;
                    }
                }
            }
        }

    }
}
