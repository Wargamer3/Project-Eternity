using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class RoadBrush : PathBrush, ICrossingTerrain
    {
        internal const string Hint = "Click road points, drag to move, Shift-click to insert. C straight/curve. Enter builds.";
        internal const string PickHint = "Click the road branch you want to edit.";
        internal const string EditHint = "Drag a bend or endpoint. Shift-click inserts a bend. Enter applies. Esc picks another road.";
        internal SavedRoad Selection;
        internal const string BankHint = "Click two dry banks across the water. Drag either bank, then press Enter.";
        internal RoadCrossing.CrossingKinds Crossing;
        internal string PreviewProblem { get { return Problem; } }
        RoadCrossing PreviewCrossing;
        int CrossingSegment;
        internal bool Editing;
        internal bool Paved;
        // Whether a dirt road is a cart track, with two ruts.
        public bool Rutted;
        // The tile theme of new road pieces, and of a picked branch whose surface is replaced.
        internal VillageTheme Theme = VillageTheme.Tavern;
        // The last preset chosen in the profile cycle.
        int ProfileIndex;
        bool ReplaceSurface;
        internal bool Snap = true;
        readonly List<Structure> ListNear;
        readonly List<PieceGroup> ListGroups;
        readonly List<RiverPoint> ListShown;
        readonly List<Vector3> ListSurface;
        readonly List<BuildingItem> ListTiles;
        readonly List<MapInfo> ListChunks;
        readonly List<string> ListObstacles;
        readonly List<BoxVolume> ListMarks;
        bool ShownPaved;
        bool Ready;
        string Problem;
        Vector2[][] ShownNetwork;

        internal RoadBrush()
        {
            ListNear = new List<Structure>();
            ListGroups = new List<PieceGroup>();
            ListShown = new List<RiverPoint>();
            ListSurface = new List<Vector3>();
            ListTiles = new List<BuildingItem>();
            ListChunks = new List<MapInfo>();
            ListObstacles = new List<string>();
            ListMarks = new List<BoxVolume>();
        }

        internal float Width
        {
            get
            {
                if (Crossing == RoadCrossing.CrossingKinds.Bridge)
                {
                    return RoadTile.DirtWidth + 4f;
                }
                if (Paved && Crossing == RoadCrossing.CrossingKinds.Automatic)
                {
                    return RoadTile.PavedWidth;
                }
                return RoadTile.DirtWidth;
            }
        }

        internal void Cancel()
        {
            if (Editing)
            {
                Crossing = RoadCrossing.CrossingKinds.Automatic;
            }
            Selection = null;
            PreviewCrossing = null;
            Problem = string.Empty;
            ReplaceSurface = false;
            ClearPoints();
            Ready = false;
        }

        internal void SetCrossing(RoadCrossing.CrossingKinds Kind)
        {
            Crossing = Kind;
            Ready = false;
        }

        internal void SetSurface(bool Stone, bool WithRuts)
        {
            Paved = Stone;
            Rutted = WithRuts;
            ReplaceSurface = Selection != null;
            Ready = false;
        }

        // Takes the next road preset's surface, theme and curve. A picked branch is rebuilt with it.
        internal void NextProfile()
        {
            ProfileIndex = (ProfileIndex + 1) % RoadProfile.ListProfiles.Count;
            RoadProfile Profile = RoadProfile.ListProfiles[ProfileIndex];
            Paved = Profile.Paved;
            Rutted = Profile.Rutted;
            Theme = Profile.Theme;
            Curved = Profile.Curved;
            ReplaceSurface = Selection != null;
            Ready = false;
        }

        // The preset that has the current surface, theme and curve, or Custom.
        internal string GetProfileLabel()
        {
            foreach (RoadProfile Profile in RoadProfile.ListProfiles)
            {
                if (Profile.Paved == Paved && Profile.Rutted == Rutted && Profile.Theme == Theme && Profile.Curved == Curved)
                {
                    return "Profile: " + Profile.Name;
                }
            }
            return "Profile: Custom";
        }

        internal static bool Uses(TerrainStroke Tool)
        {
            return Tool == TerrainStroke.Road || Tool == TerrainStroke.EditRoad || Tool == TerrainStroke.Bridge || Tool == TerrainStroke.Ford;
        }

        string Pick(Vector3 At)
        {
            SavedRoad Picked = SavedRoad.Pick(new Vector2(At.X, At.Y));
            if (Picked == null)
            {
                return PickHint;
            }
            if (!Picked.Complete)
            {
                return "This stretch has missing road pieces. Pick a complete stretch.";
            }
            Cancel();
            Selection = Picked;
            Crossing = Picked.Crossing;
            Paved = Picked.Paved;
            if (Picked.ListStrips.Count > 0)
            {
                Theme = RoadTile.ThemeOf(Picked.ListStrips[0].Tile);
                Rutted = RoadTile.IsCartTrack(Picked.ListStrips[0].Tile);
            }
            Curved = false;
            foreach (Vector2 Position in Picked.Line)
            {
                Sample(Position, out _, out Vector3 OnGround);
                int Last = ListPoints.Count - 1;
                if (Last > 0)
                {
                    Vector3 Previous = ListPoints[Last - 1].Position;
                    Vector3 Middle = ListPoints[Last].Position;
                    Vector2 Bend = new Vector2(Middle.X, Middle.Y);
                    if (Vector2.DistanceSquared(Bend, RoadEdit.Closest(new Vector2(Previous.X, Previous.Y), Position, Bend)) < .000001f)
                    {
                        ListPoints.RemoveAt(Last);
                    }
                }
                ListPoints.Add(new RiverPoint(OnGround, false));
            }
            if (Crossing != RoadCrossing.CrossingKinds.Automatic)
            {
                return BankHint;
            }
            return EditHint;
        }

        internal string Delete(WorldEditHistory History)
        {
            if (Selection == null)
            {
                return PickHint;
            }
            if (Selection.Network != RoadRibbon.Routes)
            {
                Cancel();
                return "The road changed. Pick it again.";
            }
            RoadEdit Edit = new RoadEdit(new List<Vector3>(), new List<BuildingItem>(), new List<MapInfo>(), Selection, "delete road branch");
            if (!Edit.Switch())
            {
                return "The road changed. Pick it again.";
            }
            History.Add(Edit);
            Cancel();
            return "Road branch deleted.";
        }

        static MapInfo Ground(Vector2 Site)
        {
            WorldSlot Slot = WorldStream.Slot;
            int X = Convert.ToInt32(MathF.Floor(Site.X / Slot.ChunkSize));
            int Y = Convert.ToInt32(MathF.Floor(Site.Y / Slot.ChunkSize));
            if (!Slot.Holds(X, Y))
            {
                return null;
            }
            if (WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Y), out MapInfo Chunk) && Chunk.BodyReady && Chunk.Heights != null)
            {
                return Chunk;
            }
            return WorldStream.ChunkAt(X, Y, true);
        }

        static bool Sample(Vector2 Site, out MapInfo Chunk, out Vector3 At)
        {
            Chunk = Ground(Site);
            At = new Vector3(Site, 0f);
            if (Chunk == null || Chunk.Heights == null)
            {
                return false;
            }
            Vector2 Local = Site - StructureWorld.OriginOf(Chunk);
            return Chunk.Heights.Sample(Local.X, Local.Y, out At.Z, out _, out _);
        }

        static void Consider(Vector2 Site, Vector2 Start, Vector2 End, ref float Best, ref Vector2 Join)
        {
            Vector2 Nearest = RoadEdit.Closest(Start, End, Site);
            float Distance = Vector2.DistanceSquared(Site, Nearest);
            if (Distance < Best)
            {
                Best = Distance;
                Join = Nearest;
            }
        }

        Vector3 PointAt(ChunkSurfaceHit Hit)
        {
            Vector3 At = CursorGround.From(Hit.WorldPosition);
            if (!Snap)
            {
                return At;
            }
            Vector2 Site = new Vector2(At.X, At.Y);
            Vector2 Join = Site;
            float Reach = Width * .5f + 4f;
            float Best = Reach * Reach;
            foreach (Vector2[] ArrayLine in RoadRibbon.Routes)
            {
                for (int P = 1; P < ArrayLine.Length; P++)
                {
                    if (Selection != null && Selection.Source == ArrayLine && P > Selection.First && P <= Selection.Last)
                    {
                        continue;
                    }
                    Consider(Site, ArrayLine[P - 1], ArrayLine[P], ref Best, ref Join);
                }
            }
            // Standalone road tiles can exist even when the map has no regional routes.
            Vector2 Origin = StructureWorld.OriginOf(Hit.Chunk);
            Vector2 Local = Site - Origin;
            foreach (RoadTravel.RoadPatch Patch in RoadTravel.Collect(Hit.Chunk, Local.X - Reach, Local.Y - Reach, Local.X + Reach, Local.Y + Reach))
            {
                BoxVolume Box = Patch.Box;
                Vector2 Center = Origin + new Vector2(Box.Position.X, Box.Position.Y);
                float Length = Box.Length * .5f;
                if (Patch.Area == NavArea.DirtRoad)
                {
                    Length -= RoadTile.DirtOverhang;
                }
                else
                {
                    Length -= 1f;
                }
                Vector2 Along = new Vector2(-MathF.Sin(Box.Angle), MathF.Cos(Box.Angle)) * Math.Max(0f, Length);
                if (Selection != null)
                {
                    SavedRoad.Strip Original = Selection.Nearest(Center);
                    Vector2 OriginalCenter = Original.Start + Original.Direction * (Original.Length * .5f);
                    if (Vector2.DistanceSquared(OriginalCenter, Center) < .0001f && MathF.Abs(Vector2.Dot(Original.Direction, Along)) >= Along.Length() - .01f)
                    {
                        continue;
                    }
                }
                Consider(Site, Center - Along, Center + Along, ref Best, ref Join);
            }
            if (Join != Site && Sample(Join, out _, out Vector3 Snapped))
            {
                return Snapped;
            }
            return At;
        }

        internal string Click(ChunkSurfaceHit Hit, bool Insert, Point Pointer, Viewport Pane, Matrix View, Matrix Lens)
        {
            if (Crossing != RoadCrossing.CrossingKinds.Automatic && (!Editing || Selection != null))
            {
                if (Editing || ListPoints.Count >= 2)
                {
                    if (NearestHandle(Pointer, Pane, View, Lens) < 0)
                    {
                        return BankHint;
                    }
                }
                return PlacePoint(PointAt(Hit), Width * .5f, false, Pointer, Pane, View, Lens, BankHint);
            }
            if (Editing)
            {
                if (Selection == null)
                {
                    return Pick(CursorGround.From(Hit.WorldPosition));
                }
                if (!Insert)
                {
                    int Handle = NearestHandle(Pointer, Pane, View, Lens);
                    if (Handle >= 0)
                    {
                        return PlacePoint(ListPoints[Handle].Position, Width * .5f, false, Pointer, Pane, View, Lens, EditHint);
                    }
                    if (NearestMiddleHandle(Pointer, Pane, View, Lens, Width * .5f) > 0)
                    {
                        return PlacePoint(CursorGround.From(Hit.WorldPosition), Width * .5f, false, Pointer, Pane, View, Lens, EditHint);
                    }
                    return EditHint;
                }
                return PlacePoint(CursorGround.From(Hit.WorldPosition), Width * .5f, true, Pointer, Pane, View, Lens, EditHint);
            }
            return PlacePoint(PointAt(Hit), Width * .5f, Insert, Pointer, Pane, View, Lens, Hint);
        }

        internal void Drag(ChunkSurfaceHit Hit, Point Pointer)
        {
            if (Editing && Selected > 0 && Selected < ListPoints.Count - 1)
            {
                DragPoint(CursorGround.From(Hit.WorldPosition), Pointer);
                return;
            }
            DragPoint(PointAt(Hit), Pointer);
        }

        internal string Finish(WorldEditHistory History)
        {
            if (Editing && Selection == null)
            {
                return PickHint;
            }
            if (Selection != null && Selection.Network != RoadRibbon.Routes)
            {
                Cancel();
                return "The road changed. Pick it again.";
            }
            if (ListPoints.Count < 2)
            {
                return "Place at least two road points.";
            }
            Plan(ListPoints);
            if (Problem.Length > 0)
            {
                return Problem;
            }
            string Label = "draw road";
            if (Editing)
            {
                Label = "edit road branch";
            }
            if (Crossing != RoadCrossing.CrossingKinds.Automatic)
            {
                Label = Crossing.ToString().ToLowerInvariant() + " crossing";
            }
            RoadEdit Edit = new RoadEdit(ListSurface, ListTiles, ListChunks, Selection, Label);
            if (!Edit.Switch())
            {
                return "The road could not be placed. Check the highlighted segments.";
            }
            History.Add(Edit);
            RoadCrossing.CrossingKinds Built = Crossing;
            Cancel();
            if (Built != RoadCrossing.CrossingKinds.Automatic)
            {
                return Built + " applied.";
            }
            if (Editing)
            {
                return "Road branch updated.";
            }
            return "Road built.";
        }

        bool ICrossingTerrain.CrossingSample(Vector2 Site, out float GroundHeight, out float Surface)
        {
            return SampleCrossing(Site, out GroundHeight, out Surface);
        }

        // The ground and the highest water surface at a world point, the ocean included.
        bool SampleCrossing(Vector2 Site, out float GroundHeight, out float Surface)
        {
            Surface = Ocean.Level;
            bool Available = Sample(Site, out MapInfo Chunk, out Vector3 At);
            GroundHeight = At.Z;
            if (Available && Chunk.Water != null)
            {
                Vector2 Local = Site - StructureWorld.OriginOf(Chunk);
                foreach (WaterVolume Water in Chunk.Water)
                {
                    if (Water.Footprint(Local.X, Local.Y, out float Level, out _))
                    {
                        Surface = Math.Max(Surface, Level);
                    }
                }
            }
            return Available;
        }

        bool BlocksRoad(BuildingItem Piece)
        {
            if (Piece == null)
            {
                return false;
            }
            if (Crossing != RoadCrossing.CrossingKinds.Automatic && Selection != null && (Piece.Model == VillageDock.Support || Piece.Interaction == "Bridge" || Piece.Interaction == "Ford") && Selection.Contains(Piece))
            {
                return false;
            }
            if (Crossing != RoadCrossing.CrossingKinds.Automatic && (Piece.Interaction == "Bridge" || Piece.Interaction == "Ford"))
            {
                return true;
            }
            return RoadTravel.Area(Piece) == NavArea.Ground && Piece.Model != RoadTile.PavedModel;
        }

        static bool Obstructs(PlacedPiece Piece, Vector3 Shift, BoxVolume Road, float Low, float High, out BoxVolume Box)
        {
            Box = Piece.Body;
            Box.Position += Shift;
            return Box.Position.Z + Box.Height >= Low - 1f && Box.Position.Z <= High + NavMeshLimits.StandingHeight && Road.FootprintOverlaps(Box);
        }

        void MarkObstacle(BoxVolume Box, string Name, ref string Obstacle)
        {
            if (!ListMarks.Contains(Box))
            {
                ListMarks.Add(Box);
            }
            if (Obstacle.Length == 0)
            {
                Obstacle = Name;
            }
        }

        string Inspect(BoxVolume Road, float Low, float High, MapInfo Chunk)
        {
            string Obstacle = string.Empty;
            float Span = (Road.Length + Road.Width) * .5f;
            Vector2 Center = new Vector2(Road.Position.X, Road.Position.Y);
            Vector2 Local = Center - StructureWorld.OriginOf(Chunk);
            ListNear.Clear();
            ListGroups.Clear();
            StructureWorld.Near(Chunk, Local.X - Span, Local.Y - Span, Local.X + Span, Local.Y + Span, ListNear, ListGroups);
            foreach (Structure Nearby in ListNear)
            {
                if (!Nearby.PiecesLoaded)
                {
                    StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Nearby);
                }
            }
            Vector3 Origin = new Vector3(StructureWorld.OriginOf(Chunk), 0f);
            foreach (PieceGroup Group in ListGroups)
            {
                Vector3 Shift = Group.Shift + Origin;
                foreach (BuildingItem Piece in Group.Buildings)
                {
                    if (!BlocksRoad(Piece))
                    {
                        continue;
                    }
                    if (Obstructs(Piece, Shift, Road, Low, High, out BoxVolume Box))
                    {
                        MarkObstacle(Box, "Building: " + Piece.Interaction, ref Obstacle);
                    }
                }
                foreach (FurnitureItem Piece in Group.Furniture)
                {
                    if (Piece == null || !Piece.BlocksBody())
                    {
                        continue;
                    }
                    if (Obstructs(Piece, Shift, Road, Low, High, out BoxVolume Box))
                    {
                        MarkObstacle(Box, "Prop: " + Piece.Interaction, ref Obstacle);
                    }
                }
            }
            float Size = WorldStream.Slot.ChunkSize;
            int X0 = Convert.ToInt32(MathF.Floor((Center.X - Span) / Size)) - 1;
            int Y0 = Convert.ToInt32(MathF.Floor((Center.Y - Span) / Size)) - 1;
            int X1 = Convert.ToInt32(MathF.Floor((Center.X + Span) / Size)) + 1;
            int Y1 = Convert.ToInt32(MathF.Floor((Center.Y + Span) / Size)) + 1;
            for (int Y = Y0; Y <= Y1; Y++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Y), out MapInfo Neighbor) || Neighbor.Scatter == null)
                    {
                        continue;
                    }
                    Vector2 Offset = StructureWorld.OriginOf(Neighbor);
                    if (Neighbor != Chunk)
                    {
                        foreach (BuildingItem Piece in Neighbor.LooseBuildings)
                        {
                            if (BlocksRoad(Piece) && Obstructs(Piece, new Vector3(Offset, 0f), Road, Low, High, out BoxVolume Box))
                            {
                                MarkObstacle(Box, "Building: " + Piece.Interaction, ref Obstacle);
                            }
                        }
                    }
                    foreach (ScatterSpot Spot in Neighbor.Scatter)
                    {
                        if (Array.IndexOf(ForestScatter.ArrayDetailedTrees, Spot.Model) < 0)
                        {
                            continue;
                        }
                        BoxVolume Bounds;
                        if (ForestScatter.GetTrunk(Spot, out TreeTrunk Trunk))
                        {
                            BoundingBox Hull = Trunk.Bounds();
                            Bounds = new BoxVolume();
                            Bounds.Position = new Vector3(Offset.X + (Hull.Min.X + Hull.Max.X) * .5f, Offset.Y + (Hull.Min.Z + Hull.Max.Z) * .5f, Hull.Min.Y);
                            Bounds.Width = Hull.Max.X - Hull.Min.X;
                            Bounds.Length = Hull.Max.Z - Hull.Min.Z;
                            if (!Road.FootprintOverlaps(Bounds) || !Crosses(Road, Offset, Trunk.WalkingFootprint()))
                            {
                                continue;
                            }
                        }
                        else
                        {
                            if (!ForestScatter.TrunkOf(Spot, out Bounds))
                            {
                                continue;
                            }
                            Bounds.Position += new Vector3(Offset, 0f);
                            if (!Road.FootprintOverlaps(Bounds))
                            {
                                continue;
                            }
                        }
                        MarkObstacle(Bounds, "Tree: " + System.IO.Path.GetFileNameWithoutExtension(Spot.Model), ref Obstacle);
                    }
                }
            }
            return Obstacle;
        }

        static bool Crosses(BoxVolume Road, Vector2 Offset, Vector2[] ArrayOutline)
        {
            if (ArrayOutline.Length < 3)
            {
                return true;
            }
            Vector2 Right = new Vector2(MathF.Cos(Road.Angle), MathF.Sin(Road.Angle));
            Vector2 Along = new Vector2(-Right.Y, Right.X);
            Vector2 Center = new Vector2(Road.Position.X, Road.Position.Y) - Offset;
            for (int E = -2; E < ArrayOutline.Length; E++)
            {
                Vector2 Axis = Right;
                if (E == -1)
                {
                    Axis = Along;
                }
                else if (E >= 0)
                {
                    Vector2 Edge = ArrayOutline[(E + 1) % ArrayOutline.Length] - ArrayOutline[E];
                    Axis = new Vector2(-Edge.Y, Edge.X);
                }
                float Radius = (Math.Abs(Vector2.Dot(Axis, Right)) * Road.Width + Math.Abs(Vector2.Dot(Axis, Along)) * Road.Length) * .5f;
                float Min = float.MaxValue;
                float Max = float.MinValue;
                foreach (Vector2 Corner in ArrayOutline)
                {
                    float Value = Vector2.Dot(Corner - Center, Axis);
                    Min = Math.Min(Min, Value);
                    Max = Math.Max(Max, Value);
                }
                if (Min > Radius || Max < -Radius)
                {
                    return false;
                }
            }
            return true;
        }

        void Plan(List<RiverPoint> Points)
        {
            Ready = true;
            ShownNetwork = RoadRibbon.Routes;
            ShownPaved = Paved;
            ListShown.Clear();
            ListShown.AddRange(Points);
            ListTiles.Clear();
            ListChunks.Clear();
            ListObstacles.Clear();
            ListMarks.Clear();
            ListSurface.Clear();
            Problem = string.Empty;
            PreviewCrossing = null;
            if (Crossing != RoadCrossing.CrossingKinds.Automatic)
            {
                PlanCrossing(Points);
                return;
            }
            RiverCourse Course = new RiverCourse(Guid.Empty, Points, 0f, Width * .5f);
            foreach (Vector3 Point in Course.ListSamples)
            {
                Sample(new Vector2(Point.X, Point.Y), out _, out Vector3 At);
                ListSurface.Add(At);
            }
            if (ListSurface.Count >= 2 && Selection != null)
            {
                // A dry approach and its crossing keep a common bank when either is reshaped.
                if (Selection.First > 0 && !Near(ListSurface[0], new Vector3(Selection.Line[0], 0f)))
                {
                    Sample(Selection.Line[0], out _, out Vector3 Bank);
                    ListSurface.Insert(0, Bank);
                }
                Vector2 LastBank = Selection.Line[Selection.Line.Length - 1];
                if (Selection.Last + 1 < Selection.Source.Length && !Near(ListSurface[ListSurface.Count - 1], new Vector3(LastBank, 0f)))
                {
                    Sample(LastBank, out _, out Vector3 Bank);
                    ListSurface.Add(Bank);
                }
            }
            if (ListSurface.Count < 2)
            {
                Problem = "Place two distinct road points.";
            }
            for (int S = 1; S < ListSurface.Count; S++)
            {
                DrySegment(ListSurface[S - 1], ListSurface[S]);
            }
        }

        void DrySegment(Vector3 Start, Vector3 End)
        {
            Vector2 A = new Vector2(Start.X, Start.Y);
            Vector2 B = new Vector2(End.X, End.Y);
            Vector2 Mid = (A + B) * .5f;
            string Obstacle = "Outside available terrain";
            if (Sample(Mid, out MapInfo Chunk, out Vector3 Center))
            {
                VillageTheme TileTheme = Theme;
                bool Stone = Paved;
                bool WithRuts = Rutted;
                if (Selection != null && !ReplaceSurface)
                {
                    BuildingItem OriginalTile = Selection.Nearest(Mid).Tile;
                    TileTheme = RoadTile.ThemeOf(OriginalTile);
                    Stone = OriginalTile.Interaction == "Paved Road";
                    WithRuts = RoadTile.IsCartTrack(OriginalTile);
                }
                BuildingItem Tile = RoadTile.Create(Mid - StructureWorld.OriginOf(Chunk), B - A, Stone, TileTheme);
                if (WithRuts && !Stone)
                {
                    Tile.Model = RoadTile.CartTrackModel;
                }

                Tile.Position = new Vector3(Tile.Position.X, Tile.Position.Y, Center.Z);
                BoxVolume Road = Tile.Body;
                Road.Position = Center;
                Obstacle = Inspect(Road, Math.Min(Start.Z, End.Z), Math.Max(Start.Z, End.Z), Chunk);
                if (Obstacle.Length == 0)
                {
                    Obstacle = CheckGround(A, B, Tile.Width);
                }
                ListTiles.Add(Tile);
                ListChunks.Add(Chunk);
            }
            ListObstacles.Add(Obstacle);
            if (Obstacle.Length > 0 && Problem.Length == 0)
            {
                Problem = Obstacle + ". Move the highlighted road segment.";
            }
        }

        void PlanCrossing(List<RiverPoint> Points)
        {
            if (Points.Count != 2)
            {
                Problem = "Pick two banks.";
                return;
            }
            Vector3 Start = Points[0].Position;
            Vector3 End = Points[1].Position;
            Vector2 A = new Vector2(Start.X, Start.Y);
            Vector2 B = new Vector2(End.X, End.Y);
            Vector3 FarApproach = End;
            if (Selection != null)
            {
                if (Vector2.DistanceSquared(A, Selection.Line[0]) > .01f && Selection.Connected(true))
                {
                    Sample(Selection.Line[0], out _, out Vector3 Approach);
                    ListSurface.Add(Approach);
                    DrySegment(Approach, Start);
                }
                Vector2 PreviousEnd = Selection.Line[Selection.Line.Length - 1];
                if (Vector2.DistanceSquared(B, PreviousEnd) > .01f && Selection.Connected(false))
                {
                    Sample(PreviousEnd, out _, out FarApproach);
                }
            }
            ListSurface.Add(Start);
            ListSurface.Add(End);
            CrossingSegment = ListSurface.Count - 1;
            string SpanProblem;
            bool DeckAvailable = System.IO.File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, VillageDock.Deck)) && System.IO.File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, VillageDock.Support));
            PreviewCrossing = RoadCrossing.Survey(this, A, B, Crossing, DeckAvailable, out SpanProblem);
            if (PreviewCrossing != null)
            {
                int Sections = PreviewCrossing.SectionCount();
                Vector2 Previous = A;
                for (int S = 1; S <= Sections; S++)
                {
                    Vector2 Next = Vector2.Lerp(A, B, S / Convert.ToSingle(Sections));
                    Vector2 Mid = (Previous + Next) * .5f;
                    Sample(Mid, out MapInfo Chunk, out Vector3 Center);
                    Vector2 Local = Mid - StructureWorld.OriginOf(Chunk);
                    VillageTheme Theme = VillageTheme.Tavern;
                    if (Selection != null && Selection.Crossing == RoadCrossing.CrossingKinds.Ford)
                    {
                        Theme = RoadTile.ThemeOf(Selection.Nearest(Mid).Tile);
                    }
                    BuildingItem Tile = PreviewCrossing.CreateSection(Local, Next - Previous, Theme, Center.Z);
                    BoxVolume Body = Tile.Body;
                    Body.Position = Center;
                    float Top = Center.Z;
                    if (Crossing == RoadCrossing.CrossingKinds.Bridge)
                    {
                        Top = PreviewCrossing.DeckLevel;
                    }
                    string Blocker = Inspect(Body, Math.Min(Center.Z, Top), Math.Max(Center.Z, Top), Chunk);
                    if (SpanProblem.Length == 0)
                    {
                        SpanProblem = Blocker;
                    }
                    ListTiles.Add(Tile);
                    ListChunks.Add(Chunk);
                    float Bed = Center.Z - 2f;
                    if (Crossing == RoadCrossing.CrossingKinds.Bridge && PreviewCrossing.DeckLevel - Bed > 8f)
                    {
                        ListTiles.Add(PreviewCrossing.CreateSupport(Local, Bed));
                        ListChunks.Add(Chunk);
                    }
                    Previous = Next;
                }
            }
            ListObstacles.Add(SpanProblem);
            if (Problem.Length == 0)
            {
                Problem = SpanProblem;
            }
            if (FarApproach != End)
            {
                DrySegment(End, FarApproach);
                ListSurface.Add(FarApproach);
            }
        }

        static string CheckGround(Vector2 A, Vector2 B, float Width)
        {
            Vector2 Delta = B - A;
            if (Delta.LengthSquared() < .01f)
            {
                return "Points coincide";
            }
            Vector2 Side = Vector2.Normalize(new Vector2(-Delta.Y, Delta.X)) * (Width * .5f);
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Delta.Length() / 12f)));
            for (int S = 0; S <= Steps; S++)
            {
                Vector2 Center = Vector2.Lerp(A, B, S / Convert.ToSingle(Steps));
                for (int L = -1; L <= 1; L++)
                {
                    Vector2 Site = Center + Side * L;
                    if (!Sample(Site, out MapInfo Chunk, out Vector3 At))
                    {
                        return "Outside available terrain";
                    }
                    Vector2 Local = Site - StructureWorld.OriginOf(Chunk);
                    Chunk.Heights.Sample(Local.X, Local.Y, out _, out float SlopeX, out float SlopeY);
                    float Slope = MathHelper.ToDegrees(MathF.Atan(MathF.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY)));
                    if (Slope > NavMeshLimits.MaxWalkableSlope)
                    {
                        return "Too steep to walk";
                    }
                    if (At.Z <= Ocean.Level || ForestScatter.OnWater(Chunk, Local.X, Local.Y))
                    {
                        return "Water crossing";
                    }
                }
            }
            return string.Empty;
        }

        // Width, length, grades, side slope and junctions of the planned road, or the span, banks, depth and clearance of a crossing.
        internal void AddReadout(List<string> ListLines)
        {
            if (Editing && Selection == null)
            {
                ListLines.Add("Gold rings mark junctions");
                return;
            }
            if (Crossing != RoadCrossing.CrossingKinds.Automatic)
            {
                AddCrossingReadout(ListLines);
                return;
            }
            ListLines.Add("Width " + PathReadout.GetLength(Width));
            if (!Ready || ListSurface.Count < 2 || ListShown.Count < 2)
            {
                return;
            }

            float Length = 0f;
            float SteepestGrade = 0f;
            float SteepestSide = 0f;
            for (int S = 1; S < ListSurface.Count; S++)
            {
                Vector3 Start = ListSurface[S - 1];
                Vector3 End = ListSurface[S];
                Vector2 Delta = new Vector2(End.X - Start.X, End.Y - Start.Y);
                float Run = Delta.Length();
                if (Run < .01f)
                {
                    continue;
                }
                Length += Run;
                SteepestGrade = Math.Max(SteepestGrade, PathReadout.GetDegrees(End.Z - Start.Z, Run));
                Vector2 Middle = new Vector2(Start.X + End.X, Start.Y + End.Y) * .5f;
                Vector2 Side = new Vector2(-Delta.Y, Delta.X) * (Width * .5f / Run);
                float Left;
                float Right;
                if (PathReadout.SampleGround(Middle + Side, out Left) && PathReadout.SampleGround(Middle - Side, out Right))
                {
                    SteepestSide = Math.Max(SteepestSide, PathReadout.GetDegrees(Left - Right, Width));
                }
            }
            ListLines.Add("Length " + PathReadout.GetLength(Length));
            ListLines.Add("Steepest grade " + SteepestGrade.ToString("0") + " deg");
            ListLines.Add("Side slope " + SteepestSide.ToString("0") + " deg, walkable to " + NavMeshLimits.MaxWalkableSlope.ToString("0"));
            ListLines.Add(GetJunctionSummary());
            if (Problem.Length > 0)
            {
                ListLines.Add(Problem);
            }
        }

        // The span against the longest crossing, how high each bank stands above the water, and the ford depth or the bridge clearance.
        void AddCrossingReadout(List<string> ListLines)
        {
            if (ListPoints.Count < 2)
            {
                ListLines.Add("Pick two dry banks");
                return;
            }
            Vector2 Start = new Vector2(ListPoints[0].Position.X, ListPoints[0].Position.Y);
            Vector2 End = new Vector2(ListPoints[1].Position.X, ListPoints[1].Position.Y);
            float Span = Vector2.Distance(Start, End);
            ListLines.Add("Span " + PathReadout.GetLength(Span) + " of " + RoadCrossing.MaximumSpan.ToString("0"));
            float HighestWater = float.MinValue;
            float DeepestWater = 0f;
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Span / 6f)));
            for (int S = 0; S <= Steps; S++)
            {
                float Ground;
                float Surface;
                if (SampleCrossing(Vector2.Lerp(Start, End, S / Convert.ToSingle(Steps)), out Ground, out Surface) && Surface - Ground > .2f)
                {
                    HighestWater = Math.Max(HighestWater, Surface);
                    DeepestWater = Math.Max(DeepestWater, Surface - Ground);
                }
            }
            if (HighestWater == float.MinValue)
            {
                ListLines.Add("No water between the banks");
                return;
            }

            float StartBank;
            float EndBank;
            float StartSurface;
            float EndSurface;
            SampleCrossing(Start, out StartBank, out StartSurface);
            SampleCrossing(End, out EndBank, out EndSurface);
            ListLines.Add("Banks " + (StartBank - HighestWater).ToString("0.#") + " and " + (EndBank - HighestWater).ToString("0.#") + " above water");
            if (Crossing == RoadCrossing.CrossingKinds.Ford)
            {
                ListLines.Add("Deepest " + DeepestWater.ToString("0.#") + ", wading limit " + RoadCrossing.MaximumFordDepth.ToString("0"));
            }
            else if (PreviewCrossing != null && PreviewCrossing.Kind == RoadCrossing.CrossingKinds.Bridge)
            {
                ListLines.Add("Deck clearance " + (PreviewCrossing.DeckLevel - HighestWater).ToString("0.#") + " above water");
            }
            if (Problem.Length > 0)
            {
                ListLines.Add(Problem);
            }
        }

        // Whether a world point lies on the centerline of a road other than the picked branch.
        bool JoinsOtherRoad(Vector3 At)
        {
            Vector2 Site = new Vector2(At.X, At.Y);
            foreach (Vector2[] ArrayLine in RoadRibbon.Routes)
            {
                for (int P = 1; P < ArrayLine.Length; P++)
                {
                    if (Selection != null && Selection.Source == ArrayLine && P > Selection.First && P <= Selection.Last)
                    {
                        continue;
                    }
                    if (Vector2.DistanceSquared(Site, RoadEdit.Closest(ArrayLine[P - 1], ArrayLine[P], Site)) < 1f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        string GetJunctionSummary()
        {
            bool StartJoins = JoinsOtherRoad(ListShown[0].Position);
            bool EndJoins = JoinsOtherRoad(ListShown[ListShown.Count - 1].Position);
            if (StartJoins && EndJoins)
            {
                return "Both ends join roads";
            }
            if (StartJoins)
            {
                return "Start joins a road, end is free";
            }
            if (EndJoins)
            {
                return "End joins a road, start is free";
            }
            return "Both ends are free";
        }

        // Where a route's end meets another route, so the branches are told apart before one is picked.
        static void DrawNetworkJunctions(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens)
        {
            foreach (Vector2[] ArrayLine in RoadRibbon.Routes)
            {
                if (ArrayLine.Length < 2)
                {
                    continue;
                }
                DrawRouteEndJunction(Batch, Pane, View, Lens, ArrayLine, ArrayLine[0]);
                DrawRouteEndJunction(Batch, Pane, View, Lens, ArrayLine, ArrayLine[ArrayLine.Length - 1]);
            }
        }

        static void DrawRouteEndJunction(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, Vector2[] ArrayOwnLine, Vector2 RouteEnd)
        {
            foreach (Vector2[] ArrayLine in RoadRibbon.Routes)
            {
                if (ArrayLine == ArrayOwnLine)
                {
                    continue;
                }
                for (int P = 1; P < ArrayLine.Length; P++)
                {
                    float Height;
                    if (Vector2.DistanceSquared(RouteEnd, RoadEdit.Closest(ArrayLine[P - 1], ArrayLine[P], RouteEnd)) < 1f && PathReadout.SampleGround(RouteEnd, out Height))
                    {
                        WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, new Vector3(RouteEnd, Height + 1f), RoadTile.DirtWidth * .5f, Color.Gold);
                        return;
                    }
                }
            }
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, bool Hover, bool Insert, Point Pointer, ChunkSurfaceHit Hit)
        {
            List<RiverPoint> Points = new List<RiverPoint>(ListPoints);
            if (Editing && Selection == null)
            {
                DrawNetworkJunctions(Batch, Pane, View, Lens);
                if (Hover)
                {
                    WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, CursorGround.From(Hit.WorldPosition), 5f, Color.Gold);
                }
                return;
            }
            bool PreviewPoint = Crossing == RoadCrossing.CrossingKinds.Automatic || (!Editing && Points.Count < 2);
            if (Hover && PreviewPoint && (!Editing || Insert) && !Dragging && (Selected < 0 || Insert))
            {
                Vector3 At = CursorGround.From(Hit.WorldPosition);
                if (!Editing)
                {
                    At = PointAt(Hit);
                }
                bool Handle = false;
                foreach (RiverPoint Point in Points)
                {
                    Vector3 Pixel = WorldEditorUI.WorldPixel(Point.Position, Pane, View, Lens);
                    if (Pixel.Z > 0f && Pixel.Z < 1f && Vector2.DistanceSquared(new Vector2(Pixel.X, Pixel.Y), Pointer.ToVector2()) <= 100f)
                    {
                        Handle = true;
                        break;
                    }
                }
                if (!Handle && Crossing == RoadCrossing.CrossingKinds.Automatic && NearestMiddleHandle(Pointer, Pane, View, Lens, Width * .5f) > 0)
                {
                    Handle = true;
                }
                if (!Handle || Insert)
                {
                    int Index = Points.Count;
                    if (Insert && Points.Count > 1)
                    {
                        RiverCourse Course = new RiverCourse(Guid.Empty, Points, 0f, Width * .5f);
                        Index = Course.NearestReach(new Vector2(At.X, At.Y));
                    }
                    Points.Insert(Index, new RiverPoint(At, Curved));
                }
                WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, At, 4f, Color.White);
            }
            bool Changed = !Ready || ShownNetwork != RoadRibbon.Routes || ShownPaved != Paved || ListShown.Count != Points.Count;
            for (int P = 0; !Changed && P < Points.Count; P++)
            {
                Changed = Points[P].Position != ListShown[P].Position || Points[P].Curved != ListShown[P].Curved;
            }
            if (Changed)
            {
                Plan(Points);
            }
            Vector2 PreviousSide = Vector2.Zero;
            for (int S = 1; S < ListSurface.Count; S++)
            {
                Color Ink = Color.LightGreen;
                if (ListObstacles[S - 1].Length > 0)
                {
                    Ink = Color.OrangeRed;
                }
                Vector3 Start = ListSurface[S - 1];
                Vector3 End = ListSurface[S];
                Vector2 Delta = new Vector2(End.X - Start.X, End.Y - Start.Y);
                if (Delta.LengthSquared() < .01f)
                {
                    continue;
                }
                Vector2 Side = Vector2.Normalize(new Vector2(-Delta.Y, Delta.X)) * (Width * .5f);
                if (Crossing != RoadCrossing.CrossingKinds.Automatic && S == CrossingSegment)
                {
                    DrawSpan(Batch, Pane, View, Lens, Start, End, Side, Ink);
                    PreviousSide = Side;
                    continue;
                }
                Edge(Batch, Pane, View, Lens, Start, End, Side, Side, Ink);
                Edge(Batch, Pane, View, Lens, Start, End, -Side, -Side, Ink);
                if (S == 1)
                {
                    Edge(Batch, Pane, View, Lens, Start, Start, Side, -Side, Ink);
                }
                else
                {
                    Edge(Batch, Pane, View, Lens, Start, Start, PreviousSide, Side, Ink);
                    Edge(Batch, Pane, View, Lens, Start, Start, -PreviousSide, -Side, Ink);
                }
                if (S == ListSurface.Count - 1)
                {
                    Edge(Batch, Pane, View, Lens, End, End, Side, -Side, Ink);
                }
                PreviousSide = Side;
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, Start, End, Ink);
            }
            foreach (BoxVolume Mark in ListMarks)
            {
                Vector2 Right = new Vector2(MathF.Cos(Mark.Angle), MathF.Sin(Mark.Angle)) * Mark.Width * .5f;
                Vector2 Along = new Vector2(-MathF.Sin(Mark.Angle), MathF.Cos(Mark.Angle)) * Mark.Length * .5f;
                Vector3 A = Mark.Position + new Vector3(Right + Along, 1f);
                Vector3 B = Mark.Position + new Vector3(Right - Along, 1f);
                Vector3 C = Mark.Position + new Vector3(-Right - Along, 1f);
                Vector3 D = Mark.Position + new Vector3(Along - Right, 1f);
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, A, B, Color.OrangeRed);
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, B, C, Color.OrangeRed);
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, C, D, Color.OrangeRed);
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, D, A, Color.OrangeRed);
            }
            for (int P = 0; P < ListPoints.Count; P++)
            {
                Color Ink = Color.White;
                if (Selected == P)
                {
                    Ink = Color.Gold;
                }
                WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, ListPoints[P].Position, 3f, Ink);
            }
            bool Automatic = Crossing == RoadCrossing.CrossingKinds.Automatic;
            DrawHandles(Batch, Pane, View, Lens, Width * .5f, Pointer, Automatic);
            if (Automatic && ListShown.Count >= 2)
            {
                Vector3 First = ListShown[0].Position;
                Vector3 Last = ListShown[ListShown.Count - 1].Position;
                if (JoinsOtherRoad(First))
                {
                    WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, First, Width * .5f, Color.Gold);
                }
                if (JoinsOtherRoad(Last))
                {
                    WorldEditorUI.WorldCircle(Batch, Pane, View, Lens, Last, Width * .5f, Color.Gold);
                }
            }
        }

        void DrawSpan(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, Vector3 Start, Vector3 End, Vector2 Side, Color Ink)
        {
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Vector3.Distance(Start, End) / 12f)));
            Vector3 LastLeft = Start;
            Vector3 LastRight = Start;
            for (int S = 0; S <= Steps; S++)
            {
                Vector3 At = Vector3.Lerp(Start, End, S / Convert.ToSingle(Steps));
                Vector2 Center = new Vector2(At.X, At.Y);
                Sample(Center + Side, out _, out Vector3 Left);
                Sample(Center - Side, out _, out Vector3 Right);
                if (PreviewCrossing != null && Crossing == RoadCrossing.CrossingKinds.Bridge)
                {
                    Left.Z = Math.Max(Left.Z, PreviewCrossing.DeckLevel);
                    Right.Z = Math.Max(Right.Z, PreviewCrossing.DeckLevel);
                }
                if (S > 0)
                {
                    WorldEditorUI.WorldLine(Batch, Pane, View, Lens, LastLeft, Left, Ink);
                    WorldEditorUI.WorldLine(Batch, Pane, View, Lens, LastRight, Right, Ink);
                }
                if (S == 0 || S == Steps || S % 4 == 0)
                {
                    WorldEditorUI.WorldLine(Batch, Pane, View, Lens, Left, Right, Ink);
                }
                LastLeft = Left;
                LastRight = Right;
            }
        }

        static void Edge(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, Vector3 Start, Vector3 End, Vector2 StartOffset, Vector2 EndOffset, Color Ink)
        {
            Vector2 A = new Vector2(Start.X, Start.Y) + StartOffset;
            Vector2 B = new Vector2(End.X, End.Y) + EndOffset;
            if (Sample(A, out _, out Vector3 First) && Sample(B, out _, out Vector3 Last))
            {
                WorldEditorUI.WorldLine(Batch, Pane, View, Lens, First, Last, Ink);
            }
        }
    }
}
