using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class CharacterJourney
    {
        public static bool QueueWalk(PlayerCharacter Character, Vector3 Spot, MapInfo Chunk)
        {
            List<AutomatedAction> ListSteps = GetWalkSteps(Character, Spot, Chunk);
            if (ListSteps.Count == 0)
            {
                return false;
            }
            Character.Orders.GiveOrder("Move", ListSteps);
            return true;
        }

        internal static List<AutomatedAction> GetWalkSteps(PlayerCharacter Character, Vector3 Spot, MapInfo Chunk)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (Character == null || Chunk == null)
            {
                return ListSteps;
            }

            if (!AppendTravelSteps(Character, Chunk, Spot, ListSteps))
            {
                ListSteps.Clear();
            }

            return ListSteps;
        }

        public static bool AppendTravelSteps(PlayerCharacter Character, MapInfo Map, Vector3 Spot, List<AutomatedAction> ListSteps, IList<NavCut> ListCuts = null, PlacedPiece Ignore = null, bool ReportFailure = true)
        {
            if (Map == null)
            {
                if (ReportFailure)
                {
                    Character.Logs.AddLog("Could not reach the interaction: its destination chunk is unavailable.");
                }
                return false;
            }

            MapInfo Home = Character.SharedMapContex.CurrentMapInfo;
            if (Home == Map && GroundController.IsAtGroundDestination(Character.Position, Spot, 0.1f))
            {
                return true;
            }

            List<PathSegment> ListDungeonWay = WorldStream.DungeonPlaces.GetWay(Character, Map, Spot);
            if (ListDungeonWay.Count > 0)
            {
                ListSteps.Add(new FollowPath(Character, ListDungeonWay, Home));
                return true;
            }

            if (Ignore != null && Ignore.Floor > 0 && Home != null && ListCuts == null)
            {
                Vector3 FromFloor = ChunkOrigin.Rebase(Character.Position, Home, Map);
                List<PathSegment> ListRaisedRoute = LocalPathQuery.FindRaisedFloor(Map, FromFloor, Spot, Character.Movement.Body, Ignore);
                if (ListRaisedRoute.Count > 0)
                {
                    ListSteps.Add(new FollowPath(Character, ListRaisedRoute, Map));
                    return true;
                }
                if (Math.Abs(FromFloor.Z - Spot.Z) > NavMeshLimits.AgentMaxClimb && Math.Abs(Home.ChunkX - Map.ChunkX) <= 1 && Math.Abs(Home.ChunkZ - Map.ChunkZ) <= 1)
                {
                    List<PathSegment> ListConnected = FindRoute(Map, FromFloor, Spot, Character, null, Ignore);
                    if (ListConnected.Count > 0)
                    {
                        ListSteps.Add(new FollowPath(Character, ListConnected, Map));
                        return true;
                    }
                    return BuiltDoor.AppendPassage(Character, Map, Spot, null, ListSteps);
                }
            }

            if (Home == null || Home == Map)
            {
                List<PathSegment> ListHere = FindRoute(Map, Character.Position, Spot, Character, ListCuts, Ignore);
                if (ListHere.Count == 0)
                {
                    if (Ignore == null && Home == Map && BuiltDoor.AppendPassage(Character, Map, Spot, ListCuts, ListSteps))
                    {
                        return true;
                    }
                    if (ReportFailure)
                    {
                        Character.Logs.AddLog("Could not reach the interaction: no local route.");
                    }
                    return false;
                }

                ListSteps.Add(new FollowPath(Character, ListHere) { Frame = Map });
                return true;
            }

            // A gate on the next chunk, or on ground the cursor calls a different map, is still one walk.
            // Border hops aim at the middle of a chunk edge, so a corner crossing runs the long way around.
            if (AppendStraightGroundJourney(Character, Home, Map, Spot, ListSteps, ListCuts, Ignore))
            {
                return true;
            }

            if (Math.Abs(Home.ChunkX - Map.ChunkX) <= 1 && Math.Abs(Home.ChunkZ - Map.ChunkZ) <= 1 && BuiltDoor.AppendPassage(Character, Map, Spot, ListCuts, ListSteps))
            {
                return true;
            }

            BuildingZone Shared = BuildingZones.Shared(Home, Character.Position.X, Character.Position.Y, Map, Spot.X, Spot.Y);
            List<ChunkHop> ListHops;
            if (Shared == null)
            {
                ListHops = new InterMapMovementAlgorithm().FindOpenBorders(Home, Map);
            }
            else
            {
                ListHops = BuildingZones.Walk(Shared, Home, Map);
            }
            if (ListHops.Count == 0)
            {
                if (RoadTrip.Try(Character, Map, Spot, ListSteps, ListCuts, Ignore))
                {
                    return true;
                }

                if (ReportFailure)

                {

                    Character.Logs.AddLog("Could not reach the interaction: no route between chunks.");

                }
                return false;
            }

            if (AppendContinuousTerrainJourney(Character, ListHops, Spot, Map, ListSteps, ListCuts, Ignore))
            {
                return true;
            }

            Vector3 From = Character.Position;
            MapInfo Leg = Home;
            for (int H = 0; H < ListHops.Count; H++)
            {
                ChunkHop Hop = ListHops[H];
                if (Hop.FromChunk != Leg)
                {
                    Hop = Hop.Reversed();
                }

                Vector3 Exit = Hop.FromPosition;
                Vector3 SelectedTo;

                if (Hop.IsPortal)
                {
                    SelectedTo = Exit;
                }
                else
                {
                    SelectedTo = GetPointInsideChunk(Leg, Exit);
                }

                List<PathSegment> ListToEdge = FindRoute(Leg, From, SelectedTo, Character, null);
                if (ListToEdge.Count == 0 && !GroundController.IsAtGroundDestination(From, SelectedTo, 0.1f))
                {
                    if (ReportFailure)
                    {
                        Character.Logs.AddLog("Could not reach the interaction: no route to the chunk border.");
                    }
                    return false;
                }

                if (ListToEdge.Count > 0)
                {
                    if (!Hop.IsPortal)
                    {
                        StampBorder(ListToEdge, Exit);
                    }

                    ListSteps.Add(new FollowPath(Character, ListToEdge) { Frame = Leg });
                }

                if (Hop.IsPortal)
                {
                    ListSteps.Add(new CrossPortalAction(Character, Hop.Copy()));
                }
                else
                {
                    ListSteps.Add(new BorderCrossAction(Character, Hop.Copy()));
                }

                if (Hop.IsPortal)
                {
                    From = Hop.ToPosition;
                }
                else
                {
                    From = GetPointInsideChunk(Hop.ToChunk, Hop.ToPosition);
                }
                Leg = Hop.ToChunk;
            }

            List<PathSegment> ListToSpot = FindRoute(Map, From, Spot, Character, ListCuts, Ignore);
            if (ListToSpot.Count == 0)
            {
                if (GroundController.IsAtGroundDestination(From, Spot, 0.1f))
                {
                    return true;
                }
                if (ReportFailure)
                {
                    Character.Logs.AddLog("Could not reach the interaction: no route from the arrival point.");
                }
                return false;
            }

            ListSteps.Add(new FollowPath(Character, ListToSpot) { Frame = Map });
            return true;
        }

        public static bool AppendChunkJourney(PlayerCharacter Character, List<ChunkHop> ListHops, Vector3 Spot, MapInfo GoalMap, List<AutomatedAction> ListSteps)
        {
            if (Character == null || ListHops == null || ListSteps == null || ListHops.Count == 0)
            {
                return false;
            }

            MapInfo Home = Character.SharedMapContex.CurrentMapInfo;
            if (AppendContinuousTerrainJourney(Character, ListHops, Spot, GoalMap, ListSteps, null, null))
            {
                return true;
            }

            Vector3 From = Character.Position;
            MapInfo Leg = Home;
            for (int H = 0; H < ListHops.Count; H++)
            {
                ChunkHop Hop = ListHops[H];
                if (Hop == null)
                {
                    return false;
                }

                if (Hop.FromChunk != Leg && Hop.ToChunk == Leg)
                {
                    Hop = Hop.Reversed();
                }

                if (Hop.IsPortal)
                {
                    List<PathSegment> ListToPortal = FindRoute(Leg, From, Hop.FromPosition, Character, null);
                    // Abstract links through unloaded areas have no local navigation geometry to validate yet.
                    if (ListToPortal.Count == 0 && (Leg.Heights != null || Leg.MapMapContainer != null && Leg.MapMapContainer.ActiveMap != null)
                        && !GroundController.IsAtGroundDestination(From, Hop.FromPosition, 0.1f))
                    {
                        return false;
                    }
                    if (ListToPortal.Count > 0)
                    {
                        ListSteps.Add(new FollowPath(Character, ListToPortal) { Frame = Leg });
                    }

                    ListSteps.Add(new CrossPortalAction(Character, Hop.Copy()));
                    From = Hop.ToPosition;
                    Leg = Hop.ToChunk;
                    continue;
                }

                Vector3 Exit = Hop.FromPosition;
                List<PathSegment> ListToEdge = FindRoute(Leg, From, GetPointInsideChunk(Leg, Exit), Character, null);
                if (ListToEdge.Count == 0 && !GroundController.IsAtGroundDestination(From, GetPointInsideChunk(Leg, Exit), 0.1f))
                {
                    return false;
                }

                if (ListToEdge.Count > 0)
                {
                    StampBorder(ListToEdge, Exit);
                    ListSteps.Add(new FollowPath(Character, ListToEdge) { Frame = Leg });
                }
                ListSteps.Add(new BorderCrossAction(Character, Hop.Copy()));
                From = GetPointInsideChunk(Hop.ToChunk, Hop.ToPosition);
                Leg = Hop.ToChunk;
            }

            MapInfo SpotChunk;

            if (GoalMap != null)
            {
                SpotChunk = GoalMap;
            }
            else
            {
                SpotChunk = Leg;
            }
            List<PathSegment> ListToSpot = FindRoute(SpotChunk, From, Spot, Character, null);
            if (ListToSpot.Count == 0)
            {
                if ((SpotChunk == null || SpotChunk.MapMapContainer == null || SpotChunk.MapMapContainer.ActiveMap == null) && (SpotChunk == null || SpotChunk.Heights == null))
                {
                    return true;
                }

                return GroundController.IsAtGroundDestination(From, Spot, 0.1f);
            }

            ListSteps.Add(new FollowPath(Character, ListToSpot) { Frame = SpotChunk });
            return true;
        }

        static bool AppendStraightGroundJourney(PlayerCharacter Character, MapInfo Home, MapInfo Goal, Vector3 Spot, List<AutomatedAction> ListSteps, IList<NavCut> ListCuts, PlacedPiece Ignore)
        {
            if (ChunkCross.Maps == null)
            {
                return false;
            }

            Vector3 FromWorld = WorldPoint(Home, Character.Position);
            Vector3 ToWorld = WorldPoint(Goal, Spot);
            MapInfo Feet = ChunkCross.At(FromWorld.X, FromWorld.Y);
            MapInfo There = ChunkCross.At(ToWorld.X, ToWorld.Y);
            if (Feet == null || There == null || Feet.Heights == null || There.Heights == null)
            {
                return false;
            }

            if (Feet.Kind != GroundKind.Heightmap || There.Kind != GroundKind.Heightmap)
            {
                return false;
            }

            if (!ChunkCross.Maps.Contains(Feet) || !ChunkCross.Maps.Contains(There))
            {
                return false;
            }

            if (Feet != Home)
            {
                ChunkCross.Settle(Character, FromWorld.X, FromWorld.Y, Character.Position.Z);
                Home = Character.SharedMapContex.CurrentMapInfo;
                if (Home == null)
                {
                    Home = Feet;
                }
            }

            float OriginX;
            if (Home.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = Home.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Home.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = Home.MapMapContainer.OffsetY;
            }
            Vector3 Target = new Vector3(ToWorld.X - OriginX, ToWorld.Y - OriginY, Spot.Z);
            List<PathSegment> ListPath = LocalPathQuery.Find(Home, Character.Position, Target, Character.Movement.Body, RouteStyle.Direct, false, ListCuts, null, null, null, Ignore, ChunkCross.Maps, RoadTravel.Preference(Character));
            if (ListPath.Count == 0)
            {
                return false;
            }

            ListSteps.Add(new FollowPath(Character, ListPath, Home));
            return true;
        }

        static Vector3 WorldPoint(MapInfo Chunk, Vector3 Local)
        {
            float OriginX;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = Chunk.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = Chunk.MapMapContainer.OffsetY;
            }
            return new Vector3(OriginX + Local.X, OriginY + Local.Y, Local.Z);
        }

        static bool AppendContinuousTerrainJourney(PlayerCharacter Character, List<ChunkHop> ListHops, Vector3 Spot, MapInfo Goal, List<AutomatedAction> ListSteps, IList<NavCut> ListCuts, PlacedPiece Ignore)
        {
            MapInfo Home = Character.SharedMapContex.CurrentMapInfo;
            if ((Home == null || Home.Heights == null) || Home.Kind != GroundKind.Heightmap || ChunkCross.Maps == null)
            {
                return false;
            }

            List<MapInfo> ListChunks = new List<MapInfo>
            { Home };
            MapInfo Leg = Home;
            foreach (ChunkHop ActiveHop in ListHops)
            {
                if (ActiveHop == null || ActiveHop.IsPortal)
                {
                    return false;
                }

                MapInfo Next;
                if (ActiveHop.FromChunk == Leg)
                {
                    Next = ActiveHop.ToChunk;
                }
                else
 if (ActiveHop.ToChunk == Leg)
                    {
                        Next = ActiveHop.FromChunk;
                    }
                    else
                    {
                        Next = null;
                    }
                if ((Next == null || Next.Heights == null) || Next.Kind != GroundKind.Heightmap || !ChunkCross.Maps.Contains(Next))
                {
                    return false;
                }

                if (!ListChunks.Contains(Next))
                {
                    ListChunks.Add(Next);
                }

                Leg = Next;
            }

            if (Leg != Goal || !ChunkCross.Maps.Contains(Home))
            {
                return false;
            }

            Vector3 Target = ChunkOrigin.Rebase(Spot, Goal, Home);
            List<NavCut> ListLocalCuts = null;
            if (ListCuts != null)
            {
                ListLocalCuts = new List<NavCut>();
                foreach (NavCut ActiveCut in ListCuts)
                {
                    ListLocalCuts.Add(new NavCut {
                        Center = ChunkOrigin.Rebase(ActiveCut.Center, Goal, Home),
                        Radius = ActiveCut.Radius,
                    });
                }
            }

            List<PathSegment> ListPath = LocalPathQuery.Find(Home, Character.Position, Target, Character.Movement.Body, RouteStyle.Direct, false, ListLocalCuts, null, null, null, Ignore, ListChunks, RoadTravel.Preference(Character));
            if (ListPath.Count == 0)
            {
                return false;
            }

            ListSteps.Add(new FollowPath(Character, ListPath, Home));
            return true;
        }

        static void StampBorder(List<PathSegment> Path, Vector3 Border)
        {
            PathSegment Last = Path[Path.Count - 1];
            Vector3 End;
            if (Last.Polyline.Count > 0)
            {
                End = Last.Polyline[Last.Polyline.Count - 1];
            }
            else
            {
                End = Border;
            }
            Vector3 Point = new Vector3(Border.X, Border.Y, End.Z);
            float DX = Point.X - End.X;
            float DY = Point.Y - End.Y;
            if (DX * DX + DY * DY < 0.25f)
            {
                return;
            }

            if (Last.Kind == Traversal.Walk && Last.Polyline.Count > 0)
            {
                Last.Polyline.Add(Point);
                return;
            }

            PathSegment Straight = new PathSegment();
            Straight.Polyline.Add(End);
            Straight.Polyline.Add(Point);
            Path.Add(Straight);
        }

        static Vector3 GetPointInsideChunk(MapInfo Chunk, Vector3 Border)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return Border;
            }

            float Margin = 8f;
            float X = Border.X;
            float Y = Border.Y;
            float SpanX = Chunk.MapMapContainer.SpanX;
            float SpanY = Chunk.MapMapContainer.SpanY;
            if (SpanX > Margin * 2f)
            {
                if (X <= 0f)
                {
                    X = Margin;
                }
                else if (X >= SpanX)
                {
                    X = SpanX - Margin;
                }
            }

            if (SpanY > Margin * 2f)
            {
                if (Y <= 0f)
                {
                    Y = Margin;
                }
                else if (Y >= SpanY)
                {
                    Y = SpanY - Margin;
                }
            }

            return new Vector3(X, Y, Border.Z);
        }

        public static List<PathSegment> FindRoute(MapInfo Chunk, Vector3 From, Vector3 To, PlayerCharacter Character, IList<NavCut> ListCuts, PlacedPiece Ignore = null, FurnitureItem OpeningDoor = null)
        {
            if (Chunk == null)
            {
                return new List<PathSegment>();
            }

            ZoneFootprint Foot = null;
            if (Chunk.Zones != null)
            {
                for (int Z = 0; Z < Chunk.Zones.Count; Z++)
                {
                    BuildingZone Zone = Chunk.Zones[Z];
                    if (Zone == null || !Zone.Contains(Chunk, From.X, From.Y) || !Zone.Contains(Chunk, To.X, To.Y))
                    {
                        continue;
                    }

                    Foot = Zone.Foot(Chunk);
                    break;
                }
            }

            if (ListCuts == null && Ignore == null && !RoadTravel.IsNearby(Chunk, From) && Foot != null && Foot.Interior != null && Foot.Interior.Triangles.Count > 0)
            {
                List<PathSegment> ListInsidePath = LocalPathQuery.Find(Foot.Interior, From, To, Character.Movement.Body, RouteStyle.Direct);
                if (ListInsidePath.Count > 0)
                {
                    return ListInsidePath;
                }
            }

            List<PathSegment> ListFound;
            if (Ignore != null)
            {
                ListFound = LocalPathQuery.Find(Chunk, From, To, Character.Movement.Body, RouteStyle.Direct, false, ListCuts, null, Chunk.LooseFurniture, Chunk.LooseBuildings, Ignore, null, RoadTravel.Preference(Character), OpeningDoor);
            }
            else
            {
                ListFound = LocalPathQuery.Find(Chunk, From, To, Character.Movement.Body, RouteStyle.Direct, false, ListCuts, null, null, null, null, null, RoadTravel.Preference(Character));
            }

            return ListFound;
        }
    }
}
