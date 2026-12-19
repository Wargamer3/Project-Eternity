using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WallPlan
    {
        public static bool Handles(string Item)
        {
            if (Item == "Wall" || Item == "Door" || Item == "Window" || Item == "Floor" || Item == "Stairs")
            {
                return true;
            }

            return WallCatalog.Find(Item) != null;
        }

        public static bool Rotates(string Item)
        {
            SurfaceItem Card = WallCatalog.Find(Item);
            return Card != null && (Card.Use == SurfaceUse.Deck || Card.Use == SurfaceUse.Railing || Card.Use == SurfaceUse.Beam || Card.Use == SurfaceUse.Roof || Card.Use == SurfaceUse.WallSection
                || Card.FixedDoorway || Card.Use == SurfaceUse.Stairs && Card.ModelSize.X > 0f
                || Card.Use == SurfaceUse.Floor && Card.ModelSize.X > 0f && (Card.ModelSize.X < 3f || Card.ModelSize.Z < 3f));
        }

        // Modules with a fixed size that can be repeated end to end along a line, such as railings, wall sections and deck tiles.
        internal static bool CanRepeat(string Item)
        {
            SurfaceItem Card = WallCatalog.Find(Item);
            return Card != null && Card.ModelSize.X > 0f
                && (Card.Use == SurfaceUse.Railing || Card.Use == SurfaceUse.WallSection || Card.Use == SurfaceUse.Deck || (Card.Use == SurfaceUse.Floor && !Card.FloorEdgeStrip));
        }

        internal static bool CanPlaceOverhead(string Item)
        {
            SurfaceItem Card = WallCatalog.Find(Item);
            return Card != null && Card.Use == SurfaceUse.Beam && !Card.FixedUpright;
        }

        internal static float RotationStep(string Item, bool Grid)
        {
            SurfaceItem Card = WallCatalog.Find(Item);
            if (Grid && Card != null && (Card.Use == SurfaceUse.Floor || Card.Use == SurfaceUse.Stairs || Card.Use == SurfaceUse.WallSection || Card.FixedDoorway))
            {
                return MathHelper.PiOver2;
            }

            return MathHelper.PiOver4;
        }

        public static bool Shows(BuildingItem Box, int Floor, bool HideAbove)
        {
            return Box == null || !HideAbove || Box.Floor <= Floor;
        }

        public static bool IsSpan(string Item)
        {
            if (Item == "Wall")
            {
                return true;
            }

            SurfaceItem Card = WallCatalog.Find(Item);
            return Card != null && Card.Use == SurfaceUse.Wall;
        }

        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            return Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, 0f);
        }

        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, float Angle)
        {
            return Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, Angle, false);
        }

        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, float Angle, bool Overhead)
        {
            if (IsSpan(Item) && !HasAnchor)
            {
                BuildResult Post = new BuildResult();
                Post.Valid = true;
                Post.BuildingGhost = PostPiece(BuildFloor.SnapCorner(Cursor, Tile, Grid), Floor);
                Paint(Post.BuildingGhost, Item);
                Post.Reason = "Set the other end";
                return Post;
            }

            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, false, Angle, Overhead);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, 0f);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, float Angle)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, Angle, false);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, float Angle, bool Overhead)
        {
            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture, true, Angle, Overhead);
        }

        public static BuildResult Preview(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture,
            MapInfo Limit)
        {
            BuildResult Shown = Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture);
            return Gate(Shown, Limit, Cursor);
        }

        public static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture,
            MapInfo Limit)
        {
            BuildResult Denied = BuildResult.Outside(Limit, Cursor);
            if (Denied != null)
            {
                BuildResult Shown = Preview(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture);
                if (Shown != null)
                {
                    Denied.BuildingGhost = Shown.BuildingGhost;
                }

                return Denied;
            }

            return Commit(Item, Cursor, Anchor, HasAnchor, Floor, Grid, Tile, Buildings, Furniture);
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
                Denied.BuildingGhost = Shown.BuildingGhost;
            }

            return Denied;
        }

        public static BuildingItem MakeWall(Vector3 Anchor, Vector3 End, int Floor, float Tile, bool Grid)
        {
            return MakeWall(Anchor, End, Floor, Tile, Grid, null);
        }

        public static BuildingItem MakeWall(Vector3 Anchor, Vector3 End, int Floor, float Tile, bool Grid, string Texture)
        {
            Vector3 A = BuildFloor.SnapCorner(Anchor, Tile, Grid);
            Vector3 B = BuildFloor.SnapCorner(End, Tile, Grid);
            BuildingItem Wall = Between(A, B, Floor, BuildFloor.Surface(Floor), BuildFloor.Story, BuildingKind.Wall);
            Paint(Wall, Texture);
            SurfaceItem Card = WallCatalog.FittedModel(Wall.Model);
            if (Card != null && Card.ModelSize.Y < 3f)
            {
                Wall.Height = BuildFloor.Story * Card.ModelSize.Y / 3f;
            }
            return Wall;
        }

        public static BuildingItem Under(IList<BuildingItem> Boxes, Vector3 Ground, int Floor)
        {
            BuildingItem Wall = Nearest(Boxes, Ground, Floor, false);
            if (Wall != null)
            {
                return Wall;
            }

            if (Boxes == null)
            {
                return null;
            }

            foreach (BuildingItem Beam in Boxes)
            {
                if (Beam.Floor == Floor && (Beam.Kind == BuildingKind.Beam || Beam.Kind == BuildingKind.OverheadBeam) && Beam.FootprintContains(Ground.X, Ground.Y))
                {
                    return Beam;
                }
            }

            for (int B = 0; B < Boxes.Count; B++)
            {
                BuildingItem Box = Boxes[B];
                if (Box.Floor == Floor && (Box.Kind == BuildingKind.Floor || Box.Kind == BuildingKind.Stairs || Box.Kind == BuildingKind.Roof)
                    && Box.FootprintContains(Ground.X, Ground.Y))
                {
                    return Box;
                }
            }

            return null;
        }

        static BuildResult Commit(string Item, Vector3 Cursor, Vector3 Anchor, bool HasAnchor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture,
            bool Final, float Angle = 0f, bool Overhead = false)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            BuildResult Result = new BuildResult();
            SurfaceItem Card = WallCatalog.Find(Item);
            if (Card != null && Card.Use == SurfaceUse.DoorLeaf)
            {
                return PlaceLeaf(Card, Cursor, Floor, Grid, Tile, Buildings, Furniture, Final);
            }

            if (Card != null && Card.Use == SurfaceUse.Beam)
            {
                return PlaceBeam(Card, Cursor, Floor, Grid, Tile, Buildings, Furniture, Final, Angle, Overhead);
            }

            if (Card != null && (Card.Use == SurfaceUse.WallSection || Card.FixedDoorway))
            {
                return CommitWall(MakeWallSection(Card, Cursor, Floor, Grid, Tile, Angle), Tile, Buildings, Furniture, Final);
            }

            if (IsSpan(Item))
            {
                if (!HasAnchor)
                {
                    Result.Reason = "Set the other end";
                    Result.BuildingGhost = PostPiece(BuildFloor.SnapCorner(Cursor, Tile, Grid), Floor);
                    Paint(Result.BuildingGhost, Item);
                    return Result;
                }

                return CommitWall(MakeWall(Anchor, Cursor, Floor, Tile, Grid, Item), Tile, Buildings, Furniture, Final);
            }

            if (Item == "Door" || Item == "Window" || (Card != null && (Card.Use == SurfaceUse.Door || Card.Use == SurfaceUse.Window)))
            {
                bool Window = Item == "Window" || (Card != null && Card.Use == SurfaceUse.Window);
                BuildingItem Host = Nearest(Buildings, Cursor, Floor, true);
                if (Host == null)
                {
                    Result.BuildingGhost = PostPiece(Cursor, Floor);
                }
                else
                {
                    Result.BuildingGhost = OpeningPiece(Host, Cursor, Tile, Window, Card);
                }
                if (Host == null)
                {
                    Result.Reason = "Aim at a wall";
                    return Result;
                }

                float Length = CutWidth(Card, Host, Tile, Window);
                bool Exact = Card != null && Card.Span > 0f;
                Vector3 HoleA;
                Vector3 HoleB;
                if (!Opening(Host, Cursor, Length, Exact, out HoleA, out HoleB))
                {
                    Result.Reason = "Wall is too short";
                    return Result;
                }

                Result.Valid = true;
                Result.RemoveBuilding.Add(Host);
                if (Final)
                {
                    Split(Host, Cursor, Tile, Window, Card, Result.AddBuilding);
                }
                else if (Result.BuildingGhost != null)
                {
                    Result.BuildingGhost.Floor = Floor;
                }

                return Result;
            }

            if (Card != null && Card.Use == SurfaceUse.Floor && !Card.FloorEdgeStrip)
            {
                BuildingItem Plate = FloorTile(Cursor, Floor, Grid, Tile, Card, Angle);
                if (Grid && Buildings != null)
                {
                    SnapFloorJoin(Plate, Cursor, Buildings, Tile);
                }
                Result.BuildingGhost = Plate;
                if (!Supported(Plate, Buildings))
                {
                    Result.Reason = "Needs a floor";
                    return Result;
                }

                if (FloorBlocked(Plate, Buildings))
                {
                    Result.Reason = "Floor already there";
                    return Result;
                }

                Result.Valid = true;
                if (Final)
                {
                    Result.AddBuilding.Add(Plate);
                }

                return Result;
            }

            if (Item == "Floor" || Item == "Stairs" || (Card != null && (Card.Use == SurfaceUse.Stairs || Card.Use == SurfaceUse.Roof
                || Card.Use == SurfaceUse.Deck || Card.Use == SurfaceUse.Railing || Card.FloorEdgeStrip)))
            {
                return CommitPlate(Item, Cursor, Floor, Grid, Tile, Buildings, Final, Angle);
            }

            Result.Reason = "Unknown piece";
            return Result;
        }

        static BuildingItem MakeWallSection(SurfaceItem Card, Vector3 Cursor, int Floor, bool Grid, float Tile, float Angle)
        {
            float Scale = BuildFloor.Story / Card.StoryHeightMeters;
            Vector3 At;
            if (Grid && Card.WallGridDivisions > 1)
            {
                At = SnapModuleOrigin(Card, Cursor, Tile, Angle, Scale);
            }
            else
            {
                At = BuildFloor.SnapCenter(Cursor, Tile, Grid);
            }
            BuildingItem Wall = new BuildingItem();
            Wall.Kind = BuildingKind.Wall;
            if (Card.FixedDoorway)
            {
                Wall.Kind = BuildingKind.Door;
            }

            Wall.Floor = Floor;
            Wall.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
            Wall.Angle = Angle;
            Wall.Width = Card.ModelSize.X * Scale;
            Wall.Height = Card.ModelSize.Y * Scale;
            Wall.Length = Card.ModelSize.Z * Scale;
            Stamp(Wall, Card);
            return Wall;
        }

        static Vector3 SnapModuleOrigin(SurfaceItem Card, Vector3 Cursor, float Tile, float Angle, float Scale)
        {
            Vector3 Offset = Vector3.Transform(new Vector3(Card.WallPlacementOrigin * Scale, 0f), Matrix.CreateRotationZ(Angle));
            return BuildFloor.SnapCorner(Cursor + Offset, Tile / Card.WallGridDivisions, true) - Offset;
        }

        static BuildResult CommitWall(BuildingItem Wall, float Tile, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, bool Final)
        {
            BuildResult Result = new BuildResult();
            Result.BuildingGhost = Wall;
            if (System.Math.Max(Wall.Width, Wall.Length) < Tile * 0.5f)
            {
                Result.Reason = "Wall is too short";
                return Result;
            }

            if (OnWall(Wall, Buildings))
            {
                Result.Reason = "Wall already there";
                return Result;
            }

            if (CrossesFurniture(Wall, Furniture))
            {
                Result.Reason = "Wall crosses furniture";
                return Result;
            }

            Result.Valid = true;
            if (Final)
            {
                Result.AddBuilding.Add(Wall);
            }

            return Result;
        }

        static BuildResult PlaceLeaf(SurfaceItem Card, Vector3 Cursor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings,
            IList<FurnitureItem> Furniture, bool Final)
        {
            BuildingItem Frame = null;
            if (Buildings != null)
            {
                foreach (BuildingItem BuildingPiece in Buildings)
                {
                    if (Card.FitsDoorFrame(BuildingPiece.Interaction) && BuildingPiece.Floor == Floor && BuildingPiece.FootprintContains(Cursor.X, Cursor.Y))
                    {
                        Frame = BuildingPiece;
                        break;
                    }
                }
            }

            BuildResult Result = new BuildResult();
            if (Frame == null)
            {
                Result = Commit(Card.DoorFrame, Cursor, Cursor, false, Floor, Grid, Tile, Buildings, Furniture, Final);
                if (!Result.Valid)
                {
                    return Result;
                }
                Frame = Result.BuildingGhost;
            }

            FurnitureItem Leaf = BuiltDoor.Fit(Frame, Card);
            if (Leaf == null)
            {
                Result.Valid = false;
                Result.Reason = "Needs " + Card.DoorFrame;
                return Result;
            }

            FurnitureItem Existing = BuiltDoor.InFrame(Frame, Card.DoorSide, Furniture);
            if (Existing != null && Existing.Model == Card.Model)
            {
                Result.Valid = false;
                Result.Reason = "That door is already here";
                return Result;
            }

            Result.Valid = true;
            Result.FurnitureGhost = Leaf;
            if (Final)
            {
                if (Existing != null)
                {
                    Result.RemoveFurniture.Add(Existing);
                }
                Result.AddFurniture.Add(Leaf);
            }
            return Result;
        }

        static BuildResult CommitPlate(string Item, Vector3 Cursor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings, bool Final, float Angle)
        {
            BuildResult Result = new BuildResult();
            BuildingItem Plate = MakePlate(Item, Cursor, Floor, Grid, Tile, Angle);
            SurfaceItem Surface = WallCatalog.FittedModel(Plate.Model);
            BuildingItem BaseSupport = null;
            if (Surface != null && Surface.FloorEdgeStrip)
            {
                if (Buildings == null || (!SnapFloorTrim(Plate, Cursor, Buildings, Tile) && !SnapFloorStripToTile(Plate, Cursor, Buildings, Tile)))
                {
                    Result.BuildingGhost = Plate;
                    Result.Reason = "Aim beside a Hearthvale floor tile or floor strip";
                    return Result;
                }
            }
            else if (Grid && Buildings != null)
            {
                if (Plate.HasWalkSurface())
                {
                    if (!SnapFloorTrim(Plate, Cursor, Buildings, Tile) && !SnapDeck(Plate, Cursor, Buildings, Tile))
                    {
                        SnapFloorJoin(Plate, Cursor, Buildings, Tile);
                    }
                }
                else if (Plate.Kind == BuildingKind.Railing)
                {
                    SnapRailing(Plate, Cursor, Buildings);
                }
                else if (Plate.Kind == BuildingKind.Stairs)
                {
                    BaseSupport = SnapStairBase(Plate, Cursor, Buildings, Tile);
                }
            }
            Result.BuildingGhost = Plate;
            if (BaseSupport == null && !Supported(Plate, Buildings))
            {
                Result.Reason = "Needs a floor";
                return Result;
            }

            if (FloorBlocked(Plate, Buildings, BaseSupport))
            {
                Result.Reason = "Floor already there";
                if (Plate.Kind == BuildingKind.Railing)
                {
                    Result.Reason = "Railing already there";
                }
                return Result;
            }

            Result.Valid = true;
            if (Final)
            {
                Result.AddBuilding.Add(Plate);
            }

            return Result;
        }

        static BuildingItem MakePlate(string Item, Vector3 Cursor, int Floor, bool Grid, float Tile, float Angle)
        {
            Vector3 At = BuildFloor.SnapCenter(Cursor, Tile, Grid);
            BuildingItem Plate = new BuildingItem();
            SurfaceItem Card = WallCatalog.Find(Item);
            if (Card != null && (Card.Use == SurfaceUse.Deck || Card.Use == SurfaceUse.Railing || Card.FloorEdgeStrip))
            {
                Plate.Kind = BuildingKind.Floor;
                if (Card.Use == SurfaceUse.Railing)
                {
                    Plate.Kind = BuildingKind.Railing;
                }
                Plate.Floor = Floor;
                Plate.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
                Plate.Angle = Angle;
                float Scale = BuildFloor.Story / Card.StoryHeightMeters;
                Plate.Width = Card.ModelSize.X * Scale;
                Plate.Length = Card.ModelSize.Z * Scale;
                Plate.Height = Card.ModelSize.Y * Scale;
                Stamp(Plate, Card);
                return Plate;
            }

            if (Card != null && Card.ModelSize.X > 0f && (Card.Use == SurfaceUse.Stairs || Card.Use == SurfaceUse.Roof))
            {
                Plate.Floor = Floor;
                Plate.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
                Plate.Angle = Angle;
                if (Card.Use == SurfaceUse.Stairs)
                {
                    Plate.Kind = BuildingKind.Stairs;
                    Plate.Height = BuildFloor.Story;
                    float Scale = Plate.Height / Card.ModelSize.Y;
                    if (Card.NativeStairRise)
                    {
                        Scale = BuildFloor.Story / Card.StoryHeightMeters;
                        Plate.Height = Card.ModelSize.Y * Scale;
                    }
                    Plate.Width = Card.ModelSize.X * Scale;
                    Plate.Length = Card.ModelSize.Z * Scale;
                }
                else
                {
                    Plate.Kind = BuildingKind.Roof;
                    float Scale = BuildFloor.Story / 3f;
                    Plate.Width = Card.ModelSize.X * Scale;
                    Plate.Height = Card.ModelSize.Y * Scale;
                    Plate.Length = Card.ModelSize.Z * Scale;
                }
                Stamp(Plate, Card);
                return Plate;
            }

            if (Item == "Stairs")
            {
                Plate.Kind = BuildingKind.Stairs;
            }
            else
            {
                Plate.Kind = BuildingKind.Floor;
            }
            Plate.Floor = Floor;
            Plate.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
            Plate.Interaction = Item;
            if (Item == "Stairs")
            {
                Plate.Width = Tile * 0.8f;
            }
            else
            {
                Plate.Width = Tile;
            }
            if (Item == "Stairs")
            {
                Plate.Length = Tile * 2f;
            }
            else
            {
                Plate.Length = Tile;
            }
            if (Item == "Stairs")
            {
                Plate.Height = BuildFloor.Story;
            }
            else
            {
                Plate.Height = 4f;
            }
            return Plate;
        }

        static BuildResult PlaceBeam(SurfaceItem Card, Vector3 Cursor, int Floor, bool Grid, float Tile, IList<BuildingItem> Buildings,
            IList<FurnitureItem> Furniture, bool Final, float Angle, bool Overhead)
        {
            float Scale = BuildFloor.Story / Card.StoryHeightMeters;
            Overhead = Overhead && !Card.FixedUpright;
            Vector3 At = BuildFloor.SnapCorner(Cursor, Tile, Grid);
            if (Grid && Card.FixedUpright)
            {
                At = SnapModuleOrigin(Card, Cursor, Tile, Angle, Scale);
            }
            else if (Overhead)
            {
                At = BuildFloor.SnapCenter(Cursor, Tile, Grid);
            }

            float Base = BuildFloor.Surface(Floor);
            if (Grid && Overhead && Card.JoinsOverheadEnds && Buildings != null)
            {
                At = SnapBeamEnd(At, Cursor, Floor, Tile, Buildings, Angle, Card.ModelSize.Y * Scale * 0.5f, Card.BarBeam);
            }

            if (Card.BarBeam)
            {
                Base = BarBeamFloor(At, Floor, Buildings);
            }

            bool HasFloorAbove;
            float Ceiling = BeamCeiling(At, Floor, Overhead, Buildings, out HasFloorAbove, Base + BuildFloor.Story);
            BuildingItem Beam = new BuildingItem();
            Beam.Kind = BuildingKind.Beam;
            Beam.Floor = Floor;
            Beam.Angle = Angle;
            Beam.Width = Card.ModelSize.X * Scale;
            Beam.Height = Card.ModelSize.Y * Scale;
            Beam.Length = Card.ModelSize.Z * Scale;
            if (Overhead)
            {
                Beam.Kind = BuildingKind.OverheadBeam;
                Beam.Height = Card.ModelSize.Z * Scale;
                Beam.Length = Card.ModelSize.Y * Scale;
                Base = Ceiling - Beam.Height;
            }
            else if (!Card.FixedUpright && HasFloorAbove && (!Card.BarBeam || Base + Beam.Height > Ceiling))
            {
                Beam.Height = MathF.Max(1f, Ceiling - Base);
            }

            Beam.Position = new Vector3(At.X, At.Y, Base);
            Stamp(Beam, Card);
            BuildResult Result = new BuildResult();
            Result.BuildingGhost = Beam;
            if (Buildings != null)
            {
                foreach (BuildingItem OtherBuilding in Buildings)
                {
                    if (OtherBuilding.Kind == Beam.Kind && VolumesOverlap(Beam.Body, OtherBuilding.Body))
                    {
                        Result.Reason = "Beam overlaps another beam";
                        return Result;
                    }
                }
            }

            if (CrossesFurniture(Beam, Furniture))
            {
                Result.Reason = "Beam crosses furniture";
                return Result;
            }

            Result.Valid = true;
            if (Final)
            {
                Result.AddBuilding.Add(Beam);
            }
            return Result;
        }

        internal static bool IsBarBeam(BuildingItem Beam)
        {
            if (Beam.Kind != BuildingKind.Beam && Beam.Kind != BuildingKind.OverheadBeam)
            {
                return false;
            }

            SurfaceItem Card = WallCatalog.FittedModel(Beam.Model);
            return Card != null && Card.BarBeam;
        }

        static float BarBeamFloor(Vector3 At, int Floor, IList<BuildingItem> Buildings)
        {
            float Top = float.NegativeInfinity;
            if (Buildings != null)
            {
                foreach (BuildingItem Surface in Buildings)
                {
                    if (Surface.Kind == BuildingKind.Floor && Surface.Floor == Floor)
                    {
                        Top = MathF.Max(Top, Surface.WalkHeightAt(At.X, At.Y));
                    }
                }
            }
            if (float.IsFinite(Top))
            {
                return Top;
            }
            return BuildFloor.Surface(Floor);
        }

        static float BeamCeiling(Vector3 At, int Floor, bool Overhead, IList<BuildingItem> Buildings, out bool HasFloorAbove, float DefaultHeight)
        {
            float Ceiling = DefaultHeight;
            HasFloorAbove = false;
            if (Buildings != null)
            {
                foreach (BuildingItem FloorAbove in Buildings)
                {
                    if (FloorAbove.Kind != BuildingKind.Floor || FloorAbove.Floor <= Floor || (!Overhead && FloorAbove.Floor != Floor + 1)
                        || !FloorAbove.FootprintContains(At.X, At.Y))
                    {
                        continue;
                    }

                    if (FloorAbove.WalkTriangleCount() > 0 && !float.IsFinite(FloorAbove.WalkHeightAt(At.X, At.Y)))
                    {
                        continue;
                    }

                    float Underside = FloorAbove.Position.Z;
                    foreach (BoxVolume Surface in FloorAbove.WalkSurfaces())
                    {
                        if (Surface.FootprintContains(At.X, At.Y))
                        {
                            Underside = MathF.Min(Underside, Surface.Position.Z);
                        }
                    }

                    if (HasFloorAbove || !Overhead)
                    {
                        Ceiling = MathF.Min(Ceiling, Underside);
                    }
                    else
                    {
                        Ceiling = Underside;
                    }
                    HasFloorAbove = true;
                }
            }

            return Ceiling;
        }

        static Vector3 SnapBeamEnd(Vector3 At, Vector3 Cursor, int Floor, float Tile, IList<BuildingItem> Buildings, float Angle, float HalfSpan, bool BarBeam)
        {
            Vector2 Direction = new Vector2(-MathF.Sin(Angle), MathF.Cos(Angle));
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            float Nearest = Tile * Tile * 0.5f;
            foreach (BuildingItem OtherBeam in Buildings)
            {
                if (OtherBeam == null || OtherBeam.Kind != BuildingKind.OverheadBeam || OtherBeam.Floor != Floor || MathF.Abs(MathF.Cos(OtherBeam.Angle - Angle)) < 0.99999f)
                {
                    continue;
                }

                SurfaceItem OtherSurface = WallCatalog.FittedModel(OtherBeam.Model);
                if (OtherSurface == null || !OtherSurface.JoinsOverheadEnds)
                {
                    continue;
                }

                Vector2 Center = new Vector2(OtherBeam.Position.X, OtherBeam.Position.Y);
                float Side = Vector2.Dot(Point - Center, Direction);
                Vector2 End = Center + Direction * MathF.CopySign(OtherBeam.Length * 0.5f + HalfSpan, Side);
                float Distance = Vector2.DistanceSquared(Point, End);
                if (Distance >= Nearest)
                {
                    continue;
                }

                Vector3 Joined = new Vector3(End, At.Z);
                float DefaultHeight = BuildFloor.Surface(Floor + 1);
                if (BarBeam)
                {
                    DefaultHeight = BarBeamFloor(Joined, Floor, Buildings) + BuildFloor.Story;
                }
                float Ceiling = BeamCeiling(Joined, Floor, true, Buildings, out _, DefaultHeight);
                if (MathF.Abs(Ceiling - OtherBeam.Position.Z - OtherBeam.Height) < 0.05f)
                {
                    Nearest = Distance;
                    At = Joined;
                }
            }

            return At;
        }

        static bool SnapDeck(BuildingItem Deck, Vector3 Cursor, IList<BuildingItem> Buildings, float Tile)
        {
            Vector2 Forward = new Vector2(-MathF.Sin(Deck.Angle), MathF.Cos(Deck.Angle));
            float OriginalHeight = Deck.Position.Z;
            float WalkOffset = FloorWalkTop(Deck) - OriginalHeight;
            float Nearest = Tile * Tile * 0.5f;
            foreach (BuildingItem Stair in Buildings)
            {
                if (Stair == null || Stair.Kind != BuildingKind.Stairs || Stair.Floor + 1 != Deck.Floor || !Stair.HasModelCollision())
                {
                    continue;
                }

                Vector2 Up = new Vector2(-MathF.Sin(Stair.Angle), MathF.Cos(Stair.Angle));
                float Alignment = Vector2.Dot(Up, Forward);
                bool Across = MathF.Abs(Alignment) < 0.001f;
                if (Alignment < 0.999f && (Deck.HasModelCollision() || (!Across && Alignment > -0.999f)))
                {
                    continue;
                }

                float Depth = Deck.Length;
                if (Across)
                {
                    Depth = Deck.Width;
                }

                Vector2 Edge = new Vector2(Stair.Position.X, Stair.Position.Y) + Up * (Stair.Length * 0.5f);
                float Elevation = OriginalHeight;
                SurfaceItem StairSurface = WallCatalog.FittedModel(Stair.Model);
                if (StairSurface != null && StairSurface.StairLandingEdge != Vector3.Zero)
                {
                    Vector3 Seam = StairTrimPoint(Stair, StairSurface, StairSurface.StairLandingEdge);
                    Edge = new Vector2(Seam.X, Seam.Y);
                    if (StairSurface.NativeStairRise)
                    {
                        Elevation = Seam.Z - WalkOffset;
                    }
                }
                Vector2 Landing = Edge + Up * (Depth * 0.5f);
                float Distance = Vector2.DistanceSquared(Landing, new Vector2(Cursor.X, Cursor.Y));
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    Deck.Position = new Vector3(Landing, Elevation);
                }
            }

            return Nearest < Tile * Tile * 0.5f;
        }

        static BuildingItem SnapStairBase(BuildingItem Stair, Vector3 Cursor, IList<BuildingItem> Buildings, float Tile)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Stair.Model);
            if (Surface == null || !Surface.NativeStairRise)
            {
                return null;
            }

            Vector2 Up = new Vector2(-MathF.Sin(Stair.Angle), MathF.Cos(Stair.Angle));
            Vector2 Side = new Vector2(Up.Y, -Up.X);
            Vector3 Scale = Surface.ModelScale(Stair.Body);
            float BaseOffset = Surface.StairBaseEdge.Y * Scale.Z;
            float Nearest = Tile * Tile * 0.5f;
            BuildingItem BaseSupport = null;
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem Floor in Buildings)
            {
                if (Floor == null || Floor.Kind != BuildingKind.Floor || Floor.Floor != Stair.Floor)
                {
                    continue;
                }

                float Alignment = MathF.Abs(MathF.Cos(Floor.Angle - Stair.Angle));
                float HalfDepth = Floor.Length * 0.5f;
                float HalfWidth = Floor.Width * 0.5f;
                if (Alignment < 0.001f)
                {
                    HalfDepth = Floor.Width * 0.5f;
                    HalfWidth = Floor.Length * 0.5f;
                }
                else if (Alignment < 0.99999f)
                {
                    continue;
                }

                Vector2 Center = new Vector2(Floor.Position.X, Floor.Position.Y);
                float Across = Vector2.Dot(Point - Center, Side);
                Vector2 Seam = Center + Up * HalfDepth + Side * FloorEdgeOffset(Across, Stair.Width * 0.5f, HalfWidth);
                Vector2 At = Seam - Up * BaseOffset;
                float Distance = Vector2.DistanceSquared(Point, At);
                if (Distance < Nearest)
                {
                    Vector2 Inset = Seam - Up * 0.25f;
                    float Height = Floor.WalkHeightAt(Inset.X, Inset.Y);
                    if (float.IsFinite(Height))
                    {
                        if (Floor.Floor == 0 && !Floor.HasWalkSurface())
                        {
                            // Ground floor finishes sit on terrain and have no raised collision slab.
                            Height = Floor.Position.Z;
                        }
                        Nearest = Distance;
                        BaseSupport = Floor;
                        Stair.Position = new Vector3(At, Height - Surface.StairBaseEdge.Z * Scale.Y);
                    }
                }
            }

            return BaseSupport;
        }

        static bool SnapFloorStripToTile(BuildingItem Strip, Vector3 Cursor, IList<BuildingItem> Buildings, float Tile)
        {
            Vector3 BestPosition = Strip.Position;
            float RequestedAngle = Strip.Angle;
            float BestAngle = RequestedAngle;
            float Nearest = Tile * Tile * .5f;
            Vector2 Aim = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem Floor in Buildings)
            {
                if (Floor.Kind != BuildingKind.Floor || Floor.Floor != Strip.Floor)
                {
                    continue;
                }

                SurfaceItem Card = WallCatalog.FittedModel(Floor.Model);
                if (Card == null || !Card.ModelOriginAtFloorTop || Card.FloorEdgeStrip)
                {
                    continue;
                }

                Vector2 Across = new Vector2(MathF.Cos(Floor.Angle), MathF.Sin(Floor.Angle));
                Vector2 Along = new Vector2(-Across.Y, Across.X);
                HoldFloorStrip(Strip, Floor, Across, Along, Floor.Width * .5f, Floor.Length * .5f, Aim, RequestedAngle, Buildings, ref BestPosition, ref BestAngle, ref Nearest);
                HoldFloorStrip(Strip, Floor, Along, -Across, Floor.Length * .5f, Floor.Width * .5f, Aim, RequestedAngle, Buildings, ref BestPosition, ref BestAngle, ref Nearest);
            }
            Strip.Position = BestPosition;
            Strip.Angle = BestAngle;
            return Nearest < Tile * Tile * .5f;
        }

        static void HoldFloorStrip(BuildingItem Strip, BuildingItem Floor, Vector2 Across, Vector2 Along, float HalfWidth, float HalfLength, Vector2 Aim, float RequestedAngle,
            IList<BuildingItem> Buildings, ref Vector3 BestPosition, ref float BestAngle, ref float Nearest)
        {
            float Angle = MathF.Atan2(-Along.X, Along.Y);
            if (MathF.Abs(MathHelper.WrapAngle(Angle - RequestedAngle)) > MathHelper.PiOver2)
            {
                Angle = MathHelper.WrapAngle(Angle + MathHelper.Pi);
            }
            if (MathF.Abs(MathHelper.WrapAngle(Angle - RequestedAngle)) > MathHelper.PiOver4 + .001f)
            {
                return;
            }

            Vector2 Center = new Vector2(Floor.Position.X, Floor.Position.Y);
            float Side = MathF.CopySign(1f, Vector2.Dot(Aim - Center, Across));
            float Run = MathHelper.Clamp(Vector2.Dot(Aim - Center, Along), -HalfLength, HalfLength);
            Vector2 At = Center + Across * (Side * (HalfWidth + Strip.Width * .5f)) + Along * Run;
            float Distance = Vector2.DistanceSquared(At, Aim);
            if (Distance >= Nearest)
            {
                return;
            }

            Strip.Position = new Vector3(At, FloorWalkTop(Floor) - Strip.Height);
            Strip.Angle = Angle;
            if (!FloorBlocked(Strip, Buildings))
            {
                Nearest = Distance;
                BestPosition = Strip.Position;
                BestAngle = Strip.Angle;
            }
        }

        static bool SnapFloorTrim(BuildingItem Floor, Vector3 Cursor, IList<BuildingItem> Buildings, float Tile)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Floor.Model);
            if (Surface == null || Surface.TrimStart == null || Surface.TrimEnd == null)
            {
                return false;
            }

            Vector3 Original = Floor.Position;
            float RequestedAngle = Floor.Angle;
            Vector3 BestPosition = Original;
            float BestAngle = RequestedAngle;
            float Nearest = Tile * Tile * 0.5f;
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem OtherFloor in Buildings)
            {
                if (OtherFloor == null || OtherFloor.Kind != BuildingKind.Floor || OtherFloor.Floor != Floor.Floor)
                {
                    continue;
                }

                SurfaceItem OtherSurface = WallCatalog.FittedModel(OtherFloor.Model);
                if (OtherSurface == null || OtherSurface.TrimStart == null || OtherSurface.TrimEnd == null || Surface.FloorEdgeStrip != OtherSurface.FloorEdgeStrip)
                {
                    continue;
                }

                HoldTrimJoin(Floor, Surface, Surface.TrimStart, OtherFloor, OtherSurface, OtherSurface.TrimEnd, Buildings, RequestedAngle, Point,
                    ref BestPosition, ref BestAngle, ref Nearest);
                HoldTrimJoin(Floor, Surface, Surface.TrimEnd, OtherFloor, OtherSurface, OtherSurface.TrimStart, Buildings, RequestedAngle, Point,
                    ref BestPosition, ref BestAngle, ref Nearest);
            }

            Floor.Position = BestPosition;
            Floor.Angle = BestAngle;
            return Nearest < Tile * Tile * 0.5f;
        }

        static void HoldTrimJoin(BuildingItem Floor, SurfaceItem Surface, FloorTrimEnd End, BuildingItem OtherFloor, SurfaceItem OtherSurface, FloorTrimEnd OtherEnd,
            IList<BuildingItem> Buildings, float RequestedAngle, Vector2 Cursor, ref Vector3 BestPosition, ref float BestAngle, ref float Nearest)
        {
            float Angle = MathHelper.WrapAngle(OtherFloor.Angle + OtherEnd.Heading - End.Heading);
            if (MathF.Abs(MathHelper.WrapAngle(Angle - RequestedAngle)) > MathHelper.PiOver4 + 0.001f)
            {
                return;
            }

            Vector2 Target = TrimPosition(OtherFloor, OtherSurface, OtherEnd);
            Vector3 Scale = Surface.ModelScale(Floor.Body);
            Vector2 Offset = Vector2.Transform(new Vector2(End.Position.X * Scale.X, End.Position.Y * Scale.Z), Matrix.CreateRotationZ(Angle));
            Vector2 At = Target - Offset;
            float Distance = Vector2.DistanceSquared(Cursor, At);
            if (Distance >= Nearest)
            {
                return;
            }

            float WalkOffset = FloorWalkTop(Floor) - Floor.Position.Z;
            Floor.Angle = Angle;
            Floor.Position = new Vector3(At, FloorWalkTop(OtherFloor) - WalkOffset);
            if (!FloorBlocked(Floor, Buildings))
            {
                Nearest = Distance;
                BestPosition = Floor.Position;
                BestAngle = Floor.Angle;
            }
        }

        static Vector2 TrimPosition(BuildingItem Floor, SurfaceItem Surface, FloorTrimEnd End)
        {
            Vector3 Scale = Surface.ModelScale(Floor.Body);
            Vector2 Offset = new Vector2(End.Position.X * Scale.X, End.Position.Y * Scale.Z);
            return new Vector2(Floor.Position.X, Floor.Position.Y) + Vector2.Transform(Offset, Matrix.CreateRotationZ(Floor.Angle));
        }

        static bool SharesTrimSeam(BuildingItem Floor, BuildingItem OtherFloor)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Floor.Model);
            SurfaceItem OtherSurface = WallCatalog.FittedModel(OtherFloor.Model);
            if (Surface == null || OtherSurface == null || Surface.TrimStart == null || Surface.TrimEnd == null || OtherSurface.TrimStart == null || OtherSurface.TrimEnd == null
                || Surface.FloorEdgeStrip != OtherSurface.FloorEdgeStrip || MathF.Abs(Floor.Position.Z - OtherFloor.Position.Z) > 0.01f)
            {
                return false;
            }

            return TrimEndsMeet(Floor, Surface, Surface.TrimStart, OtherFloor, OtherSurface, OtherSurface.TrimEnd)
                || TrimEndsMeet(Floor, Surface, Surface.TrimEnd, OtherFloor, OtherSurface, OtherSurface.TrimStart);
        }

        static bool TrimEndsMeet(BuildingItem Floor, SurfaceItem Surface, FloorTrimEnd End, BuildingItem OtherFloor, SurfaceItem OtherSurface, FloorTrimEnd OtherEnd)
        {
            float HeadingDifference = Floor.Angle + End.Heading - OtherFloor.Angle - OtherEnd.Heading;
            return MathF.Abs(MathHelper.WrapAngle(HeadingDifference)) < 0.001f
                && Vector2.DistanceSquared(TrimPosition(Floor, Surface, End), TrimPosition(OtherFloor, OtherSurface, OtherEnd)) < 0.01f * 0.01f;
        }

        static void SnapFloorJoin(BuildingItem Floor, Vector3 Cursor, IList<BuildingItem> Buildings, float Tile)
        {
            if (Floor.Floor <= 0)
            {
                return;
            }

            Vector2 Along = new Vector2(MathF.Cos(Floor.Angle), MathF.Sin(Floor.Angle));
            Vector2 Across = new Vector2(-Along.Y, Along.X);
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            Vector2 Half = new Vector2(Floor.Width, Floor.Length) * 0.5f;
            Vector3 Original = Floor.Position;
            Vector3 Best = Original;
            float WalkOffset = FloorWalkTop(Floor) - Original.Z;
            float Nearest = Tile * Tile * 0.5f;
            bool HasLanding = Floor.HasWalkSurface();
            foreach (BuildingItem OtherFloor in Buildings)
            {
                if (OtherFloor == null || OtherFloor.Kind != BuildingKind.Floor || OtherFloor.Floor != Floor.Floor)
                {
                    continue;
                }

                bool AdjustedElevation = MathF.Abs(OtherFloor.Position.Z - BuildFloor.Surface(OtherFloor.Floor)) > 0.01f;
                if (!HasLanding && !AdjustedElevation && !OtherFloor.HasWalkSurface())
                {
                    continue;
                }

                float Parallel = MathF.Abs(MathF.Cos(OtherFloor.Angle - Floor.Angle));
                Vector2 OtherHalf = new Vector2(OtherFloor.Width, OtherFloor.Length) * 0.5f;
                if (Parallel < 0.001f)
                {
                    OtherHalf = new Vector2(OtherHalf.Y, OtherHalf.X);
                }
                else if (Parallel < 0.99999f)
                {
                    continue;
                }

                Vector2 Center = new Vector2(OtherFloor.Position.X, OtherFloor.Position.Y);
                float X = Vector2.Dot(Point - Center, Along);
                float Y = Vector2.Dot(Point - Center, Across);
                Vector2 End = Center + Along * MathF.CopySign(Half.X + OtherHalf.X, X) + Across * FloorEdgeOffset(Y, Half.Y, OtherHalf.Y);
                Vector2 Side = Center + Along * FloorEdgeOffset(X, Half.X, OtherHalf.X) + Across * MathF.CopySign(Half.Y + OtherHalf.Y, Y);
                float Height = FloorWalkTop(OtherFloor) - WalkOffset;
                Vector2[] ArrayJoin = new Vector2[] { End, Side };
                for (int J = 0; J < ArrayJoin.Length; J++)
                {
                    Vector2 Join = ArrayJoin[J];
                    float Distance = Vector2.DistanceSquared(Point, Join);
                    if (Distance < Nearest)
                    {
                        Floor.Position = new Vector3(Join, Height);
                        Vector2 Direction = Across * MathF.CopySign(1f, Y);
                        float HalfSpan = Half.Y;
                        if (J == 0)
                        {
                            Direction = Along * MathF.CopySign(1f, X);
                            HalfSpan = Half.X;
                        }
                        if (HasFloorContact(Floor, OtherFloor, Join - Direction * HalfSpan, Direction) && !FloorBlocked(Floor, Buildings))
                        {
                            Nearest = Distance;
                            Best = Floor.Position;
                        }
                    }
                }
            }

            Floor.Position = Best;
        }

        static float FloorEdgeOffset(float Cursor, float Half, float OtherHalf)
        {
            float Edge = MathF.Abs(OtherHalf - Half);
            if (MathF.Abs(Cursor) <= Edge * 0.5f)
            {
                return 0f;
            }
            return MathF.CopySign(Edge, Cursor);
        }

        static bool HasFloorContact(BuildingItem Floor, BuildingItem OtherFloor, Vector2 Seam, Vector2 Direction)
        {
            if (Floor.WalkTriangleCount() == 0 && OtherFloor.WalkTriangleCount() == 0)
            {
                return true;
            }

            Vector2 Across = new Vector2(-Direction.Y, Direction.X);
            // Sample both sides of the edge so a clipped corner cannot snap across open air.
            for (int S = -1; S <= 1; S++)
            {
                Vector2 At = Seam + Across * S;
                Vector2 Near = At + Direction * 0.25f;
                Vector2 Far = At - Direction * 0.25f;
                if (float.IsFinite(Floor.WalkHeightAt(Near.X, Near.Y)) && float.IsFinite(OtherFloor.WalkHeightAt(Far.X, Far.Y)))
                {
                    return true;
                }
            }

            return false;
        }

        static float FloorWalkTop(BuildingItem Floor)
        {
            if (Floor.WalkTriangleCount() > 0)
            {
                // A walk mesh uses the deck board plane as its origin.
                return Floor.Position.Z;
            }

            float Top = Floor.Position.Z + Floor.Height;
            foreach (BoxVolume WalkSurface in Floor.WalkSurfaces())
            {
                return WalkSurface.Position.Z + WalkSurface.Height;
            }
            return Top;
        }

        static void SnapRailing(BuildingItem Rail, Vector3 Cursor, IList<BuildingItem> Buildings)
        {
            SurfaceItem Card = WallCatalog.FittedModel(Rail.Model);
            if (Card != null && Card.StairTrim == StairTrims.Backing)
            {
                SnapStairBacking(Rail, Cursor, Buildings);
                return;
            }
            if (Card != null && (Card.StairTrim == StairTrims.Panel || Card.StairTrim == StairTrims.Sloped))
            {
                SnapStairSide(Rail, Card, Cursor, Buildings);
                return;
            }
            if (Card != null && Card.StairTrim == StairTrims.Flat && SnapFlatStairBorder(Rail, Cursor, Buildings))
            {
                return;
            }
            if (Card != null && Card.RailingBend != RailingBends.None)
            {
                SnapBentRailing(Rail, Cursor, Buildings, Card.RailingBend);
                return;
            }
            if (Card != null && Card.ExtendsBentRailing && SnapBentRailingExtension(Rail, Cursor, Buildings))
            {
                return;
            }
            if (Card != null && Card.RailingCorner != Vector2.Zero)
            {
                SnapCornerRailing(Rail, Cursor, Buildings, Card);
                return;
            }

            float Nearest = 8f * 8f;
            float OriginalHeight = Rail.Position.Z;
            foreach (BuildingItem Deck in Buildings)
            {
                if (Deck == null || Deck.Kind != BuildingKind.Floor || Deck.Floor != Rail.Floor)
                {
                    continue;
                }

                float Alignment = MathF.Abs(MathF.Cos(Deck.Angle - Rail.Angle));
                Vector2 Along;
                float HalfSpan;
                float HalfDepth;
                if (Alignment > 0.999f)
                {
                    Along = new Vector2(MathF.Cos(Deck.Angle), MathF.Sin(Deck.Angle));
                    HalfSpan = Deck.Width * 0.5f;
                    HalfDepth = Deck.Length * 0.5f;
                }
                else if (Alignment < 0.001f)
                {
                    Along = new Vector2(-MathF.Sin(Deck.Angle), MathF.Cos(Deck.Angle));
                    HalfSpan = Deck.Length * 0.5f;
                    HalfDepth = Deck.Width * 0.5f;
                }
                else
                {
                    continue;
                }

                float Slide = HalfSpan - Rail.Width * 0.5f;
                // Authored end posts can project slightly beyond the standard landing span.
                if (Slide < -Rail.Length * 0.5f)
                {
                    continue;
                }
                Slide = Math.Max(0f, Slide);

                Vector2 Across = new Vector2(-Along.Y, Along.X);
                Vector2 Center = new Vector2(Deck.Position.X, Deck.Position.Y);
                Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
                Vector2 Delta = Point - Center;
                float Edge = MathF.CopySign(HalfDepth, Vector2.Dot(Delta, Across));
                Vector2 At = Center + Along * MathHelper.Clamp(Vector2.Dot(Delta, Along), -Slide, Slide) + Across * Edge;
                float Distance = Vector2.DistanceSquared(Point, At);
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    float Height = OriginalHeight;
                    if (Card != null && Card.StairTrim == StairTrims.Flat)
                    {
                        Height = FloorWalkTop(Deck);
                    }
                    Rail.Position = new Vector3(At, Height);
                }
            }
        }

        static Vector3 StairTrimPoint(BuildingItem Piece, SurfaceItem Surface, Vector3 Point)
        {
            Vector3 Scale = Surface.ModelScale(Piece.Body);
            Vector3 Scaled = new Vector3(Point.X * Scale.X, Point.Y * Scale.Z, Point.Z * Scale.Y);
            return Piece.Position + Vector3.Transform(Scaled, Matrix.CreateRotationZ(Piece.Angle));
        }

        static void SnapStairSide(BuildingItem Trim, SurfaceItem Card, Vector3 Cursor, IList<BuildingItem> Buildings)
        {
            float Nearest = 16f * 16f;
            float CenterDistance = float.PositiveInfinity;
            Vector3 Scale = Card.ModelScale(Trim.Body);
            float Run = Trim.Length * 0.5f - Card.StairTrimFoot.Y * Scale.Z;
            foreach (BuildingItem Stair in Buildings)
            {
                if (Stair == null || Stair.Kind != BuildingKind.Stairs || Stair.Floor != Trim.Floor)
                {
                    continue;
                }

                SurfaceItem StairSurface = WallCatalog.FittedModel(Stair.Model);
                if (StairSurface == null || StairSurface.ArrayFlightOrigins == null)
                {
                    continue;
                }

                Vector3 Along = new Vector3(MathF.Cos(Stair.Angle), MathF.Sin(Stair.Angle), 0f);
                Vector3 Up = new Vector3(-Along.Y, Along.X, 0f);
                Vector3 Delta = Cursor - Stair.Position;
                float Across = Vector3.Dot(Delta, Along);
                float Side = MathF.CopySign(Stair.Width * 0.5f + Trim.Width * 0.5f, Across);
                foreach (Vector3 FlightOrigin in StairSurface.ArrayFlightOrigins)
                {
                    Vector3 Flight = StairTrimPoint(Stair, StairSurface, new Vector3(0f, FlightOrigin.Y, FlightOrigin.Z));
                    if (Vector3.Dot(Flight - Stair.Position, Up) + Run > Stair.Length * 0.5f)
                    {
                        continue;
                    }

                    Vector3 Foot = Flight + Along * Side;
                    Vector3 At = Foot - Up * (Card.StairTrimFoot.Y * Scale.Z) - Vector3.UnitZ * (Card.StairTrimFoot.Z * Scale.Y);
                    float FromSide = Vector3.Dot(Cursor - At, Along);
                    float FromCenter = Vector3.Dot(Cursor - At, Up);
                    float FromEnd = MathF.Max(0f, MathF.Abs(FromCenter) - Trim.Length * 0.5f);
                    float Distance = FromSide * FromSide + FromEnd * FromEnd;
                    float AlongDistance = MathF.Abs(FromCenter);
                    if (Distance < Nearest || (Distance == Nearest && AlongDistance < CenterDistance))
                    {
                        Nearest = Distance;
                        CenterDistance = AlongDistance;
                        Trim.Position = At;
                        Trim.Angle = Stair.Angle;
                    }
                }
            }
        }

        static void SnapStairBacking(BuildingItem Panel, Vector3 Cursor, IList<BuildingItem> Buildings)
        {
            float Nearest = 16f * 16f;
            float RequestedAngle = Panel.Angle;
            foreach (BuildingItem Stair in Buildings)
            {
                if (Stair == null || Stair.Kind != BuildingKind.Stairs || Stair.Floor != Panel.Floor)
                {
                    continue;
                }

                SurfaceItem Surface = WallCatalog.FittedModel(Stair.Model);
                if (Surface == null || Surface.ArrayFlightOrigins == null)
                {
                    continue;
                }

                Vector3 Side = new Vector3(MathF.Cos(Stair.Angle), MathF.Sin(Stair.Angle), 0f);
                Vector3 Up = new Vector3(-Side.Y, Side.X, 0f);
                Vector3 Delta = Cursor - Stair.Position;
                float Along = Vector3.Dot(Delta, Up);
                float Across = Vector3.Dot(Delta, Side);
                float Alignment = MathF.Abs(MathF.Cos(RequestedAngle - Stair.Angle));
                Vector3 At;
                float Angle;
                if (Alignment > 0.99999f)
                {
                    float Slide = MathF.Max(0f, (Stair.Length - Panel.Length) * 0.5f);
                    float Offset = MathF.CopySign((Stair.Width + Panel.Width) * 0.5f, Across);
                    At = Stair.Position + Side * Offset + Up * MathHelper.Clamp(Along, -Slide, Slide);
                    Angle = Stair.Angle;
                }
                else if (Alignment < 0.001f && Panel.Height <= Stair.Height + 0.01f && Surface.StairLandingEdge != Vector3.Zero)
                {
                    Vector3 Edge = StairTrimPoint(Stair, Surface, Surface.StairLandingEdge);
                    At = new Vector3(Edge.X, Edge.Y, Stair.Position.Z) + Up * (Panel.Width * 0.5f);
                    Angle = MathHelper.WrapAngle(Stair.Angle + MathHelper.PiOver2);
                }
                else
                {
                    continue;
                }

                Vector2 Distance = new Vector2(At.X - Cursor.X, At.Y - Cursor.Y);
                if (Distance.LengthSquared() < Nearest)
                {
                    Nearest = Distance.LengthSquared();
                    Panel.Position = At;
                    Panel.Angle = Angle;
                }
            }
        }

        static bool SnapFlatStairBorder(BuildingItem Border, Vector3 Cursor, IList<BuildingItem> Buildings)
        {
            const float Radius = 16f * 16f;
            float Nearest = Radius;
            foreach (BuildingItem Slope in Buildings)
            {
                if (Slope == null || Slope.Kind != BuildingKind.Railing || Slope.Floor > Border.Floor)
                {
                    continue;
                }

                SurfaceItem Card = WallCatalog.FittedModel(Slope.Model);
                if (Card == null || Card.StairTrim != StairTrims.Sloped)
                {
                    continue;
                }

                Vector3 End = StairTrimPoint(Slope, Card, Card.StairTrimTop);
                if (MathF.Abs(End.Z - BuildFloor.Surface(Border.Floor)) > Border.Height)
                {
                    continue;
                }

                Vector3 Up = new Vector3(-MathF.Sin(Slope.Angle), MathF.Cos(Slope.Angle), 0f);
                Vector3 At = End + Up * (Border.Width * 0.5f);
                Vector2 Delta = new Vector2(Cursor.X - At.X, Cursor.Y - At.Y);
                float Distance = Delta.LengthSquared();
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    Border.Position = At;
                    Border.Angle = MathHelper.WrapAngle(Slope.Angle + MathHelper.PiOver2);
                }
            }

            return Nearest < Radius;
        }

        static void SnapBentRailing(BuildingItem Rail, Vector3 Cursor, IList<BuildingItem> Buildings, RailingBends Bend)
        {
            float Nearest = 24f * 24f;
            Vector3 BestPosition = Rail.Position;
            float BestAngle = Rail.Angle;
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem Landing in Buildings)
            {
                if (Landing == null || Landing.Kind != BuildingKind.Floor || Landing.Floor != Rail.Floor)
                {
                    continue;
                }

                SurfaceItem Surface = WallCatalog.FittedModel(Landing.Model);
                if (Surface == null || Surface.RailingBend != Bend || Surface.RailingMount == Vector2.Zero)
                {
                    continue;
                }

                Vector3 Scale = Surface.ModelScale(Landing.Body);
                Vector2 Along = new Vector2(MathF.Cos(Landing.Angle), MathF.Sin(Landing.Angle));
                Vector2 Across = new Vector2(-Along.Y, Along.X);
                Vector2 Center = new Vector2(Landing.Position.X, Landing.Position.Y);
                Vector2 At = Center + Along * (Surface.RailingMount.X * Scale.X) + Across * (Surface.RailingMount.Y * Scale.Z);
                float Distance = Vector2.DistanceSquared(Point, At);
                float Reach = MathF.Max(Rail.Width, Rail.Length) + 8f;
                if (Distance > Reach * Reach)
                {
                    continue;
                }

                Rail.Position = new Vector3(At, FloorWalkTop(Landing));
                Rail.Angle = Landing.Angle;
                foreach (BoxVolume Segment in Rail.ModelSolids())
                {
                    Segment.MapToLocal(Point.X, Point.Y, out float X, out float Y);
                    float AcrossEdge = MathF.Max(0f, MathF.Abs(X) - Segment.Width * 0.5f);
                    float AlongEdge = MathF.Max(0f, MathF.Abs(Y) - Segment.Length * 0.5f);
                    float EdgeDistance = AcrossEdge * AcrossEdge + AlongEdge * AlongEdge;
                    if (EdgeDistance < 8f * 8f)
                    {
                        Distance = MathF.Min(Distance, EdgeDistance);
                    }
                }
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    BestPosition = Rail.Position;
                    BestAngle = Rail.Angle;
                }
            }

            Rail.Position = BestPosition;
            Rail.Angle = BestAngle;
        }

        static bool SnapBentRailingExtension(BuildingItem Rail, Vector3 Cursor, IList<BuildingItem> Buildings)
        {
            const float SnapDistance = 8f * 8f;
            float Nearest = SnapDistance;
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            foreach (BuildingItem Bend in Buildings)
            {
                if (Bend == null || Bend.Kind != BuildingKind.Railing || Bend.Floor != Rail.Floor)
                {
                    continue;
                }

                SurfaceItem Surface = WallCatalog.FittedModel(Bend.Model);
                if (Surface == null || Surface.RailingBend == RailingBends.None)
                {
                    continue;
                }

                Vector2 Along = new Vector2(MathF.Cos(Bend.Angle), MathF.Sin(Bend.Angle));
                Vector2 Across = new Vector2(-Along.Y, Along.X);
                float Alignment = MathF.Abs(MathF.Cos(Rail.Angle - Bend.Angle));
                Vector2 End;
                Vector2 Outward;
                if (Alignment > 0.99999f)
                {
                    End = Surface.RailingStart;
                    Outward = -Along;
                }
                else if (Alignment < 0.001f)
                {
                    End = Surface.RailingEnd;
                    Outward = -Across;
                }
                else
                {
                    continue;
                }

                if (End == Vector2.Zero)
                {
                    continue;
                }

                Vector3 Scale = Surface.ModelScale(Bend.Body);
                Vector2 Center = new Vector2(Bend.Position.X, Bend.Position.Y);
                Vector2 Terminal = Center + Along * (End.X * Scale.X) + Across * (End.Y * Scale.Z);
                Vector2 At = Terminal + Outward * Rail.Width * 0.5f;
                float Distance = Vector2.DistanceSquared(Point, At);
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    Rail.Position = new Vector3(At, Bend.Position.Z);
                }
            }

            return Nearest < SnapDistance;
        }

        static void SnapCornerRailing(BuildingItem Rail, Vector3 Cursor, IList<BuildingItem> Buildings, SurfaceItem Card)
        {
            Vector3 Scale = Card.ModelScale(Rail.Body);
            Vector2 RailAlong = new Vector2(MathF.Cos(Rail.Angle), MathF.Sin(Rail.Angle));
            Vector2 RailAcross = new Vector2(-RailAlong.Y, RailAlong.X);
            Vector2 Offset = RailAlong * (Card.RailingCorner.X * Scale.X) + RailAcross * (Card.RailingCorner.Y * Scale.Z);
            Vector2 Point = new Vector2(Cursor.X, Cursor.Y);
            float Nearest = 8f * 8f;
            foreach (BuildingItem Deck in Buildings)
            {
                if (Deck == null || Deck.Kind != BuildingKind.Floor || Deck.Floor != Rail.Floor)
                {
                    continue;
                }

                Vector2 Along = new Vector2(MathF.Cos(Deck.Angle), MathF.Sin(Deck.Angle));
                Vector2 Across = new Vector2(-Along.Y, Along.X);
                float Alignment = MathF.Abs(Vector2.Dot(Along, RailAlong));
                if (Alignment > .001f && Alignment < .999f)
                {
                    continue;
                }

                float Side = MathF.CopySign(Deck.Width * .5f, Vector2.Dot(Offset, Along));
                float End = MathF.CopySign(Deck.Length * .5f, Vector2.Dot(Offset, Across));
                Vector2 Corner = new Vector2(Deck.Position.X, Deck.Position.Y) + Along * Side + Across * End;
                Vector2 At = Corner - Offset;
                float Distance = Math.Min(Vector2.DistanceSquared(Point, Corner), Vector2.DistanceSquared(Point, At));
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    Rail.Position = new Vector3(At, Rail.Position.Z);
                }
            }
        }

        static bool Supported(BuildingItem Plate, IList<BuildingItem> Buildings)
        {
            if (Plate == null || Plate.Floor <= 0 || (Plate.Kind == BuildingKind.Floor || Plate.Kind == BuildingKind.Roof || Plate.Kind == BuildingKind.Railing))
            {
                return true;
            }

            if (Buildings == null)
            {
                return false;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                BuildingItem Box = Buildings[B];
                if (Box.Kind == BuildingKind.Floor && Box.Floor == Plate.Floor && Box.FootprintContains(Plate.Position.X, Plate.Position.Y))
                {
                    return true;
                }
            }

            return false;
        }

        static bool FloorBlocked(BuildingItem Plate, IList<BuildingItem> Buildings, BuildingItem BaseSupport = null)
        {
            if (Plate == null || Buildings == null)
            {
                return false;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                BuildingItem Other = Buildings[B];
                if (BaseSupport != null && Other == BaseSupport)
                {
                    continue;
                }
                if (Plate.Kind == BuildingKind.Roof)
                {
                    if (Other.Kind == BuildingKind.Roof && Other.Floor == Plate.Floor && Other.Position == Plate.Position)
                    {
                        return true;
                    }
                    continue;
                }
                if (Plate.Kind == BuildingKind.Railing)
                {
                    if (Other.Kind == BuildingKind.Railing && Other.Floor == Plate.Floor && SameRun(Plate, Other) && !SharesStairSide(Plate, Other))
                    {
                        return true;
                    }
                    continue;
                }
                if (Other.Kind == BuildingKind.Floor && Other.Floor == Plate.Floor && Plate.Body.FootprintOverlaps(Other.Body) && !SharesTrimSeam(Plate, Other))
                {
                    return true;
                }
            }

            return false;
        }

        static bool SharesStairSide(BuildingItem Piece, BuildingItem Other)
        {
            SurfaceItem Card = WallCatalog.FittedModel(Piece.Model);
            SurfaceItem OtherCard = WallCatalog.FittedModel(Other.Model);
            return Card != null && OtherCard != null && ((Card.StairTrim == StairTrims.Panel && OtherCard.StairTrim == StairTrims.Sloped)
                || (Card.StairTrim == StairTrims.Sloped && OtherCard.StairTrim == StairTrims.Panel));
        }

        static bool OnWall(BuildingItem Piece, IList<BuildingItem> Buildings)
        {
            if (Piece == null || Buildings == null || (Piece.Kind != BuildingKind.Wall && Piece.Kind != BuildingKind.Door))
            {
                return false;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                if (SameRun(Piece, Buildings[B]))
                {
                    return true;
                }
            }

            return false;
        }

        static bool SameRun(BuildingItem Piece, BuildingItem Other)
        {
            if (Other == null || Piece.Floor != Other.Floor)
            {
                return false;
            }

            if (Other.Kind != BuildingKind.Wall && Other.Kind != BuildingKind.Door && Other.Kind != BuildingKind.Window
                && !(Other.Kind == BuildingKind.Railing && Piece.Kind == BuildingKind.Railing))
            {
                return false;
            }

            float C = (float)System.Math.Cos(Piece.Angle);
            float S = (float)System.Math.Sin(Piece.Angle);
            float Parallel = System.Math.Abs(C * (float)System.Math.Cos(Other.Angle) + S * (float)System.Math.Sin(Other.Angle));
            if (Parallel < 0.92f)
            {
                return false;
            }

            float DX = Other.Position.X - Piece.Position.X;
            float DY = Other.Position.Y - Piece.Position.Y;
            float Across = System.Math.Abs(-DX * S + DY * C);
            if (Across > BuildFloor.Thickness + 0.5f)
            {
                return false;
            }

            float Along = DX * C + DY * S;
            float Overlap = Piece.Width * 0.5f + Other.Width * 0.5f - System.Math.Abs(Along);
            return Overlap > 1f;
        }

        static bool CrossesFurniture(BuildingItem Wall, IList<FurnitureItem> Furniture)
        {
            if (Wall == null || Furniture == null)
            {
                return false;
            }

            for (int F = 0; F < Furniture.Count; F++)
            {
                FurnitureItem Piece = Furniture[F];
                if (Piece == null || Piece.Kind == BoxKind.Passable)
                {
                    continue;
                }

                if (Wall.BlocksWithModel())
                {
                    foreach (BoxVolume Solid in Wall.ModelSolids())
                    {
                        if (VolumesOverlap(Solid, Piece.Body))
                        {
                            return true;
                        }
                    }
                }
                else if (VolumesOverlap(Wall.Body, Piece.Body))
                {
                    return true;
                }
            }

            return false;
        }

        static bool VolumesOverlap(BoxVolume A, BoxVolume B)
        {
            if (!A.FootprintOverlaps(B))
            {
                return false;
            }

            float ATop = A.Position.Z + A.Height;
            float BTop = B.Position.Z + B.Height;
            return ATop > B.Position.Z + 0.5f && BTop > A.Position.Z + 0.5f;
        }

        static BuildingItem FloorTile(Vector3 Cursor, int Floor, bool Grid, float Tile, SurfaceItem Card, float Angle)
        {
            BuildingItem Box = new BuildingItem();
            Box.Kind = BuildingKind.Floor;
            Box.Floor = Floor;
            Box.Width = Tile;
            Box.Length = Tile;
            Box.Height = 4f;
            if (Card.ModelSize.X > 0f)
            {
                Box.Width = Tile * Card.ModelSize.X / 3f;
                Box.Length = Tile * Card.ModelSize.Z / 3f;
                if (Box.Width < Tile || Box.Length < Tile)
                {
                    Box.Angle = Angle;
                }
            }

            float GridWidth = Box.Width;
            float GridLength = Box.Length;
            if (Grid)
            {
                Box.Angle = MathF.Round(Box.Angle / MathHelper.PiOver2) * MathHelper.PiOver2;
                if (MathF.Abs(MathF.Sin(Box.Angle)) > 0.5f)
                {
                    GridWidth = Box.Length;
                    GridLength = Box.Width;
                }
            }
            Vector3 Along = BuildFloor.SnapCenter(Cursor, GridWidth, Grid);
            Vector3 Across = BuildFloor.SnapCenter(Cursor, GridLength, Grid);
            Box.Position = new Vector3(Along.X, Across.Y, BuildFloor.Surface(Floor));
            Paint(Box, Card.Name);
            return Box;
        }

        static void Paint(BuildingItem Box, string Texture)
        {
            if (Box == null || string.IsNullOrEmpty(Texture) || Texture == "Wall")
            {
                return;
            }

            SurfaceItem Card = WallCatalog.Find(Texture);
            if (Card == null || Card.Use == SurfaceUse.Door || Card.Use == SurfaceUse.Window)
            {
                return;
            }

            Box.Interaction = Card.Name;
            Box.Swatch = Card.Swatch;
            Box.Price = Card.Price;
            Stamp(Box, Card);
        }

        static BuildingItem PostPiece(Vector3 At, int Floor)
        {
            BuildingItem Post = new BuildingItem();
            Post.Kind = BuildingKind.Wall;
            Post.Floor = Floor;
            Post.Width = BuildFloor.Thickness;
            Post.Length = BuildFloor.Thickness;
            Post.Height = BuildFloor.Story;
            Post.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
            return Post;
        }

        static BuildingItem Nearest(IList<BuildingItem> Buildings, Vector3 Cursor, int Floor, bool SolidOnly)
        {
            BuildingItem Best = null;
            float BestDistance = 16f;
            if (Buildings == null)
            {
                return null;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                BuildingItem Box = Buildings[B];
                if (Box.Floor != Floor)
                {
                    continue;
                }

                if (SolidOnly)
                {
                    SurfaceItem Surface = WallCatalog.FittedModel(Box.Model);
                    if (Box.Kind != BuildingKind.Wall || Box.Height < BuildFloor.Story * 0.5f || (Surface != null && Surface.Use == SurfaceUse.WallSection))
                    {
                        continue;
                    }
                }
                else if (Box.Kind != BuildingKind.Wall && Box.Kind != BuildingKind.Door && Box.Kind != BuildingKind.Window && Box.Kind != BuildingKind.Railing)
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
            Vector3 Start;
            Vector3 End;
            Ends(Wall, out Start, out End);
            return DistanceToSegment(Start, End, Cursor);
        }

        static void Ends(BuildingItem Wall, out Vector3 Start, out Vector3 End)
        {
            float C = (float)System.Math.Cos(Wall.Angle);
            float S = (float)System.Math.Sin(Wall.Angle);
            Vector3 Dir = new Vector3(C, S, 0f) * (Wall.Width * 0.5f);
            Start = new Vector3(Wall.Position.X, Wall.Position.Y, 0f) - Dir;
            End = new Vector3(Wall.Position.X, Wall.Position.Y, 0f) + Dir;
        }

        static float DistanceToSegment(Vector3 Start, Vector3 End, Vector3 Point)
        {
            float SX = End.X - Start.X;
            float SY = End.Y - Start.Y;
            float Len2 = SX * SX + SY * SY;
            float T = 0f;
            if (Len2 > 0.01f)
            {
                T = ((Point.X - Start.X) * SX + (Point.Y - Start.Y) * SY) / Len2;
                if (T < 0f)
                {
                    T = 0f;
                }
                else if (T > 1f)
                {
                    T = 1f;
                }
            }

            float DX = Start.X + SX * T - Point.X;
            float DY = Start.Y + SY * T - Point.Y;
            return (float)System.Math.Sqrt(DX * DX + DY * DY);
        }

        static float CutWidth(SurfaceItem Card, BuildingItem Host, float Tile, bool Window)
        {
            if (Card == null || Card.Span <= 0f || Card.Rise <= 0f || Host == null)
            {
                return Tile;
            }

            float Height;
            if (Window && Card.ModelSize.X <= 0f)
            {
                Height = Host.Height * Card.Rise / WallCatalog.KitRise;
            }
            else
            {
                Height = Host.Height;
            }
            return Card.Span / Card.Rise * Height;
        }

        static float CutHeight(SurfaceItem Card, BuildingItem Host, bool Window)
        {
            if (Window)
            {
                if (Card != null && Card.ModelSize.X > 0f)
                {
                    return Host.Height;
                }
                if (Card != null && Card.Rise > 0f)
                {
                    return Host.Height * Card.Rise / WallCatalog.KitRise;
                }

                return Host.Height * 0.35f;
            }

            if (Card != null && Card.Rise > 0f)
            {
                return Host.Height;
            }

            return Host.Height * 0.92f;
        }

        static bool Opening(BuildingItem Host, Vector3 Cursor, float Length, bool Exact, out Vector3 A, out Vector3 B)
        {
            Vector3 Start;
            Vector3 End;
            Ends(Host, out Start, out End);
            float DX = End.X - Start.X;
            float DY = End.Y - Start.Y;
            float Span = (float)System.Math.Sqrt(DX * DX + DY * DY);
            A = Start;
            B = End;
            if (Span < 1f || (Exact && Length > Span + 0.01f))
            {
                return false;
            }

            float OpeningLength;
            if (Exact)
            {
                OpeningLength = Length;
            }
            else
            {
                OpeningLength = System.Math.Min(Length, Span);
            }
            float Half = OpeningLength * 0.5f;
            float Along = ((Cursor.X - Start.X) * DX + (Cursor.Y - Start.Y) * DY) / Span;
            if (Along < Half)
            {
                Along = Half;
            }
            else if (Along > Span - Half)
            {
                Along = Span - Half;
            }

            Vector3 Dir = new Vector3(DX / Span, DY / Span, 0f);
            A = Start + Dir * (Along - Half);
            B = Start + Dir * (Along + Half);
            return true;
        }

        static BuildingItem OpeningPiece(BuildingItem Host, Vector3 Cursor, float Tile, bool Window, SurfaceItem Card)
        {
            Vector3 A;
            Vector3 B;
            float Length = CutWidth(Card, Host, Tile, Window);
            bool Exact = Card != null && Card.Span > 0f;
            if (!Opening(Host, Cursor, Length, Exact, out A, out B))
            {
                return PostPiece(Cursor, Host.Floor);
            }

            float Rise = CutHeight(Card, Host, Window);
            float Base;
            if (Window)
            {
                Base = SillHeight(Card, Host, Rise);
            }
            else
            {
                Base = 0f;
            }
            BuildingKind OpeningKind;
            if (Window)
            {
                OpeningKind = BuildingKind.Window;
            }
            else
            {
                OpeningKind = BuildingKind.Door;
            }
            BuildingItem Piece = Between(A, B, Host.Floor, Host.Position.Z + Base, Rise, OpeningKind);
            if (Window)
            {
                Piece.Interaction = "Window";
            }
            else
            {
                Piece.Interaction = "Door";
            }
            Stamp(Piece, Card);
            return Piece;
        }

        static float SillHeight(SurfaceItem Card, BuildingItem Host, float Rise)
        {
            if (Card != null && Card.ModelSize.X > 0f)
            {
                return 0f;
            }
            float Sill = Host.Height * 0.35f;
            if (Card != null && Card.Rise > 0f && Sill + Rise > Host.Height - 4f)
            {
                Sill = System.Math.Max(0f, Host.Height - Rise - 4f);
            }

            return Sill;
        }

        static void Split(BuildingItem Host, Vector3 Cursor, float Tile, bool Window, SurfaceItem Card, List<BuildingItem> Add)
        {
            Vector3 Start;
            Vector3 End;
            Ends(Host, out Start, out End);
            Vector3 A;
            Vector3 B;
            float Length = CutWidth(Card, Host, Tile, Window);
            bool Exact = Card != null && Card.Span > 0f;
            if (!Opening(Host, Cursor, Length, Exact, out A, out B))
            {
                return;
            }

            AddPiece(Carry(Host, Between(Start, A, Host.Floor, Host.Position.Z, Host.Height, BuildingKind.Wall)), Add);
            AddPiece(Carry(Host, Between(B, End, Host.Floor, Host.Position.Z, Host.Height, BuildingKind.Wall)), Add);
            if (Window)
            {
                float Rise = CutHeight(Card, Host, true);
                float Sill = SillHeight(Card, Host, Rise);
                if (Sill > 0f)
                {
                    Add.Add(Carry(Host, Between(A, B, Host.Floor, Host.Position.Z, Sill, BuildingKind.Wall)));
                }
                float Header = Host.Height - Sill - Rise;
                if (Header > 1f)
                {
                    Add.Add(Carry(Host, Between(A, B, Host.Floor, Host.Position.Z + Sill + Rise, Header, BuildingKind.Wall)));
                }

                BuildingItem Glass = Between(A, B, Host.Floor, Host.Position.Z + Sill, Rise, BuildingKind.Window);
                Glass.Interaction = "Window";
                Stamp(Glass, Card);
                Add.Add(Glass);
            }
            else
            {
                BuildingItem Door = Between(A, B, Host.Floor, Host.Position.Z, CutHeight(Card, Host, false), BuildingKind.Door);
                Door.Interaction = "Door";
                Stamp(Door, Card);
                Add.Add(Door);
            }
        }

        internal static void Stamp(BuildingItem Piece, SurfaceItem Card)
        {
            if (Piece == null || Card == null || string.IsNullOrEmpty(Card.Model))
            {
                return;
            }

            Piece.Model = Card.Model;
            Piece.ModelMeters = Card.Rise;
            Piece.ModelShift = Card.ModelShift;
            Piece.Swatch = Card.Swatch;
            Piece.Price = Card.Price;
            if (Card.ModelSize.X > 0f)
            {
                Piece.Interaction = Card.Name;
            }
        }

        static BuildingItem Carry(BuildingItem Host, BuildingItem Piece)
        {
            Piece.Swatch = Host.Swatch;
            Piece.Paint = Host.Paint;
            Piece.Price = Host.Price;
            if (!string.IsNullOrEmpty(Host.Interaction))
            {
                Piece.Interaction = Host.Interaction;
            }
            SurfaceItem Surface = WallCatalog.FittedModel(Host.Model);
            if (Surface != null)
            {
                Stamp(Piece, Surface);
            }
            return Piece;
        }

        static void AddPiece(BuildingItem Piece, List<BuildingItem> Add)
        {
            if (Piece.Width < 1f)
            {
                return;
            }

            Add.Add(Piece);
        }

        static BuildingItem Between(Vector3 A, Vector3 B, int Floor, float Z, float Height, BuildingKind Kind)
        {
            float DX = B.X - A.X;
            float DY = B.Y - A.Y;
            float Span = (float)System.Math.Sqrt(DX * DX + DY * DY);
            BuildingItem Piece = new BuildingItem();
            Piece.Kind = Kind;
            Piece.Floor = Floor;
            Piece.Height = Height;
            Piece.Width = System.Math.Max(Span, 0.01f);
            Piece.Length = BuildFloor.Thickness;
            Piece.Angle = (float)System.Math.Atan2(DY, DX);
            Piece.Position = new Vector3((A.X + B.X) * 0.5f, (A.Y + B.Y) * 0.5f, Z);
            return Piece;
        }
    }
}
