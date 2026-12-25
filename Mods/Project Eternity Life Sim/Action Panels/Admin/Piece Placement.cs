using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The asset, wall, house or copied group the player drags into the world from Assets, Model or Scene, the ghost previewed under the
    // pointer, and the edits that drop it.
    internal sealed class PiecePlacement
    {
        // The dragged asset, or null when nothing is being placed.
        internal string Name;
        // The catalog layout a linked house or group was copied from.
        internal BuildResult Catalog;
        internal float Angle;
        internal BuildResult Preview;
        internal MapInfo.PieceSelection Destination;
        // A whole house placed as one list of pieces.
        internal List<BuildingItem> ListHouseBuildings;
        internal List<FurnitureItem> ListHouseFurniture;
        // The first end of a wall drawn with two clicks.
        MapInfo SpanChunk;
        Vector3 SpanStart;
        // Walls such as beams placed above the floor.
        bool Overhead;
        // Places copies of a module end to end from the first click to the pointer. It stays on for the next module dragged.
        internal bool Repeating;
        // Extra space between repeated copies, as a fraction of the module's length. Negative values overlap them.
        internal float RepeatGap;
        // Each copy of the row being previewed, with its own ghost and reason.
        readonly List<BuildResult> ListRepeatCopy;

        const int MaxRepeatCount = 64;
        const float RepeatGapStep = .05f;

        internal PiecePlacement()
        {
            ListRepeatCopy = new List<BuildResult>();
        }

        internal void Begin(string DraggedName, float StartAngle)
        {
            Name = DraggedName;
            Angle = StartAngle;
        }

        internal void Rotate(float Turn)
        {
            Angle = MathHelper.WrapAngle(Angle + Turn);
        }

        internal void ToggleOverhead()
        {
            Overhead = !Overhead;
        }

        // Whether the piece in hand is placed as a repeated row.
        internal bool RepeatsAlongEdge()
        {
            return Repeating && Name != null && WallPlan.CanRepeat(Name);
        }

        internal void ToggleRepeat()
        {
            Repeating = !Repeating;
            SpanChunk = null;
            ListRepeatCopy.Clear();
        }

        internal void ChangeRepeatGap(int Steps)
        {
            RepeatGap = MathHelper.Clamp(RepeatGap + Steps * RepeatGapStep, -.5f, 2f);
        }

        // The row being previewed, for the status line.
        internal string GetRepeatSummary()
        {
            string Gap = Convert.ToInt32(RepeatGap * 100f).ToString("+0;-0;0") + "%";
            if (SpanChunk == null)
            {
                return "Repeat along edge, spacing " + Gap + ". Click where the row starts.  [ ] spacing   E single piece";
            }
            return ListRepeatCopy.Count + " copies, spacing " + Gap + ". Click where the row ends.  [ ] spacing   R turns the copies   Esc cancels";
        }

        internal bool PlacesHouse()
        {
            return ListHouseBuildings != null;
        }

        // Starts dragging an asset row. Houses and saved groups load their pieces first; returns false with the reason when they cannot.
        internal bool LoadAsset(string AssetName, bool LinkOnDrop, SceneGroup Group, out string Hint)
        {
            Begin(AssetName, 0f);
            bool IsHouse = Name == CatalogLayout.Cottage || Name == CatalogLayout.Tavern;
            bool IsGroup = Name.StartsWith(CatalogLayout.Prefix, StringComparison.Ordinal);
            if (LinkOnDrop && (IsHouse || IsGroup))
            {
                Catalog = CatalogLayout.Load(Name);
                BuildResult Copy = new BuildResult();
                Copy.Valid = true;
                foreach (PlacedPiece Template in CatalogLayout.Pieces(Catalog.AddBuilding, Catalog.AddFurniture))
                {
                    PlacedPiece Part = CatalogLayout.Clone(Template);
                    Part.CatalogMemberId = Guid.Empty;
                    CatalogLayout.Add(Copy, Part);
                }

                if (IsHouse)
                {
                    ListHouseBuildings = Copy.AddBuilding;
                    ListHouseFurniture = Copy.AddFurniture;
                }
                else
                {
                    Group.Copies = Copy;
                }
                Hint = "Drag into the world to place a linked layout.";
                return true;
            }

            if (IsGroup)
            {
                string PathName = Path.Combine(SceneGroup.GroupFolder, Name.Substring(CatalogLayout.Prefix.Length) + ".bin");
                Group.Copies = StructureFile.ReadGroup(PathName);
                if (Group.Copies == null)
                {
                    Hint = "The saved group is empty or incomplete.";
                    return false;
                }

                Hint = "Drag the group into the world. R rotates. G snaps. Esc cancels.";
                return true;
            }

            if (Name == CatalogLayout.Cottage)
            {
                CottageLayout House = new CottageLayout(true);
                if (House.Build())
                {
                    ListHouseBuildings = House.Buildings;
                    ListHouseFurniture = House.Furniture;
                }
            }
            else if (Name == CatalogLayout.Tavern)
            {
                TavernLayout House = new TavernLayout();
                if (House.Build())
                {
                    ListHouseBuildings = House.Buildings;
                    ListHouseFurniture = House.Furniture;
                }
            }
            if (IsHouse && ListHouseBuildings == null)
            {
                Hint = "The house layout could not load its pieces.";
                return false;
            }

            Hint = "Drag into the world and release to place.  R rotates   Esc cancels";
            return true;
        }

        // Previews a wall or catalog piece at Destination, which the editor picked under the pointer.
        internal void PreviewPiece(ChunkSurfaceHit Hit, Vector3 Ground, float Tile, int Floor, bool Grid)
        {
            if (WallCatalog.Find(Name) == null)
            {
                Preview = BuildPlan.EditorPlacement(Name, Destination, Floor, Grid, Tile, Angle);
                if (Preview.FurnitureGhost != null && Preview.Valid)
                {
                    BuildPlan.AlignGroundDressing(Preview.FurnitureGhost, Destination);
                    RockMount.Fit(Preview.FurnitureGhost, Destination.Point, Hit.Normal);
                }
                return;
            }

            Vector3 Anchor = Destination.Point;
            if (SpanChunk != null)
            {
                Vector3 ChunkPoint = ChunkOrigin.Rebase(SpanStart, SpanChunk, Hit.Chunk);
                Anchor = Destination.Point + ChunkPoint - Ground;
            }
            ListRepeatCopy.Clear();
            if (RepeatsAlongEdge() && SpanChunk != null)
            {
                Preview = PreviewRepeat(Anchor, Destination.Point, Floor, Grid, Tile, Hit.Building == null && Hit.Furniture == null, Ground.Z);
                return;
            }
            if (WallPlan.IsSpan(Name) && SpanChunk == null)
            {
                Preview = WallPlan.Preview(Name, Destination.Point, Anchor, false, Floor, Grid, Tile, Destination.Buildings, Destination.Furniture, Angle, Overhead);
            }
            else
            {
                Preview = WallPlan.Commit(Name, Destination.Point, Anchor, SpanChunk != null, Floor, Grid, Tile, Destination.Buildings, Destination.Furniture, Angle, Overhead);
            }
            if (Preview.Valid && Hit.Building == null && Hit.Furniture == null && Preview.RemoveBuilding.Count == 0 && Preview.BuildingGhost != null)
            {
                float Base = Preview.BuildingGhost.Position.Z;
                if (MathF.Abs(Base - BuildFloor.Surface(Floor)) < .01f)
                {
                    foreach (BuildingItem AddedBuilding in Preview.AddBuilding)
                    {
                        AddedBuilding.Position += Vector3.UnitZ * Ground.Z;
                    }
                }
            }
        }

        // Copies of the module from Start toward End, turned along the line and kept within it. The grid puts both ends on tile corners
        // so the row lines up with deck and floor edges. Copies on the bare ground rise to it, as a single piece does.
        BuildResult PreviewRepeat(Vector3 Start, Vector3 End, int Floor, bool Grid, float Tile, bool OnGround, float GroundHeight)
        {
            Vector3 RowStart = BuildFloor.SnapCorner(Start, Tile, Grid);
            Vector3 RowEnd = BuildFloor.SnapCorner(End, Tile, Grid);
            if (!Grid)
            {
                RowStart = Start;
                RowEnd = End;
            }
            Vector2 Line = new Vector2(RowEnd.X - RowStart.X, RowEnd.Y - RowStart.Y);
            float Length = Line.Length();
            float LineAngle = 0f;
            if (Length > .01f)
            {
                LineAngle = MathF.Atan2(Line.Y, Line.X);
            }
            Vector2 Direction = new Vector2(MathF.Cos(LineAngle), MathF.Sin(LineAngle));
            BuildResult FirstCopy = WallPlan.Commit(Name, RowStart, RowStart, false, Floor, false, Tile, Destination.Buildings, Destination.Furniture, LineAngle + Angle, Overhead);
            float ModuleLength = FirstCopy.BuildingGhost.Width;
            float Step = ModuleLength * (1f + RepeatGap);
            int Count = 1;
            if (Step > .01f && Length > ModuleLength)
            {
                Count = Math.Min(MaxRepeatCount, Convert.ToInt32(MathF.Floor((Length - ModuleLength) / Step + 1.001f)));
            }

            BuildResult Row = new BuildResult();
            Row.Valid = true;
            for (int C = 0; C < Count; C++)
            {
                float Along = ModuleLength * .5f + C * Step;
                Vector3 Center = new Vector3(RowStart.X + Direction.X * Along, RowStart.Y + Direction.Y * Along, RowStart.Z);
                BuildResult Copy = WallPlan.Commit(Name, Center, Center, false, Floor, false, Tile, Destination.Buildings, Destination.Furniture, LineAngle + Angle, Overhead);
                if (Copy.Valid && OnGround && Copy.RemoveBuilding.Count == 0 && MathF.Abs(Copy.BuildingGhost.Position.Z - BuildFloor.Surface(Floor)) < .01f)
                {
                    foreach (BuildingItem AddedBuilding in Copy.AddBuilding)
                    {
                        AddedBuilding.Position += Vector3.UnitZ * GroundHeight;
                    }
                }
                ListRepeatCopy.Add(Copy);
                if (!Copy.Valid && Row.Valid)
                {
                    Row.Valid = false;
                    Row.Reason = Copy.Reason + " (copy " + (C + 1) + " of " + Count + ")";
                }
                Row.AddBuilding.AddRange(Copy.AddBuilding);
                Row.RemoveBuilding.AddRange(Copy.RemoveBuilding);
                Row.AddFurniture.AddRange(Copy.AddFurniture);
                Row.RemoveFurniture.AddRange(Copy.RemoveFurniture);
            }
            Row.BuildingGhost = FirstCopy.BuildingGhost;
            return Row;
        }

        // A span wall or a repeated row drops on its second click; the first one only marks where it starts.
        internal bool WaitsForSpanStart(bool IsModel)
        {
            return !IsModel && (WallPlan.IsSpan(Name) || RepeatsAlongEdge()) && SpanChunk == null;
        }

        internal void StartSpan(MapInfo Chunk, Vector3 Start)
        {
            SpanChunk = Chunk;
            SpanStart = Start;
        }

        // On a lot, the house pieces join the lot's structure; elsewhere the ground under the house is graded.
        internal WorldEdit CreateHouseEdit(MapInfo Chunk, Vector3 At)
        {
            MapInfo.PieceSelection Home = Chunk.SelectPieces(At);
            if (Home.Lot == null)
            {
                return new GradedHousePlacementEdit(Name, Chunk, At, Angle, ListHouseBuildings, ListHouseFurniture);
            }

            BuildResult House = new BuildResult();
            House.Valid = true;
            Vector3 Offset = Home.Point;
            Offset.Z = 0f;
            foreach (BuildingItem Part in ListHouseBuildings)
            {
                HousePlacementEdit.Orient(Part, Angle, At.Z);
                Part.Position += Offset;
                House.AddBuilding.Add(Part);
            }
            foreach (FurnitureItem Furnishing in ListHouseFurniture)
            {
                HousePlacementEdit.Orient(Furnishing, Angle, At.Z);
                Furnishing.Position += Offset;
                House.AddFurniture.Add(Furnishing);
            }
            return new ArchitecturePlacementEdit(Name, Home, House);
        }

        // A dungeon's entrance on open ground is a building of its own. On a lot or in a house it is one of their pieces.
        internal bool IsBuildingOfItsOwn()
        {
            return Name == "Dungeon Gate" && Destination.Lot == null && Destination.Structure == null;
        }

        // The ground under the entrance is graded, as it is under a house.
        internal WorldEdit CreateEntranceEdit(MapInfo Chunk)
        {
            FurnitureItem Entrance = Preview.AddFurniture[0];
            Vector3 Ground = Entrance.Position;
            float EntranceAngle = Entrance.Angle;
            Entrance.SetTransform(Vector3.Zero, 0f);
            return new GradedHousePlacementEdit(Name, Chunk, Ground, EntranceAngle, new List<BuildingItem>(), Preview.AddFurniture);
        }

        // A piece dropped on an empty lot goes in the lot's own structure, whose origin moves the preview.
        internal void MovePreviewOntoLot()
        {
            if (Preview == null || !Preview.Valid || Destination.Lot == null || Destination.Structure != null)
            {
                return;
            }

            Vector3 Ground = Destination.Point;
            Destination = Destination.Chunk.SelectPieces(Ground);
            Vector3 Shift = Destination.Point - Ground;
            foreach (FurnitureItem AddedFurniture in Preview.AddFurniture)
            {
                AddedFurniture.Position += Shift;
            }
            foreach (BuildingItem AddedBuilding in Preview.AddBuilding)
            {
                AddedBuilding.Position += Shift;
            }
        }

        internal void DrawHouse(GraphicsDevice Device, List<BuildingItem> ListBuildings, List<FurnitureItem> ListFurniture, bool Valid, Vector3 At, Matrix View, Matrix Lens)
        {
            Matrix LocalView = Matrix.CreateRotationY(-Angle) * Matrix.CreateTranslation(At) * View;
            foreach (BuildingItem GhostBuilding in ListBuildings)
            {
                PlacedBoxDraw.Ghost(Device, GhostBuilding, Valid, LocalView, Lens, Vector3.Zero);
            }
            foreach (FurnitureItem GhostFurniture in ListFurniture)
            {
                PlacedBoxDraw.Ghost(Device, GhostFurniture, Valid, LocalView, Lens, Vector3.Zero);
            }
        }

        internal void DrawPreview(GraphicsDevice Device, Matrix View, Matrix Lens)
        {
            if (Preview == null)
            {
                return;
            }

            if (ListRepeatCopy.Count > 0)
            {
                foreach (BuildResult RepeatCopy in ListRepeatCopy)
                {
                    PlacedBoxDraw.Ghost(Device, RepeatCopy.BuildingGhost, RepeatCopy.Valid, View, Lens, Destination.RenderShift);
                }
            }
            else if (Preview.BuildingGhost != null)
            {
                PlacedBoxDraw.Ghost(Device, Preview.BuildingGhost, Preview.Valid, View, Lens, Destination.RenderShift);
            }
            else if (Preview.FurnitureGhost != null)
            {
                PlacedBoxDraw.Ghost(Device, Preview.FurnitureGhost, Preview.Valid, View, Lens, Destination.RenderShift);
            }
        }

        internal void Clear()
        {
            Name = null;
            Catalog = null;
            SpanChunk = null;
            ListRepeatCopy.Clear();
            Overhead = false;
            ListHouseBuildings = null;
            ListHouseFurniture = null;
            Preview = null;
        }
    }
}
