using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneRouteMark
    {
        internal readonly string Label;
        internal readonly Vector3 Position;
        internal readonly Color Ink;

        internal SceneRouteMark(string Label, Vector3 Position, Color Ink)
        {
            this.Label = Label;
            this.Position = Position;
            this.Ink = Ink;
        }
    }

    internal sealed class SceneRouteProp
    {
        internal readonly FurnitureItem Piece;
        internal readonly MapInfo Map;
        internal float Distance;

        internal SceneRouteProp(FurnitureItem Piece, MapInfo Map)
        {
            this.Piece = Piece;
            this.Map = Map;
        }
    }

    internal sealed class SceneRouteDiagnostics
    {
        internal readonly List<SceneRouteMark> ListMarks;
        internal SceneRouteProp Blocker;
        readonly List<SceneRouteProp> ListProps;
        readonly Dictionary<FurnitureItem, MapInfo> DicDoors;
        readonly Dictionary<BuildingItem, MapInfo> DicStairs;
        readonly HashSet<PlacedPiece> Marked;
        readonly Dictionary<PlacedPiece, PlaytestStop> PlannedStops = new Dictionary<PlacedPiece, PlaytestStop>();

        internal void CaptureStops(SavedNpcPlaytest Test)
        {
            foreach (KeyValuePair<PlacedPiece, PlaytestStop> Entry in PlannedStops)
            {
                if (Entry.Key is FurnitureItem Door)
                {
                    Entry.Value.BindFurniture(Door, DicDoors[Door]);
                }
                Test.Stops.Add(Entry.Value);
            }
        }

        void Record(PlacedPiece Piece, MapInfo Map, string Role, Vector3 Feet)
        {
            Vector3 WorldFeet = Feet + CursorGround.From(ChunkOrigin.Shift(Frame));
            if (PlannedStops.TryGetValue(Piece, out PlaytestStop Stop))
            {
                Stop.Last = WorldFeet;
            }
            else
            {
                PlannedStops.Add(Piece, PlaytestStop.From(Role, Piece, Map, WorldFeet));
            }
        }

        int NextProp;
        PlayerCharacter Walker;
        SeatMotion.Target Seat;
        PlaytestStepRunner FailedStep;
        MapInfo Frame;

        internal bool Checking
        {
            get { return Walker != null; }
        }

        internal SceneRouteDiagnostics()
        {
            ListMarks = new List<SceneRouteMark>();
            ListProps = new List<SceneRouteProp>();
            DicDoors = new Dictionary<FurnitureItem, MapInfo>();
            DicStairs = new Dictionary<BuildingItem, MapInfo>();
            Marked = new HashSet<PlacedPiece>();
        }

        internal void Clear()
        {
            Blocker = null;
            Walker = null;
            Seat = null;
            FailedStep = null;
            NextProp = 0;
            ListMarks.Clear();
            ListProps.Clear();
            DicDoors.Clear();
            DicStairs.Clear();
            Marked.Clear();
            PlannedStops.Clear();
        }

        internal void Gather(MapInfo Start, IList<MapInfo> Chunks, float Left, float Back, float Right, float Front)
        {
            Frame = Start;
            List<Structure> ListHouses = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Start, Left, Back, Right, Front, ListHouses, ListGroups);
            foreach (PieceGroup Group in ListGroups)
            {
                GatherPieces(Group.Furniture, Group.Buildings, Start);
            }
            Vector2 Origin = StructureWorld.OriginOf(Start);
            foreach (MapInfo Chunk in Chunks)
            {
                if (Chunk != Start && StructureWorld.RectOf(Chunk, 0f, out float MinX, out float MinY, out float MaxX, out float MaxY)
                    && MaxX >= Left + Origin.X && MaxY >= Back + Origin.Y && MinX <= Right + Origin.X && MinY <= Front + Origin.Y)
                {
                    GatherPieces(Chunk.LooseFurniture, Chunk.LooseBuildings, Chunk);
                }
            }
        }

        void GatherPieces(IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, MapInfo Map)
        {
            foreach (FurnitureItem Prop in Furniture)
            {
                if (Prop.Kind == BoxKind.DoorLeaf)
                {
                    DicDoors[Prop] = Map;
                }
                else if (Prop.BlocksBody())
                {
                    ListProps.Add(new SceneRouteProp(Prop, Map));
                }
            }
            foreach (BuildingItem Stair in Buildings)
            {
                if (Stair.Kind == BuildingKind.Stairs || Stair.Interaction == "Bridge" || Stair.Interaction == "Ford")
                {
                    DicStairs[Stair] = Map;
                }
            }
        }

        Vector3 Position(PlacedPiece Piece, MapInfo Map)
        {
            return ChunkOrigin.Rebase(ChunkOrigin.PieceToChunk(Map, Piece, Piece.Position), Map, Frame);
        }

        static string Name(PlacedPiece Piece)
        {
            if (!string.IsNullOrEmpty(Piece.Interaction))
            {
                return Piece.Interaction;
            }
            return System.IO.Path.GetFileNameWithoutExtension(Piece.Model);
        }

        void Mark(PlacedPiece Piece, string Role, Vector3 At, Color Ink)
        {
            if (Marked.Add(Piece))
            {
                ListMarks.Add(new SceneRouteMark(Role + " - " + Name(Piece), At, Ink));
            }
        }

        internal string ReadPlan(List<AutomatedAction> Plan, SeatMotion.Target Place)
        {
            foreach (AutomatedAction Step in Plan)
            {
                if (Step is SwingBuiltDoorAction Swing)
                {
                    Record(Swing.FurnitureTarget, Swing.FurnitureTargetChunk, "Open", Position(Swing.FurnitureTarget, Swing.FurnitureTargetChunk));
                    Mark(Swing.FurnitureTarget, "Open", Position(Swing.FurnitureTarget, Swing.FurnitureTargetChunk), Color.DeepSkyBlue);
                }
                if (Step is FollowPath Travel)
                {
                    MapInfo Map = Travel.Frame;
                    if (Map == null)
                    {
                        Map = Frame;
                    }
                    foreach (PathSegment Segment in Travel.Segments)
                    {
                        if (Segment.Coarse || Segment.Trail != null)
                        {
                            continue;
                        }
                        for (int P = 1; P < Segment.Polyline.Count; P++)
                        {
                            Vector3 From = ChunkOrigin.Rebase(Segment.Polyline[P - 1], Map, Frame);
                            Vector3 To = ChunkOrigin.Rebase(Segment.Polyline[P], Map, Frame);
                            MarkPassages(From, To, Segment.Kind);
                        }
                    }
                }
            }
            string Role = "Sit";
            FurnitureItem Chair = Place.Furniture;
            List<Vector3> ListPlaces = FurnitureUse.SeatSpots(Chair.Position, Chair.Width, Chair.Length, Chair.Angle, BuildCatalog.Find(Chair.Interaction));
            if (ListPlaces.Count > 1)
            {
                for (int P = 0; P < ListPlaces.Count; P++)
                {
                    if (Vector3.DistanceSquared(ChunkOrigin.PieceToChunk(Place.Map, Chair, ListPlaces[P]), Place.Point) < .01f)
                    {
                        Role += " " + (P + 1) + "/" + ListPlaces.Count;
                        break;
                    }
                }
            }
            Mark(Chair, Role, ChunkOrigin.Rebase(Place.Point, Place.Map, Frame), Color.Gold);
            List<string> ListLabels = new List<string>();
            foreach (SceneRouteMark Stop in ListMarks)
            {
                ListLabels.Add(Stop.Label);
            }
            return string.Join("  >  ", ListLabels);
        }

        void MarkPassages(Vector3 From, Vector3 To, Traversal Movement)
        {
            foreach (KeyValuePair<FurnitureItem, MapInfo> Entry in DicDoors)
            {
                FurnitureItem Leaf = Entry.Key;
                if (Leaf.Open && !Marked.Contains(Leaf))
                {
                    BoxVolume Opening = Leaf.Body;
                    Opening.Position = Position(Leaf, Entry.Value) - Vector3.UnitZ * PhysicsManager.CharacterLength;
                    Opening.Height += PhysicsManager.CharacterLength;
                    Opening.MapToLocal(From.X, From.Y, out _, out float FirstSide);
                    Opening.MapToLocal(To.X, To.Y, out _, out float LastSide);
                    if (FirstSide != LastSide && FirstSide * LastSide <= 0f && Opening.Hits(From, To))
                    {
                        Record(Leaf, Entry.Value, "Pass", Position(Leaf, Entry.Value));
                        Mark(Leaf, "Pass", Opening.Position, Color.DeepSkyBlue);
                    }
                }
            }
            if (Movement != Traversal.Walk && Movement != Traversal.Run)
            {
                return;
            }
            foreach (KeyValuePair<BuildingItem, MapInfo> Entry in DicStairs)
            {
                BuildingItem Stair = Entry.Key;
                Vector3 Shift = Position(Stair, Entry.Value) - Stair.Position;
                if (Stair.Kind == BuildingKind.Stairs && Math.Abs(From.Z - To.Z) < .05f)
                {
                    continue;
                }
                float Reach = (Stair.Width + Stair.Length) * .5f;
                Vector3 Center = Stair.Position + Shift;
                if (Center.X + Reach < Math.Min(From.X, To.X) || Center.X - Reach > Math.Max(From.X, To.X)
                    || Center.Y + Reach < Math.Min(From.Y, To.Y) || Center.Y - Reach > Math.Max(From.Y, To.Y))
                {
                    continue;
                }
                int Samples = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector3.Distance(From, To) / PhysicsManager.CharacterRadius)));
                for (int S = 0; S < Samples; S++)
                {
                    Vector3 Feet = Vector3.Lerp(From, To, (S + .5f) / Samples) - Shift;
                    float Surface = Stair.WalkHeightAt(Feet.X, Feet.Y);
                    if (Math.Abs(Feet.Z - Surface) <= NavMeshLimits.AgentMaxClimb)
                    {
                        string Role = "Cross";
                        if (Stair.Kind == BuildingKind.Stairs)
                        {
                            Role = "Stairs";
                        }
                        Record(Stair, Entry.Value, Role, Feet + Shift);
                        Mark(Stair, Role, Feet + Shift, Color.MediumSpringGreen);
                    }
                }
            }
        }

        internal void CheckProps(PlayerCharacter PreviewWalker, SeatMotion.Target Place)
        {
            Mark(Place.Furniture, "Seat", ChunkOrigin.Rebase(Place.Point, Place.Map, Frame), Color.Gold);
            Walker = PreviewWalker;
            Seat = Place;
            Vector3 Approach = ChunkOrigin.Rebase(Seat.Approach(), Seat.Map, Frame);
            SortProps(Approach);
        }

        internal void CheckStep(PlaytestStepRunner Step, PlayerCharacter PreviewWalker, Vector3 Destination)
        {
            FailedStep = Step;
            Walker = PreviewWalker;
            SortProps(Destination);
        }

        void SortProps(Vector3 Approach)
        {
            foreach (SceneRouteProp Prop in ListProps)
            {
                Vector3 At = Position(Prop.Piece, Prop.Map);
                Prop.Distance = Vector3.DistanceSquared(At, Approach);
                foreach (KeyValuePair<FurnitureItem, MapInfo> Entry in DicDoors)
                {
                    Prop.Distance = Math.Min(Prop.Distance, Vector3.DistanceSquared(At, Position(Entry.Key, Entry.Value)));
                }
            }
            ListProps.Sort(CompareDistance);
        }

        static int CompareDistance(SceneRouteProp Left, SceneRouteProp Right)
        {
            return Left.Distance.CompareTo(Right.Distance);
        }

        // Confirm the failed step becomes reachable when the detached walker omits just this prop.
        internal void Advance(MapInfo ChairMap, ref string Status)
        {
            if (Walker == null)
            {
                return;
            }
            while (NextProp < ListProps.Count)
            {
                SceneRouteProp Prop = ListProps[NextProp++];
                if ((Seat != null && Prop.Piece == Seat.Furniture) || (FailedStep != null && Prop.Piece == FailedStep.TravelTarget))
                {
                    continue;
                }
                List<AutomatedAction> Plan;
                SeatMotion.Target ReachableSeat;
                Walker.Movement.Body.OmittedObstacle = Prop.Piece;
                try
                {
                    if (FailedStep != null)
                    {
                        Plan = FailedStep.TravelPlan(Walker, out ReachableSeat);
                    }
                    else
                    {
                        Plan = SitInteraction.BuildSeatPlan(Walker, Seat.Furniture, ChairMap, false, out ReachableSeat);
                    }
                }
                finally
                {
                    Walker.Movement.Body.OmittedObstacle = null;
                }
                if (Plan != null && Detailed(Plan))
                {
                    if (FailedStep != null && FailedStep.TravelPlan(Walker, out _) != null)
                    {
                        Walker = null;
                        return;
                    }
                    Blocker = Prop;
                    Walker = null;
                    Vector3 At = Position(Prop.Piece, Prop.Map);
                    Mark(Prop.Piece, "Blocker", At, Color.OrangeRed);
                    string Where = "the route";
                    if (FailedStep != null && FailedStep.TravelTarget != null)
                    {
                        Where += " to " + Name(FailedStep.TravelTarget);
                    }
                    else if (ReachableSeat != null)
                    {
                        Where += " to " + Name(ReachableSeat.Furniture);
                    }
                    List<BoxVolume> ListSolids = new List<BoxVolume>();
                    foreach (BoxVolume Solid in Prop.Piece.CollisionVolumes())
                    {
                        BoxVolume Block = Solid;
                        Block.Position += At - Prop.Piece.Position;
                        ListSolids.Add(Block);
                    }
                    if (BlocksSeatApproach(ReachableSeat, Prop.Piece, ListSolids))
                    {
                        Where = "the seat approach";
                    }
                    else
                    {
                        foreach (AutomatedAction Step in Plan)
                        {
                            if (Step is SwingBuiltDoorAction Swing)
                            {
                                FurnitureItem Door = Swing.FurnitureTarget;
                                BoxVolume Passage = Door.Body;
                                Passage.Position = Position(Door, Swing.FurnitureTargetChunk);
                                Passage.Length += Door.Width * 2f;
                                foreach (BoxVolume Solid in ListSolids)
                                {
                                    if (Solid.Position.Z < Passage.Position.Z + Passage.Height && Passage.Position.Z < Solid.Position.Z + Solid.Height && Passage.FootprintOverlaps(Solid))
                                    {
                                        Where = "the doorway at " + Name(Door);
                                    }
                                }
                            }
                        }
                    }
                    Status = Name(Prop.Piece) + " blocks " + Where + ".";
                }
                return;
            }
            Walker = null;
            if (FailedStep == null)
            {
                Status = "No connected walkable route to " + Name(Seat.Furniture) + ". No single blocking prop was confirmed.";
            }
        }

        bool BlocksSeatApproach(SeatMotion.Target Place, FurnitureItem Omitted, List<BoxVolume> ListSolids)
        {
            if (Place == null)
            {
                return false;
            }
            FurnitureItem Chair = Place.Furniture;
            Vector3 Approach = SeatMotion.Approach(Chair.Interaction, Place.Point, Chair.Angle, Chair.Length, Chair.Width, Place.Map, Omitted);
            return !SeatMotion.RoomToStand(ChunkOrigin.Rebase(Approach, Place.Map, Frame), ListSolids);
        }

        static bool Detailed(List<AutomatedAction> Plan)
        {
            foreach (AutomatedAction Step in Plan)
            {
                if (Step is RoadTripAction)
                {
                    return false;
                }
                if (Step is FollowPath Travel)
                {
                    foreach (PathSegment Segment in Travel.Segments)
                    {
                        if (Segment.Coarse || Segment.Trail != null)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, Vector3 Offset)
        {
            foreach (SceneRouteMark Waypoint in ListMarks)
            {
                Vector3 At = Waypoint.Position + Offset;
                Vector3 Screen = WorldEditorUI.WorldPixel(At, Pane, Camera, Lens);
                if (Screen.Z <= 0f || Screen.Z >= 1f)
                {
                    continue;
                }
                WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, At, 5f, Waypoint.Ink);
                WorldEditorUI.Label(Batch, Waypoint.Label, Convert.ToInt32(Screen.X) + 7, Convert.ToInt32(Screen.Y) - 18, 240, Waypoint.Ink);
            }
        }
    }
}

