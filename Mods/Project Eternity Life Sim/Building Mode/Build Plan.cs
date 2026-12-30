using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class BuildFloor
    {
        public const float Story = 96f;
        public const float Thickness = 4f;
        public const int Highest = 7;

        public static int Index(float Height)
        {
            if (Height < Story)
            {
                return 0;
            }

            int Floor = (int)(Height / Story);
            if (Floor > Highest)
            {
                return Highest;
            }

            return Floor;
        }

        public static float Surface(int Floor)
        {
            if (Floor < 0)
            {
                Floor = 0;
            }

            return Floor * Story;
        }

        public static int Shift(int Floor, int Direction)
        {
            int Next = Floor + Direction;
            if (Next < 0)
            {
                return 0;
            }

            if (Next > Highest)
            {
                return Highest;
            }

            return Next;
        }

        public static Vector3 SnapCenter(Vector3 Ground, float Tile, bool Grid)
        {
            if (!Grid || Tile <= 0f)
            {
                return new Vector3(Ground.X, Ground.Y, 0f);
            }

            double Spacing = Tile;
            double X = (System.Math.Floor(Ground.X / Spacing) + 0.5d) * Spacing;
            double Y = (System.Math.Floor(Ground.Y / Spacing) + 0.5d) * Spacing;
            return new Vector3(Convert.ToSingle(X), Convert.ToSingle(Y), 0f);
        }

        public static Vector3 SnapCorner(Vector3 Ground, float Tile, bool Grid)
        {
            if (!Grid || Tile <= 0f)
            {
                return new Vector3(Ground.X, Ground.Y, 0f);
            }

            return new Vector3(SnapToStep(Ground.X, Tile), SnapToStep(Ground.Y, Tile), 0f);
        }

        internal static float SnapToStep(float Distance, double Spacing)
        {
            return Convert.ToSingle(System.Math.Round(Distance / Spacing) * Spacing);
        }
    }

    public class BuildResult
    {
        public bool Valid;
        public string Reason;
        public FurnitureItem FurnitureGhost;
        public BuildingItem BuildingGhost;
        public readonly List<FurnitureItem> AddFurniture;
        public readonly List<BuildingItem> AddBuilding;
        public readonly List<FurnitureItem> RemoveFurniture;
        public readonly List<BuildingItem> RemoveBuilding;

        public BuildResult()
        {
            AddFurniture = new List<FurnitureItem>();
            AddBuilding = new List<BuildingItem>();
            RemoveFurniture = new List<FurnitureItem>();
            RemoveBuilding = new List<BuildingItem>();
        }


        public static BuildResult Outside(MapInfo Limit, Vector3 Cursor)
        {
            if (Limit == null || BuildingZones.Allows(Limit, Cursor.X, Cursor.Y))
            {
                return null;
            }

            BuildResult Denied = new BuildResult();
            Denied.Reason = "This spot is outside a building zone.";
            return Denied;
        }

        public static BuildResult Outside(MapInfo.PieceSelection Selection, Vector3 Cursor)
        {
            if (Selection == null)
            {
                return null;
            }

            return Outside(Selection.Chunk, Selection.ToChunk(Cursor));
        }

        public void Apply(MapInfo.PieceSelection Selection)
        {
            Apply(Selection, true);
        }

        internal void Apply(MapInfo.PieceSelection Selection, bool AlignWithGround)
        {
            if (Selection == null || !Valid)
            {
                return;
            }

            for (int A = 0; A < AddFurniture.Count; A++)
            {
                if (AlignWithGround)
                {
                    BuildPlan.AlignGroundDressing(AddFurniture[A], Selection);
                }
                BoxPlace.Keep(Selection, AddFurniture[A]);
            }

            for (int A = 0; A < AddBuilding.Count; A++)
            {
                BoxPlace.Keep(Selection, AddBuilding[A]);
            }

            for (int R = 0; R < RemoveFurniture.Count; R++)
            {
                BoxPlace.Drop(Selection.Chunk, RemoveFurniture[R]);
            }

            for (int R = 0; R < RemoveBuilding.Count; R++)
            {
                BoxPlace.Drop(Selection.Chunk, RemoveBuilding[R]);
            }
        }
    }

    public static class BuildPlan
    {

        const float MountClearance = 0.72f;
        // How far above the point under the pointer the ground may lie, so a pointer on a cave floor finds that floor and not the surface.
        const float PointerFloorReach = 8f;
        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            float Angle = 0f)
        {
            return Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings, Angle, null);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            float Angle = 0f)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings, Angle, null);
        }

        internal static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture,
            IList<BuildingItem> Buildings, float Angle, MapInfo.PieceSelection Selection)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings, false, Angle, Selection);
        }

        internal static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture,
            IList<BuildingItem> Buildings, float Angle, MapInfo.PieceSelection Selection)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings, true, Angle, Selection);
        }

        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            MapInfo Limit)
        {
            BuildResult Shown = Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings);
            Seat(Shown, Limit);
            return Gate(Shown, Limit, Cursor);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            MapInfo Limit)
        {
            BuildResult Denied = BuildResult.Outside(Limit, Cursor);
            if (Denied != null)
            {
                BuildResult Shown = Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings);
                Seat(Shown, Limit);
                if (Shown != null)
                {
                    Denied.FurnitureGhost = Shown.FurnitureGhost;
                }
                return Denied;
            }

            BuildResult Result = Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Furniture, Buildings);
            Seat(Result, Limit);
            return Result;
        }

        static void Seat(BuildResult Result, MapInfo Limit)
        {
            if (Result == null || Limit == null || Limit.Heights == null)
            {
                return;
            }

            Seat(Result.FurnitureGhost, Limit);
            for (int A = 0; A < Result.AddFurniture.Count; A++)
            {
                Seat(Result.AddFurniture[A], Limit);
            }
        }

        static void Seat(FurnitureItem Piece, MapInfo Limit)
        {
            if (Piece == null || Piece.Floor > 0 || Piece.Interaction == BuiltLadder.Name || IsWallDressing(Piece) || IsBeamCorner(Piece) || HangingChains.IsMounted(Piece))
            {
                return;
            }

            float Ground;
            float SlopeX;
            float SlopeY;
            if (!Limit.Heights.Sample(Piece.Position.X, Piece.Position.Y, out Ground, out SlopeX, out SlopeY))
            {
                return;
            }

            Piece.Position = new Vector3(Piece.Position.X, Piece.Position.Y, Ground);
        }

        internal static void AlignGroundDressing(FurnitureItem Piece, MapInfo.PieceSelection Selection)
        {
            if (Piece == null || Piece.Kind != BoxKind.Passable || Selection == null || IsWallDressing(Piece) || HangingChains.IsMounted(Piece))
            {
                return;
            }

            Vector3 ChunkPoint = Selection.ToChunk(Piece.Position);
            float Top = HeightField.FeetBelow(Selection.Chunk, ChunkPoint.X, ChunkPoint.Y, Selection.Point.Z + PointerFloorReach);
            if (Piece.Floor > 0)
            {
                Top = float.NegativeInfinity;
            }

            foreach (BuildingItem Floor in Selection.Buildings)
            {
                if (Floor.Kind != BuildingKind.Floor || Floor.Floor != Piece.Floor || !Floor.FootprintContains(Piece.Position.X, Piece.Position.Y))
                {
                    continue;
                }

                float Surface = Floor.Position.Z;
                if (Floor.WalkTriangleCount() > 0)
                {
                    Surface = Floor.WalkHeightAt(Piece.Position.X, Piece.Position.Y);
                }
                else if (!Floor.HasWalkSurface())
                {
                    Surface += Floor.Height;
                }
                Top = System.Math.Max(Top, Surface);
            }

            if (!float.IsFinite(Top))
            {
                Top = BuildFloor.Surface(Piece.Floor);
            }

            Piece.Position = new Vector3(Piece.Position.X, Piece.Position.Y, Top);
        }

        static bool IsWallDressing(FurnitureItem Piece)
        {
            if (Piece.Kind != BoxKind.Passable)
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && (Card.Rule == PlaceRule.Wall || Card.Rule == PlaceRule.Noticeboard);
        }

        static BuildResult Gate(BuildResult Shown, MapInfo Limit, Vector3 Cursor)
        {
            BuildResult Denied = BuildResult.Outside(Limit, Cursor);
            if (Denied == null)
            {
                return Shown;
            }

            if (Shown != null)
            {
                Denied.FurnitureGhost = Shown.FurnitureGhost;
            }

            return Denied;
        }

        static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            bool Final, float Angle, MapInfo.PieceSelection Selection, bool AlignFloor = false, FurnitureItem Existing = null, float GridSpacing = 0f)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            BuildResult Result = new BuildResult();
            FurnitureItem Piece = Existing;
            if (Piece == null)
            {
                Piece = MakeFurniture(Item, Cursor, Floor, Grid, Tile);
            }
            else
            {
                Piece = (FurnitureItem)CatalogLayout.Clone(Existing);
                Vector3 At = BuildFloor.SnapCenter(Cursor, GridSpacing, Grid);
                Piece.SetTransform(new Vector3(At.X, At.Y, Cursor.Z), Angle);
                Piece.Floor = Floor;
            }
            Result.FurnitureGhost = Piece;
            if (Piece == null)
            {
                Result.Reason = "Unknown piece";
                return Result;
            }

            CatalogItem Card = BuildCatalog.Find(Item);
            PlaceRule Rule;
            if (Card == null)
            {
                Rule = PlaceRule.Floor;
            }
            else
            {
                Rule = Card.Rule;
            }
            Piece.Angle = Angle;
            // New rock pieces start on the ground under the pointer; the editor then fits them to the rock face it points at. A rock piece
            // being moved keeps its tilt, so it stays at the pointer instead.
            bool IsRockPiece = RockMount.IsRockRule(Rule);
            bool StandsOnGround = Rule == PlaceRule.Floor || (IsRockPiece && Existing == null);
            if ((AlignFloor && StandsOnGround) || Card != null && (Card.AlignWithFloor || Card.CookingStation || Card.DrinkServiceSide == DrinkServiceSides.Back))
            {
                AlignToFloor(Piece, Buildings, Selection);
            }
            if (Card != null && Card.CounterSection)
            {
                SnapCounter(Piece, Card, Cursor, Tile, Furniture, Buildings, Selection);
            }
            if (Rule == PlaceRule.Hanging)
            {
                Result.Reason = HangingChains.Place(Piece, Card, Cursor, Tile, Furniture, Buildings, Selection);
                if (Result.Reason != null)
                {
                    return Result;
                }
            }
            else if (Rule == PlaceRule.BeamCorner)
            {
                Result.Reason = PlaceBeamCorner(Piece, Card, Cursor, Tile, Furniture, Buildings);
                if (Result.Reason != null)
                {
                    return Result;
                }
            }
            else if (Rule == PlaceRule.Ladder)
            {
                Result.Reason = BuiltLadder.Place(Piece, Card, Cursor, Tile, Furniture, Buildings, Selection);
                if (Result.Reason != null)
                {
                    return Result;
                }
            }
            else if (Rule == PlaceRule.Surface)
            {
                string Why;
                if (!Seat(Piece, Furniture, Cursor, out Why))
                {
                    Result.Reason = Why;
                    return Result;
                }
            }
            else if (Rule == PlaceRule.Noticeboard)
            {
                Result.Reason = NoticeboardNotes.Place(Piece, Card, Cursor, Tile, Furniture);
                if (Result.Reason != null)
                {
                    return Result;
                }
            }
            else if (Rule == PlaceRule.Wall)
            {
                string Why;
                if (!Hang(Piece, Buildings, Cursor, Floor, Tile, out Why))
                {
                    Result.Reason = Why;
                    return Result;
                }

                if (Piece.Kind != BoxKind.Passable && Crowded(InFront(Piece, Tile), Furniture))
                {
                    Result.Reason = "Something blocks it";
                    return Result;
                }
            }
            else if (IsRockPiece)
            {
                // Cave dressing rests on rock and may sink into other cave pieces, so it needs neither a floor nor free space.
            }
            else if (Rule == PlaceRule.Ceiling)
            {
                Piece.Position = new Vector3(Piece.Position.X, Piece.Position.Y, BuildFloor.Surface(Floor) + BuildFloor.Story - Piece.Height);
                if (!FurnitureSupported(Piece, Buildings))
                {
                    Result.Reason = "Needs a floor";
                    return Result;
                }

                if (FurnitureBlocked(Piece, Furniture, Buildings))
                {
                    Result.Reason = "Not on a wall or another piece";
                    return Result;
                }
            }
            else if (!FurnitureSupported(Piece, Buildings))
            {
                Result.Reason = "Needs a floor";
                return Result;
            }
            else if (FurnitureBlocked(Piece, Furniture, Buildings))
            {
                Result.Reason = "Not on a wall or another piece";
                return Result;
            }

            Result.Valid = true;
            if (Final)
            {
                Result.AddFurniture.Add(Piece);
            }

            return Result;
        }

        internal static BuildResult Remount(FurnitureItem Existing, MapInfo.PieceSelection Selection, int Floor, bool Grid, float Tile, float GridSpacing)
        {
            return Commit(Existing.Interaction, Selection.Point, Selection.Point, false, Floor, Grid, Tile, Selection.Furniture, Selection.Buildings, false, Existing.Angle, Selection, true, Existing, GridSpacing);
        }

        internal static BuildResult EditorPlacement(string Item, MapInfo.PieceSelection Selection, int Floor, bool Grid, float Tile, float Angle)
        {
            return Commit(Item, Selection.Point, Selection.Point, false, Floor, Grid, Tile, Selection.Furniture, Selection.Buildings, true, Angle, Selection, true);
        }

        static void AlignToFloor(FurnitureItem Piece, IList<BuildingItem> Buildings, MapInfo.PieceSelection Selection = null)
        {
            float Top = FloorTop(Piece.Position, Piece.Floor, Buildings);

            if (!float.IsFinite(Top) && Piece.Floor == 0 && Selection != null && Selection.Chunk.Heights != null)
            {
                Vector3 ChunkPoint = Selection.ToChunk(Piece.Position);
                Top = HeightField.FeetBelow(Selection.Chunk, ChunkPoint.X, ChunkPoint.Y, Selection.Point.Z + PointerFloorReach);
            }

            if (float.IsFinite(Top))
            {
                Piece.Position = new Vector3(Piece.Position.X, Piece.Position.Y, Top);
            }
        }

        static float FloorTop(Vector3 At, int Story, IList<BuildingItem> Buildings)
        {
            float Top = float.NegativeInfinity;
            if (Buildings != null)
            {
                foreach (BuildingItem Floor in Buildings)
                {
                    if (Floor.Kind != BuildingKind.Floor || Floor.Floor != Story || !Floor.FootprintContains(At.X, At.Y))
                    {
                        continue;
                    }

                    Top = System.Math.Max(Top, Floor.WalkHeightAt(At.X, At.Y));
                }
            }
            return Top;
        }

        internal static FurnitureItem MakeFurniture(string Item, Vector3 Cursor, int Floor, bool Grid, float Tile)
        {
            Vector3 At = BuildFloor.SnapCenter(Cursor, Tile, Grid);
            FurnitureItem Box = new FurnitureItem();
            Box.Floor = Floor;
            Box.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
            Box.Interaction = Item;
            if (Item == "Bed" || Item == "Fridge")
            {
                Box.Kind = BoxKind.SmallCube;
                Box.Width = Tile * 0.75f;
                Box.Length = Tile * 0.75f;
                if (Item == "Bed")
                {
                    Box.Height = Tile * 0.4f;
                }
                else
                {
                    Box.Height = Tile * 0.8f;
                }
                Paint(Box);
                return Box;
            }

            CatalogItem Card = BuildCatalog.Find(Item);
            float Span = 0.75f;
            float Depth = 0.75f;
            float Rise = 0.6f;
            if (Card != null)
            {
                if (Card.Span > 0f)
                {
                    Span = Card.Span;
                }

                if (Card.Depth > 0f)
                {
                    Depth = Card.Depth;
                }

                if (Card.Rise > 0f)
                {
                    Rise = Card.Rise;
                }
            }

            float Fit = BuildCatalog.FitOf(Card);
            Box.Kind = BoxKind.SmallCube;
            Box.Width = Tile * Span * Fit;
            Box.Length = Tile * Depth * Fit;
            Box.Height = Tile * Rise * Fit;
            Paint(Box);
            return Box;
        }

        static void Paint(FurnitureItem Box)
        {
            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            if (Card == null)
            {
                return;
            }

            Box.Kind = Card.Kind;
            Box.Swatch = Card.Swatch;
            Box.Price = Card.Price;
            Box.Model = Card.Model;
            Box.ModelMeters = Card.ModelMeters;
            Box.ModelShift = Card.ModelShift;
        }

        public static FurnitureItem FurnitureAt(IList<FurnitureItem> Boxes, Vector3 Ground, int Floor)
        {
            FurnitureItem Notice = NoticeboardNotes.At(Boxes, Ground, Floor);
            if (Notice != null)
            {
                return Notice;
            }

            FurnitureItem Best = null;
            float BestDistance = 28f;
            if (Boxes == null)
            {
                return null;
            }

            for (int B = 0; B < Boxes.Count; B++)
            {
                FurnitureItem Box = Boxes[B];
                if (Box.Floor != Floor || Box.Kind == BoxKind.DoorLeaf || NoticeboardNotes.IsNote(Box))
                {
                    continue;
                }

                if (!Box.FootprintContains(Ground.X, Ground.Y))
                {
                    float DX = Ground.X - Box.Position.X;
                    float DY = Ground.Y - Box.Position.Y;
                    float Distance = (float)System.Math.Sqrt(DX * DX + DY * DY);
                    if (Distance > BestDistance)
                    {
                        continue;
                    }

                    BestDistance = Distance;
                }

                Best = Box;
            }

            return Best;
        }

        public static string Refuse(FurnitureItem Piece, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            if (Piece == null)
            {
                return "Nothing to place";
            }

            Vector3 Cursor = Piece.Position;
            if (NoticeboardNotes.IsNote(Piece))
            {
                Cursor.Z += Piece.Height * .5f;
            }
            return Refuse(Piece, Furniture, Buildings, Cursor, 32f);
        }

        internal static string Refuse(FurnitureItem Piece, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Cursor, float Tile, MapInfo.PieceSelection Selection = null)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card != null && Card.Rule == PlaceRule.Noticeboard)
            {
                return NoticeboardNotes.Place(Piece, Card, Cursor, Tile, Furniture);
            }
            if (IsWallDressing(Piece) || (Card != null && Card.GroundedWallMount))
            {
                if (!Hang(Piece, Buildings, Cursor, Piece.Floor, Tile, out string Reason))
                {
                    return Reason;
                }
                if (Card.GroundedWallMount && Crowded(InFront(Piece, Tile), Furniture, Piece))
                {
                    return "Something blocks it";
                }
                return null;
            }

            if (Card != null && Card.Rule == PlaceRule.Surface)
            {
                if (!Seat(Piece, Furniture, Cursor, out string Reason))
                {
                    return Reason;
                }
                return null;
            }

            if (Card != null && Card.Rule == PlaceRule.Hanging)
            {
                return HangingChains.Place(Piece, Card, Cursor, Tile, Furniture, Buildings, Selection);
            }

            if (Card != null && Card.Rule == PlaceRule.BeamCorner)
            {
                return PlaceBeamCorner(Piece, Card, Cursor, Tile, Furniture, Buildings);
            }

            if (Card != null && Card.Rule == PlaceRule.Ladder)
            {
                return BuiltLadder.Place(Piece, Card, Cursor, Tile, Furniture, Buildings, Selection);
            }

            if (Card != null && Card.AlignWithFloor)
            {
                AlignToFloor(Piece, Buildings, Selection);
            }

            if (!FurnitureSupported(Piece, Buildings))
            {
                return "Needs a floor";
            }

            if (FurnitureBlocked(Piece, Furniture, Buildings))
            {
                return "Not on a wall or another piece";
            }

            return null;
        }

        public static bool FurnitureSupported(FurnitureItem Piece, IList<BuildingItem> Buildings)
        {
            if (Piece == null || Piece.Floor <= 0)
            {
                return true;
            }

            return FloorUnder(Buildings, Piece.Position, Piece.Floor);
        }

        static bool FloorUnder(IList<BuildingItem> Buildings, Vector3 At, int Floor)
        {
            if (Buildings == null)
            {
                return false;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                BuildingItem Box = Buildings[B];
                if (Box.Kind == BuildingKind.Floor && Box.Floor == Floor && Box.FootprintContains(At.X, At.Y))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool FurnitureBlocked(FurnitureItem Piece, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            if (Piece == null || Piece.Kind == BoxKind.Passable)
            {
                return false;
            }

            if (Furniture != null)
            {
                for (int F = 0; F < Furniture.Count; F++)
                {
                    FurnitureItem Other = Furniture[F];
                    if (object.ReferenceEquals(Other, Piece) || Other.Kind == BoxKind.Passable)
                    {
                        continue;
                    }

                    if (VolumesOverlap(Piece.Body, Other.Body) && !CountersJoin(Piece, Other, -1) && !CountersJoin(Piece, Other, 1))
                    {
                        return true;
                    }
                }
            }

            if (Buildings != null)
            {
                for (int B = 0; B < Buildings.Count; B++)
                {
                    BuildingItem Other = Buildings[B];
                    if (Other.Kind == BuildingKind.Floor || Other.Kind == BuildingKind.Stairs)
                    {
                        continue;
                    }

                    if (VolumesOverlap(Piece.Body, Other.Body) && !FitsUnderSlopes(Piece, Other))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Whether the building is a roof whose model carries its own surfaces, and the furniture is lower than all of them where it stands.
        static bool FitsUnderSlopes(FurnitureItem Piece, BuildingItem Building)
        {
            if (Building.Kind != BuildingKind.Roof || Building.SolidTriangleCount() == 0)
            {
                return false;
            }

            Vector2 Center = new Vector2(Piece.Position.X, Piece.Position.Y);
            Vector2 Side = new Vector2(System.MathF.Cos(Piece.Angle), System.MathF.Sin(Piece.Angle));
            Vector2 Forward = new Vector2(-Side.Y, Side.X);
            Vector2 HalfSize = new Vector2(Piece.Width, Piece.Length) * 0.5f;
            float Top = Piece.Position.Z + Piece.Height;
            foreach (PieceTriangle Slope in Building.SolidTriangles())
            {
                float LowestHeight = -Slope.HeightWithin(Center, Side, Forward, HalfSize, -1f);
                if (LowestHeight < Top)
                {
                    return false;
                }
            }

            return true;
        }

        static bool IsBeamCorner(FurnitureItem Piece)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && Card.Rule == PlaceRule.BeamCorner;
        }

        static string PlaceBeamCorner(FurnitureItem Piece, CatalogItem Card, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            if (Buildings == null)
            {
                return "Aim at a bar beam end";
            }

            float BestDistance = Tile * Tile * .09f;
            BoxVolume Best = new BoxVolume();
            BuildingItem Host = null;
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem Beam in Buildings)
            {
                if (Beam.Floor != Piece.Floor || !WallPlan.IsBarBeam(Beam))
                {
                    continue;
                }
                for (int Side = -1; Side <= 1; Side += 2)
                {
                    if (Side > 0 && Beam.Kind == BuildingKind.Beam)
                    {
                        break;
                    }
                    BoxVolume Mount = BeamCornerPose(Card, Beam, Side, Tile);
                    float Distance = Vector2.DistanceSquared(Point, new Vector2(Mount.Position.X, Mount.Position.Y));
                    if (Distance >= BestDistance || Crowded(Mount, Furniture, Piece))
                    {
                        continue;
                    }

                    bool Blocked = false;
                    foreach (BuildingItem Obstacle in Buildings)
                    {
                        if ((Obstacle.Kind == BuildingKind.Wall || Obstacle.Kind == BuildingKind.Door || Obstacle.Kind == BuildingKind.Window || Obstacle.Kind == BuildingKind.Floor)
                            && VolumesOverlap(Mount, Obstacle.Body, .05f))
                        {
                            Blocked = true;
                            break;
                        }
                    }
                    if (!Blocked)
                    {
                        BestDistance = Distance;
                        Best = Mount;
                        Host = Beam;
                    }
                }
            }

            if (Host == null)
            {
                return "Aim at a clear bar beam end";
            }

            Piece.Position = Best.Position;
            Piece.Angle = Best.Angle;
            Piece.Width = Best.Width;
            Piece.Length = Best.Length;
            Piece.Height = Best.Height;
            return null;
        }

        static BoxVolume BeamCornerPose(CatalogItem Card, BuildingItem Beam, int Side, float Tile)
        {
            bool Overhead = Beam.Kind == BuildingKind.OverheadBeam;
            float BeamDepth = Beam.Length;
            float CornerDepth = Card.Depth;
            if (Overhead)
            {
                BeamDepth = Beam.Height;
                CornerDepth = Card.Rise;
            }

            float Scale = System.MathF.Max(Tile, System.MathF.Max(Beam.Width / Card.Span, BeamDepth / CornerDepth));
            BoxVolume Mount = new BoxVolume();
            Mount.Width = Card.Span * Scale;
            Mount.Length = Card.Depth * Scale;
            Mount.Height = Card.Rise * Scale;
            Mount.Angle = Beam.Angle;
            Mount.Floor = Beam.Floor;
            float BeamTop = Beam.Position.Z + Beam.Height;
            if (Overhead)
            {
                Vector3 Along = new Vector3(-System.MathF.Sin(Beam.Angle), System.MathF.Cos(Beam.Angle), 0f);
                Mount.Position = new Vector3(Beam.Position.X, Beam.Position.Y, BeamTop - Mount.Height) + Along * (Side * Beam.Length * .5f);
            }
            else
            {
                Mount.Position = new Vector3(Beam.Position.X, Beam.Position.Y, BeamTop - Mount.Height * .5f);
            }
            return Mount;
        }

        internal static bool BeamCornerOn(FurnitureItem Piece, BuildingItem Beam)
        {
            if (Piece.Floor != Beam.Floor || !IsBeamCorner(Piece))
            {
                return false;
            }

            if (Beam.Kind == BuildingKind.Beam)
            {
                Vector3 Top = Beam.Position + Vector3.UnitZ * (Beam.Height - Piece.Height * .5f);
                return Vector3.DistanceSquared(Piece.Position, Top) < .01f;
            }

            Vector3 Along = new Vector3(-System.MathF.Sin(Beam.Angle), System.MathF.Cos(Beam.Angle), 0f) * (Beam.Length * .5f);
            Vector3 At = Beam.Position + Vector3.UnitZ * (Beam.Height - Piece.Height);
            return Vector3.DistanceSquared(Piece.Position, At + Along) < .01f || Vector3.DistanceSquared(Piece.Position, At - Along) < .01f;
        }

        static void SnapCounter(FurnitureItem Piece, CatalogItem Card, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, MapInfo.PieceSelection Selection)
        {
            if (Furniture == null)
            {
                return;
            }

            float BestDistance = Tile * Tile * .25f;
            Vector3 Unsnapped = Piece.Position;
            Vector3 BestPosition = Unsnapped;
            Vector2 Pointer = new Vector2(Cursor.X, Cursor.Y);
            foreach (FurnitureItem Other in Furniture)
            {
                CatalogItem Host = BuildCatalog.Find(Other.Interaction);
                if (Host == null || !Host.CounterSection || !CounterSectionsMate(Card, Host) || !CountersAligned(Piece, Other))
                {
                    continue;
                }

                for (int Side = -1; Side <= 1; Side += 2)
                {
                    Vector3 Join = CounterOffset(Piece, Card, Side);
                    Vector3 OtherJoin = CounterOffset(Other, Host, -Side);
                    if (!float.IsFinite(Join.X) || !float.IsFinite(OtherJoin.X))
                    {
                        continue;
                    }

                    Vector3 Snapped = Other.Position + OtherJoin - Join;
                    float Distance = Vector2.DistanceSquared(Pointer, new Vector2(Snapped.X, Snapped.Y));
                    if (Distance >= BestDistance)
                    {
                        continue;
                    }

                    Piece.Position = new Vector3(Snapped.X, Snapped.Y, Unsnapped.Z);
                    AlignToFloor(Piece, Buildings, Selection);
                    if (System.MathF.Abs(Piece.Position.Z - Other.Position.Z) <= .05f && !FurnitureBlocked(Piece, Furniture, Buildings))
                    {
                        BestDistance = Distance;
                        BestPosition = Piece.Position;
                    }
                    Piece.Position = Unsnapped;
                }
            }
            Piece.Position = BestPosition;
        }

        static Vector3 CounterOffset(FurnitureItem Piece, CatalogItem Card, int Side)
        {
            float Along = Card.CounterRightJoin;
            if (Side < 0)
            {
                Along = Card.CounterLeftJoin;
            }

            float Scale = Piece.Height / Piece.ModelMeters;
            float C = System.MathF.Cos(Piece.Angle);
            float S = System.MathF.Sin(Piece.Angle);
            return new Vector3(Along * C - Card.CounterJoinDepth * S, Along * S + Card.CounterJoinDepth * C, 0f) * Scale;
        }

        static bool CountersAligned(FurnitureItem First, FurnitureItem Second)
        {
            return First.Floor == Second.Floor && System.MathF.Abs(MathHelper.WrapAngle(First.Angle - Second.Angle)) <= .001f;
        }

        static bool CounterSectionsMate(CatalogItem First, CatalogItem Second)
        {
            bool FirstIsMiddle = float.IsFinite(First.CounterLeftJoin) && float.IsFinite(First.CounterRightJoin);
            bool SecondIsMiddle = float.IsFinite(Second.CounterLeftJoin) && float.IsFinite(Second.CounterRightJoin);
            return FirstIsMiddle != SecondIsMiddle;
        }

        static bool CountersJoin(FurnitureItem First, FurnitureItem Second, int Side)
        {
            CatalogItem FirstCard = BuildCatalog.Find(First.Interaction);
            CatalogItem SecondCard = BuildCatalog.Find(Second.Interaction);
            if (FirstCard == null || SecondCard == null || !FirstCard.CounterSection || !SecondCard.CounterSection || !CounterSectionsMate(FirstCard, SecondCard) || !CountersAligned(First, Second))
            {
                return false;
            }

            Vector3 FirstJoin = First.Position + CounterOffset(First, FirstCard, Side);
            Vector3 SecondJoin = Second.Position + CounterOffset(Second, SecondCard, -Side);
            return Vector3.DistanceSquared(FirstJoin, SecondJoin) <= .05f * .05f;
        }

        internal static FurnitureItem CounterNeighbor(FurnitureItem Counter, IList<FurnitureItem> Furniture, int Side)
        {
            foreach (FurnitureItem Other in Furniture)
            {
                if (Other != Counter && CountersJoin(Counter, Other, Side))
                {
                    return Other;
                }
            }
            return null;
        }

        static bool Seat(FurnitureItem Piece, IList<FurnitureItem> Furniture, Vector3 Cursor, out string Reason)
        {
            Reason = "Needs a surface";
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            FurnitureItem Host = SurfaceUnder(Furniture, Piece, Cursor, Card != null && Card.FitsRecessOnly);
            if (Host == null)
            {
                return false;
            }

            CatalogItem HostCard = BuildCatalog.Find(Host.Interaction);
            bool Flat = Card != null && Card.FlatTableProp;
            if (HostCard.RecessProp == Piece.Interaction)
            {
                Piece.Position = new Vector3(Host.Position.X, Host.Position.Y, Piece.Position.Z);
                if (Flat)
                {
                    Piece.Angle = Host.Angle;
                }
            }
            else if (HostCard.Rule == PlaceRule.Wall)
            {
                Piece.Position = new Vector3(Cursor.X, Cursor.Y, Piece.Position.Z);
            }

            float Top = MountedTop(Host, HostCard, Piece, Flat, Cursor, Furniture);
            if (!float.IsFinite(Top))
            {
                Reason = "Doesn't fit";
                return false;
            }

            float HeightTolerance = .5f;
            if (Flat)
            {
                HeightTolerance = .005f;
            }
            Piece.Position = new Vector3(Piece.Position.X, Piece.Position.Y, Top);
            Piece.Floor = Host.Floor;
            if (Crowded(Piece.Body, Furniture, Host, HeightTolerance))
            {
                Reason = "Something blocks it";
                return false;
            }

            return true;
        }

        static float MountedTop(FurnitureItem Host, CatalogItem HostCard, FurnitureItem Piece, bool Flat, Vector3 Cursor, IList<FurnitureItem> Furniture)
        {
            float Top;
            if (HostCard.CounterSection)
            {
                Top = CounterSurfaceHeight(Host, Piece, Furniture);
            }
            else
            {
                if (!Fits(Piece, Host))
                {
                    return float.NegativeInfinity;
                }
                Top = SurfacePlacementHeight(Host, Piece, Flat, HostCard, Cursor);
            }
            if (Flat)
            {
                // Keep paper above the contact plane to avoid flicker.
                Top += .02f;
            }
            return Top;
        }

        static bool AcceptsSurfaceProp(FurnitureItem Piece, CatalogItem HostCard, bool RecessOnly)
        {
            return HostCard != null && (HostCard.RecessProp == Piece.Interaction || !RecessOnly && HostCard.Page == CatalogPage.Surfaces);
        }

        internal static FurnitureItem SupportingFurniture(FurnitureItem Piece, IList<FurnitureItem> Furniture)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card == null || Card.Rule != PlaceRule.Surface)
            {
                return null;
            }
            FurnitureItem Support = null;
            float Nearest = StructureWorld.Touch;
            foreach (FurnitureItem Host in Furniture)
            {
                if (Host == Piece || Host.Floor != Piece.Floor || !Host.FootprintContains(Piece.Position.X, Piece.Position.Y))
                {
                    continue;
                }
                CatalogItem HostCard = BuildCatalog.Find(Host.Interaction);
                if (!AcceptsSurfaceProp(Piece, HostCard, Card.FitsRecessOnly))
                {
                    continue;
                }
                float Top = MountedTop(Host, HostCard, Piece, Card.FlatTableProp, Piece.Position, Furniture);
                float Distance = System.MathF.Abs(Piece.Position.Z - Top);
                if (Distance <= Nearest)
                {
                    Support = Host;
                    Nearest = Distance;
                }
            }
            return Support;
        }

        static float CounterSurfaceHeight(FurnitureItem Host, FurnitureItem Piece, IList<FurnitureItem> Furniture)
        {
            FurnitureItem Left = CounterNeighbor(Host, Furniture, -1);
            FurnitureItem Right = CounterNeighbor(Host, Furniture, 1);
            float C = System.MathF.Cos(Piece.Angle);
            float S = System.MathF.Sin(Piece.Angle);
            Vector2 Center = new Vector2(Piece.Position.X, Piece.Position.Y);
            Vector2 HalfWidth = new Vector2(C, S) * (Piece.Width * .5f);
            Vector2 HalfDepth = new Vector2(-S, C) * (Piece.Length * .5f);
            float Top = float.NegativeInfinity;
            float Bottom = float.PositiveInfinity;
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    Vector2 Point = Center + HalfWidth * X + HalfDepth * Y;
                    float Height = CounterTopAt(Host, Point);
                    Height = System.MathF.Max(Height, CounterTopAt(Left, Point));
                    Height = System.MathF.Max(Height, CounterTopAt(Right, Point));
                    if (!float.IsFinite(Height))
                    {
                        return Height;
                    }
                    Top = System.MathF.Max(Top, Height);
                    Bottom = System.MathF.Min(Bottom, Height);
                }
            }

            // The authored plank edges are slightly bevelled. A wider height difference cannot support a flat base.
            if (Top - Bottom > .4f)
            {
                return float.NegativeInfinity;
            }
            return Top;
        }

        static float CounterTopAt(FurnitureItem Counter, Vector2 Point)
        {
            if (Counter == null || Counter.ModelMeters <= 0f)
            {
                return float.NegativeInfinity;
            }

            PieceTriangle[] ArraySurface = BuildCatalog.PlacementSurface(Counter.Model);
            if (ArraySurface == null)
            {
                return float.NegativeInfinity;
            }

            Counter.MapToLocal(Point.X, Point.Y, out float Along, out float Across);
            float Scale = Counter.Height / Counter.ModelMeters;
            Vector2 Local = new Vector2(Along / Scale - Counter.ModelShift.X, Across / Scale - Counter.ModelShift.Z);
            float Height = float.NegativeInfinity;
            foreach (PieceTriangle Surface in ArraySurface)
            {
                Height = System.MathF.Max(Height, Surface.HeightAt(Local.X, Local.Y));
            }
            return Counter.Position.Z + (Height + Counter.ModelShift.Y) * Scale;
        }

        static float SurfacePlacementHeight(FurnitureItem Host, FurnitureItem Piece, bool Flat, CatalogItem HostCard, Vector3 Cursor)
        {
            PieceTriangle[] ArraySurface = BuildCatalog.PlacementSurface(Host.Model);
            if (ArraySurface == null || ArraySurface.Length == 0 || Host.ModelMeters <= 0f)
            {
                return Host.Position.Z + Host.Height;
            }

            Host.MapToLocal(Piece.Position.X, Piece.Position.Y, out float Along, out float Across);
            float Scale = Host.Height / Host.ModelMeters;
            Vector2 Center = new Vector2(Along / Scale - Host.ModelShift.X, Across / Scale - Host.ModelShift.Z);
            if (HostCard.RequireTabletopAtCenter)
            {
                float CenterHeight = float.NegativeInfinity;
                foreach (PieceTriangle Surface in ArraySurface)
                {
                    CenterHeight = System.MathF.Max(CenterHeight, Surface.HeightAt(Center.X, Center.Y));
                }
                if (!float.IsFinite(CenterHeight))
                {
                    return CenterHeight;
                }
            }
            float Angle = Piece.Angle - Host.Angle;
            Vector2 Side = new Vector2(System.MathF.Cos(Angle), System.MathF.Sin(Angle));
            Vector2 Forward = new Vector2(-Side.Y, Side.X);
            if (HostCard.GroundedWallMount)
            {
                float Aim = (Cursor.Z - Host.Position.Z) / Scale - Host.ModelShift.Y;
                Vector2 HalfSize = new Vector2(Piece.Width, Piece.Length) * (.5f / Scale);
                float Shelf = ShelfHeight(ArraySurface, BuildCatalog.PlacementOcclusion(Host.Model), Center, Side * HalfSize.X, Forward * HalfSize.Y, Aim, Piece.Height / Scale);
                return Host.Position.Z + (Shelf + Host.ModelShift.Y) * Scale;
            }
            if (Flat)
            {
                Vector2 HalfSize = new Vector2(Piece.Width, Piece.Length) * (.5f / Scale);
                float Contact = float.NegativeInfinity;
                foreach (PieceTriangle Surface in ArraySurface)
                {
                    Contact = System.MathF.Max(Contact, Surface.HeightWithin(Center, Side, Forward, HalfSize));
                }
                return Host.Position.Z + (Contact + Host.ModelShift.Y) * Scale;
            }

            Vector2 SampleWidth = Side * (Piece.Width * .25f / Scale);
            Vector2 SampleDepth = Forward * (Piece.Length * .25f / Scale);
            float Top = float.NegativeInfinity;
            // Sample the center and the area around the base so dishes bridge small plank seams and folds.
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    Vector2 Point = Center + SampleWidth * X + SampleDepth * Y;
                    foreach (PieceTriangle Surface in ArraySurface)
                    {
                        Top = System.MathF.Max(Top, Surface.HeightAt(Point.X, Point.Y));
                    }
                }
            }

            return Host.Position.Z + (Top + Host.ModelShift.Y) * Scale;
        }

        static float ShelfHeight(PieceTriangle[] ArraySurface, PieceTriangle[] ArrayMesh, Vector2 Center, Vector2 HalfWidth, Vector2 HalfDepth, float Aim, float Rise)
        {
            float Height = float.NegativeInfinity;
            float Nearest = float.PositiveInfinity;
            foreach (PieceTriangle Board in ArraySurface)
            {
                float Level = Board.HeightAt(Center.X, Center.Y);
                float Distance = System.MathF.Abs(Level - Aim);
                if (Distance < Nearest)
                {
                    Height = Level;
                    Nearest = Distance;
                }
            }

            if (!float.IsFinite(Height))
            {
                return Height;
            }

            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    Vector2 Point = Center + X * HalfWidth + Y * HalfDepth;
                    bool Supported = false;
                    foreach (PieceTriangle Board in ArraySurface)
                    {
                        if (System.MathF.Abs(Board.HeightAt(Point.X, Point.Y) - Height) < .003f)
                        {
                            Supported = true;
                            break;
                        }
                    }
                    if (!Supported)
                    {
                        return float.NegativeInfinity;
                    }

                    foreach (PieceTriangle Obstacle in ArrayMesh)
                    {
                        float Obstruction = Obstacle.HeightAt(Point.X, Point.Y);
                        if (Obstruction > Height + .003f && Obstruction < Height + Rise + .001f)
                        {
                            return float.NegativeInfinity;
                        }
                    }
                }
            }

            return Height;
        }

        static FurnitureItem SurfaceUnder(IList<FurnitureItem> Furniture, FurnitureItem Piece, Vector3 Cursor, bool RecessOnly)
        {
            FurnitureItem Best = null;
            float BestTop = float.NegativeInfinity;
            float Nearest = float.PositiveInfinity;
            if (Furniture == null)
            {
                return null;
            }

            for (int F = 0; F < Furniture.Count; F++)
            {
                FurnitureItem Box = Furniture[F];
                if (Box == Piece || Box.Floor != Piece.Floor)
                {
                    continue;
                }
                CatalogItem Card = BuildCatalog.Find(Box.Interaction);
                if (!AcceptsSurfaceProp(Piece, Card, RecessOnly))
                {
                    continue;
                }

                Vector3 At = Piece.Position;
                if (Card.Rule == PlaceRule.Wall || Card.RecessProp == Piece.Interaction)
                {
                    At = Cursor;
                }
                if (!Box.FootprintContains(At.X, At.Y))
                {
                    continue;
                }

                float Top = Box.Position.Z + Box.Height;
                float Distance = System.MathF.Max(0f, System.MathF.Max(Box.Position.Z - Cursor.Z, Cursor.Z - Top));
                if (Distance < Nearest || (Distance == Nearest && Top >= BestTop))
                {
                    Best = Box;
                    BestTop = Top;
                    Nearest = Distance;
                }
            }

            return Best;
        }

        static bool Fits(FurnitureItem Piece, FurnitureItem Host)
        {
            Host.MapToLocal(Piece.Position.X, Piece.Position.Y, out float Along, out float Across);
            float Angle = Piece.Angle - Host.Angle;
            float Cosine = System.MathF.Abs(System.MathF.Cos(Angle));
            float Sine = System.MathF.Abs(System.MathF.Sin(Angle));
            float Width = Piece.Width * Cosine + Piece.Length * Sine;
            float Length = Piece.Width * Sine + Piece.Length * Cosine;
            return 2f * System.MathF.Abs(Along) + Width <= Host.Width && 2f * System.MathF.Abs(Across) + Length <= Host.Length;
        }

        static bool Hang(FurnitureItem Piece, IList<BuildingItem> Buildings, Vector3 Cursor, int Floor, float Tile, out string Reason)
        {
            Reason = "Aim at a wall";
            CatalogItem Hung = BuildCatalog.Find(Piece.Interaction);
            BuildingItem Host = NearestWall(Buildings, Cursor, Floor, Tile * 0.75f, Hung != null && Hung.MountsOnWindows);
            if (Host == null)
            {
                return false;
            }

            if (Hung != null && Hung.FlushWallMount)
            {
                if (!HangFlush(Piece, Hung, Host, Cursor, out Reason))
                {
                    return false;
                }
                if (Hung.MountAtWallTop)
                {
                    foreach (BuildingItem Nearby in Buildings)
                    {
                        if ((Nearby.Kind == BuildingKind.Floor || Nearby.Kind == BuildingKind.Door) && VolumesOverlap(Piece.Body, Nearby.Body, .01f))
                        {
                            Reason = "Keep floors and doorways clear";
                            return false;
                        }
                    }
                }
                if (Hung.GroundedWallMount)
                {
                    if (Hung.WallContactPoint.Y > 0f)
                    {
                        if (!SeatWallContact(Piece, Hung, Host, Buildings))
                        {
                            Reason = "Needs a floor and a solid wall face";
                            return false;
                        }
                    }
                    else
                    {
                        if (!FurnitureSupported(Piece, Buildings))
                        {
                            Reason = "Needs a floor";
                            return false;
                        }

                        AlignToFloor(Piece, Buildings);
                    }
                    if (Piece.Position.Z + Piece.Height > Host.Position.Z + Host.Height)
                    {
                        Reason = "Needs a taller wall";
                        return false;
                    }
                }
                return true;
            }

            if (Piece.Width > Host.Width - 1f)
            {
                Reason = "Wall is too short";
                return false;
            }

            float C = (float)System.Math.Cos(Host.Angle);
            float S = (float)System.Math.Sin(Host.Angle);
            float DX = Cursor.X - Host.Position.X;
            float DY = Cursor.Y - Host.Position.Y;
            float Along = DX * C + DY * S;
            float Limit = Host.Width * 0.5f - Piece.Width * 0.5f;
            if (Along < -Limit)
            {
                Along = -Limit;
            }
            else if (Along > Limit)
            {
                Along = Limit;
            }

            float PerpX = -S;
            float PerpY = C;
            float Sign;
            if (DX * PerpX + DY * PerpY < 0f)
            {
                Sign = -1f;
            }
            else
            {
                Sign = 1f;
            }
            float Face = Host.Length * 0.5f + 0.4f;
            float Clearance;
            if (Hung != null && Hung.Mount >= 0f)
            {
                Clearance = Hung.Mount;
            }
            else
            {
                Clearance = MountClearance;
            }
            float MountHeight = BuildFloor.Surface(Floor) + Tile * Clearance;
            if (Piece.Kind == BoxKind.Passable)
            {
                if (Piece.Height > Host.Height)
                {
                    Reason = "Wall is too low";
                    return false;
                }

                Face += Piece.Length * 0.5f;
                MountHeight = MathHelper.Clamp(Cursor.Z - Piece.Height * 0.5f, Host.Position.Z, Host.Position.Z + Host.Height - Piece.Height);
            }
            Piece.Position = new Vector3(Host.Position.X + C * Along + PerpX * Sign * Face, Host.Position.Y + S * Along + PerpY * Sign * Face, MountHeight);
            if (Sign < 0f)
            {
                Piece.Angle = Host.Angle + (float)System.Math.PI;
            }
            else
            {
                Piece.Angle = Host.Angle;
            }
            Piece.Floor = Floor;
            return true;
        }

        static bool HangFlush(FurnitureItem Piece, CatalogItem Card, BuildingItem Host, Vector3 Cursor, out string Reason)
        {
            Reason = "Wall is too short";
            float Limit = (Host.Width - Piece.Width) * .5f;
            float MinimumLimit = 0f;
            if (Card.WallTrim)
            {
                // Authored boards can extend slightly past their nominal module length.
                MinimumLimit = -.02f;
            }
            else
            {
                Limit -= .5f;
            }
            if (Limit < MinimumLimit)
            {
                return false;
            }
            Limit = System.MathF.Max(0f, Limit);

            float Scale = Piece.Height / Card.ModelMeters;
            float Bottom = System.MathF.Max(0f, PhysicsManager.CharacterLength + PhysicsManager.CharacterMargin - Card.WallOverhangBottom * Scale);
            float Top = Host.Height - Piece.Height;
            if (Card.GroundedWallMount)
            {
                Bottom = 0f;
            }
            if (Bottom > Top)
            {
                Reason = "Needs a taller wall";
                return false;
            }

            Host.MapToLocal(Cursor.X, Cursor.Y, out float Along, out float Across);
            Along = MathHelper.Clamp(Along, -Limit, Limit);
            float Side = 1f;
            if (Across < 0f)
            {
                Side = -1f;
            }

            float Height = Bottom;
            if (Card.MountAtWallTop)
            {
                Height = Top;
            }
            else if (!Card.GroundedWallMount)
            {
                Height = MathHelper.Clamp(Cursor.Z - Host.Position.Z - Piece.Height * .5f, Bottom, Top);
            }
            Reason = "Needs a solid, flat wall face";
            if (Card.MountAtWallTop)
            {
                Reason = "Needs a solid wall face";
            }
            float Face = MountFace(Piece, Card, Host, Along, Height, Side, Scale);

            if (!float.IsFinite(Face))
            {
                return false;
            }

            float Distance = Side * (Face - Card.WallMountDepth * Scale);
            Vector3 Offset = new Vector3(Along, Distance, Height);
            Piece.Position = Host.Position + Vector3.Transform(Offset, Matrix.CreateRotationZ(Host.Angle));
            Piece.Angle = Host.Angle;
            if (Side < 0f)
            {
                Piece.Angle += MathHelper.Pi;
            }
            Piece.Floor = Host.Floor;
            Reason = null;
            return true;
        }

        static float MountFace(FurnitureItem Piece, CatalogItem Card, BuildingItem Host, float Along, float Height, float Side, float Scale)
        {
            float Face;
            if (Card.MountAtWallTop)
            {
                // A projecting rod meets the wall at the peg. Flat banners have to clear the whole facade behind them.
                float ContactRise = Piece.Height;
                if (Card.WallPegHeight > 0f)
                {
                    ContactRise = Card.WallPegHeight * Scale;
                }
                float ContactCenter = Height + Piece.Height - ContactRise * .5f;
                Face = WallCatalog.WallFaceWithin(Host, Along, ContactCenter, Piece.Width, ContactRise, Side);
            }
            else if (Card.WallContactPoint.Y > 0f)
            {
                // Seat the foot before measuring the wall contact.
                Face = Host.Length * .5f;
            }
            else
            {
                float MountCenter = Height + Piece.Height * .5f;
                float RearReach = Piece.Length * .5f + Card.WallMountDepth * Scale;
                Face = FlatMountFace(Host, Piece, Along, MountCenter, Side, RearReach);
                if (Card.WallTrim && float.IsFinite(Face))
                {
                    // Long trim can reach the timber at a wall panel edge.
                    Face = WallCatalog.WallFaceWithin(Host, Along, MountCenter, Piece.Width, Piece.Height, Side);
                }
            }
            return Face;
        }

        internal static bool AttachedToCeiling(FurnitureItem Piece, BuildingItem Support)
        {
            const float Tolerance = .12f;
            float Crown = Piece.Position.Z + Piece.Height;
            if (Support.Kind == BuildingKind.Floor && Support.Floor == Piece.Floor + 1)
            {
                float WalkHeight = Support.WalkHeightAt(Piece.Position.X, Piece.Position.Y);
                // Catalog ceiling fixtures end at story height. A floorboard can be seated with its top at that height.
                return float.IsFinite(WalkHeight) && Piece.Position.Z < Support.Position.Z && Crown >= Support.Position.Z - Tolerance && Crown <= WalkHeight + Tolerance;
            }
            if (Support.Kind != BuildingKind.OverheadBeam || Support.Floor != Piece.Floor)
            {
                return false;
            }
            bool HasSolid = false;
            foreach (BoxVolume Solid in Support.ModelSolids())
            {
                HasSolid = true;
                if (MathF.Abs(Crown - Solid.Position.Z) <= Tolerance && Solid.FootprintContains(Piece.Position.X, Piece.Position.Y))
                {
                    return true;
                }
            }
            return !HasSolid && MathF.Abs(Crown - Support.Position.Z) <= Tolerance && Support.FootprintContains(Piece.Position.X, Piece.Position.Y);
        }

        internal static bool AttachedToWall(FurnitureItem Piece, CatalogItem Card, BuildingItem Wall)
        {
            const float Tolerance = .12f;
            if (Wall.Floor != Piece.Floor || Card.Rule != PlaceRule.Wall || !WallAcceptsMount(Wall, Card.MountsOnWindows))
            {
                return false;
            }
            float Angle = MathHelper.WrapAngle(Piece.Angle - Wall.Angle);
            float Side = 1f;
            if (MathF.Abs(Angle) > .001f)
            {
                if (MathF.Abs(MathF.Abs(Angle) - MathHelper.Pi) > .001f)
                {
                    return false;
                }
                Side = -1f;
            }
            Wall.MapToLocal(Piece.Position.X, Piece.Position.Y, out float Along, out float Across);
            float Height = Piece.Position.Z - Wall.Position.Z;
            if (MathF.Abs(Along) + Piece.Width * .5f > Wall.Width * .5f + Tolerance || Height < -Tolerance || Height > Wall.Height + Tolerance)
            {
                return false;
            }
            float Face = Wall.Length * .5f + .4f;
            if (Card.FlushWallMount)
            {
                float Scale = Piece.Height / Card.ModelMeters;
                Face = MountFace(Piece, Card, Wall, Along, Height, Side, Scale);
                if (Card.WallContactPoint.Y > 0f && Card.GroundedWallMount)
                {
                    Face = WallContactDepth(Piece, Card, Wall, Along, Height, Side);
                }
                Face -= Card.WallMountDepth * Scale;
            }
            else if (Piece.Kind == BoxKind.Passable)
            {
                Face += Piece.Length * .5f;
            }
            return MathF.Abs(Across - Side * Face) <= Tolerance;
        }

        static bool WallAcceptsMount(BuildingItem Wall, bool Windows)
        {
            return (Wall.Kind == BuildingKind.Wall && Wall.Height >= BuildFloor.Story * .5f) || (Windows && Wall.Kind == BuildingKind.Window);
        }

        static bool SeatWallContact(FurnitureItem Piece, CatalogItem Card, BuildingItem Host, IList<BuildingItem> Buildings)
        {
            float BaseHeight = WallFootHeight(Piece, Card, Buildings);
            if (!float.IsFinite(BaseHeight))
            {
                return false;
            }

            Host.MapToLocal(Piece.Position.X, Piece.Position.Y, out float Along, out float Across);
            float Side = System.MathF.CopySign(1f, Across);
            float Face = WallContactDepth(Piece, Card, Host, Along, BaseHeight - Host.Position.Z, Side);
            if (!float.IsFinite(Face))
            {
                return false;
            }

            float Scale = Piece.Height / Card.ModelMeters;
            float Distance = Side * (Face - Card.WallMountDepth * Scale);
            Vector3 Offset = new Vector3(Along, Distance, BaseHeight - Host.Position.Z);
            Piece.Position = Host.Position + Vector3.Transform(Offset, Matrix.CreateRotationZ(Host.Angle));
            float SeatedHeight = WallFootHeight(Piece, Card, Buildings);
            return System.MathF.Abs(SeatedHeight - BaseHeight) <= .01f;
        }

        static float WallFootHeight(FurnitureItem Piece, CatalogItem Card, IList<BuildingItem> Buildings)
        {
            Vector2 Foot = Card.WallFootPoint * (Piece.Height / Card.ModelMeters);
            Vector3 At = Piece.Position + Vector3.Transform(new Vector3(Foot, 0f), Matrix.CreateRotationZ(Piece.Angle));
            float Height = FloorTop(At, Piece.Floor, Buildings);
            if (!float.IsFinite(Height) && Piece.Floor == 0)
            {
                Height = Piece.Position.Z;
            }
            return Height;
        }

        static float WallContactDepth(FurnitureItem Piece, CatalogItem Card, BuildingItem Host, float Along, float BaseHeight, float Side)
        {
            float Scale = Piece.Height / Card.ModelMeters;
            Vector2 Contact = Card.WallContactPoint * Scale;
            return WallCatalog.WallFaceDepth(Host, Along + Contact.X * Side, BaseHeight + Contact.Y, Side);
        }

        static float FlatMountFace(BuildingItem Host, FurnitureItem Piece, float Along, float MountCenter, float Side, float RearReach)
        {
            float CenterFace = WallCatalog.WallFaceDepth(Host, Along, MountCenter, Side);
            if (!float.IsFinite(CenterFace))
            {
                return float.NegativeInfinity;
            }

            float Face = CenterFace;
            for (int X = -1; X <= 1; X += 2)
            {
                for (int Y = -1; Y <= 1; Y += 2)
                {
                    float SampleAlong = Along + X * Piece.Width * .22f;
                    float SampleHeight = MountCenter + Y * Piece.Height * .22f;
                    float SampleFace = WallCatalog.WallFaceDepth(Host, SampleAlong, SampleHeight, Side);
                    if (!float.IsFinite(SampleFace) || System.MathF.Abs(SampleFace - CenterFace) > 1.5f)
                    {
                        return float.NegativeInfinity;
                    }
                    Face = System.MathF.Max(Face, SampleFace);
                }
            }

            if (RearReach > 0f && Face + WallCatalog.WallFaceDepth(Host, Along, MountCenter, -Side) < RearReach)
            {
                return float.NegativeInfinity;
            }

            return Face;
        }

        static BuildingItem NearestWall(IList<BuildingItem> Buildings, Vector3 Cursor, int Floor, float Reach, bool MountsOnWindows)
        {
            BuildingItem Best = null;
            float BestDistance = Reach;
            if (Buildings == null)
            {
                return null;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                BuildingItem Box = Buildings[B];
                if (Box.Floor != Floor || !WallAcceptsMount(Box, MountsOnWindows))
                {
                    continue;
                }

                float Distance = DistanceToWall(Box, Cursor);
                if (Distance < BestDistance)
                {
                    Best = Box;
                    BestDistance = Distance;
                }
            }

            return Best;
        }

        static float DistanceToWall(BuildingItem Wall, Vector3 Cursor)
        {
            float C = (float)System.Math.Cos(Wall.Angle);
            float S = (float)System.Math.Sin(Wall.Angle);
            float Half = Wall.Width * 0.5f;
            float StartX = Wall.Position.X - C * Half;
            float StartY = Wall.Position.Y - S * Half;
            float EndX = Wall.Position.X + C * Half;
            float EndY = Wall.Position.Y + S * Half;
            float SX = EndX - StartX;
            float SY = EndY - StartY;
            float Len2 = SX * SX + SY * SY;
            float T = 0f;
            if (Len2 > 0.01f)
            {
                T = ((Cursor.X - StartX) * SX + (Cursor.Y - StartY) * SY) / Len2;
                if (T < 0f)
                {
                    T = 0f;
                }
                else if (T > 1f)
                {
                    T = 1f;
                }
            }

            float DX = StartX + SX * T - Cursor.X;
            float DY = StartY + SY * T - Cursor.Y;
            return (float)System.Math.Sqrt(DX * DX + DY * DY);
        }

        static BoxVolume InFront(FurnitureItem Piece, float Tile)
        {
            float C = (float)System.Math.Cos(Piece.Angle);
            float S = (float)System.Math.Sin(Piece.Angle);
            float PerpX = -S;
            float PerpY = C;
            float Reach = Tile * 0.5f;
            BoxVolume Front = new BoxVolume();
            Front.Width = Piece.Width;
            Front.Length = Reach;
            Front.Height = Piece.Height;
            Front.Angle = Piece.Angle;
            Front.Floor = Piece.Floor;
            Front.Position = new Vector3(Piece.Position.X + PerpX * Reach * 0.5f, Piece.Position.Y + PerpY * Reach * 0.5f, Piece.Position.Z);
            return Front;
        }

        static bool Crowded(BoxVolume Zone, IList<FurnitureItem> Furniture, FurnitureItem Support = null, float HeightTolerance = .5f)
        {
            if (Furniture == null)
            {
                return false;
            }

            for (int F = 0; F < Furniture.Count; F++)
            {
                FurnitureItem Obstacle = Furniture[F];
                if (Obstacle != Support && Obstacle.Kind != BoxKind.Passable && VolumesOverlap(Zone, Obstacle.Body, HeightTolerance))
                {
                    if (Support == null || (!CountersJoin(Support, Obstacle, -1) && !CountersJoin(Support, Obstacle, 1)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static bool VolumesOverlap(BoxVolume A, BoxVolume B, float HeightTolerance = .5f)
        {
            if (!A.FootprintOverlaps(B))
            {
                return false;
            }

            float ATop = A.Position.Z + A.Height;
            float BTop = B.Position.Z + B.Height;
            return ATop > B.Position.Z + HeightTolerance && BTop > A.Position.Z + HeightTolerance;
        }
    }
}
