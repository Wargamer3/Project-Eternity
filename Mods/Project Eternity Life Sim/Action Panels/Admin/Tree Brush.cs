using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TreePlacement
    {
        internal readonly MapInfo Chunk;
        internal readonly ScatterSpot Spot;
        internal Vector2 Local => new Vector2(Spot.Position.X, Spot.Position.Y);
        internal Vector2 World => Local + new Vector2(Chunk.MapMapContainer.OffsetX, Chunk.MapMapContainer.OffsetY);

        internal TreePlacement(MapInfo Chunk, ScatterSpot Spot)
        {
            this.Chunk = Chunk;
            this.Spot = Spot;
        }
    }

    internal sealed class TreeStroke : WorldEdit
    {
        readonly WorldSlot Slot;
        readonly Dictionary<Point, Dictionary<Vector2, ScatterSpot?>> Changes = new Dictionary<Point, Dictionary<Vector2, ScatterSpot?>>();

        internal TreeStroke(List<TreePlacement> Placements, bool Removing)
            : base(GetLabel(Removing))
        {
            Slot = WorldStream.Slot;
            foreach (TreePlacement Placement in Placements)
            {
                Point Cell = new Point(Placement.Chunk.ChunkX, Placement.Chunk.ChunkZ);
                if (!Changes.TryGetValue(Cell, out Dictionary<Vector2, ScatterSpot?> Sites))
                {
                    Sites = new Dictionary<Vector2, ScatterSpot?>();
                    Changes.Add(Cell, Sites);
                }
                ScatterSpot Edit = new ScatterSpot();
                if (!Removing)
                {
                    Edit.Model = Path.GetRelativePath(WorldSlot.ModelsRoot(), Placement.Spot.Model);
                    Edit.Height = Placement.Spot.Height;
                }
                Sites[Placement.Local] = Edit;
            }
        }

        static string GetLabel(bool Removing)
        {
            if (Removing)
            {
                return "erase trees";
            }
            return "plant trees";
        }

        internal override bool Switch()
        {
            if (Slot == null || WorldStream.Slot != Slot || Changes.Count == 0)
            {
                return false;
            }
            Dictionary<Point, MapInfo> Chunks = new Dictionary<Point, MapInfo>();
            foreach (Point Cell in Changes.Keys)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                if (Chunk == null || Chunk.Heights == null)
                {
                    return false;
                }
                Chunks.Add(Cell, Chunk);
            }
            foreach (KeyValuePair<Point, MapInfo> Entry in Chunks)
            {
                MapInfo Chunk = Entry.Value;
                if (Chunk.Forest == null)
                {
                    Chunk.Forest = new ForestRecipe();
                }
                Dictionary<Vector2, ScatterSpot?> Sites = Changes[Entry.Key];
                foreach (Vector2 Site in new List<Vector2>(Sites.Keys))
                {
                    ScatterSpot? Next = Sites[Site];
                    Sites[Site] = Chunk.Forest.TreeEdits.TryGetValue(Site, out ScatterSpot Previous) ? Previous : null;
                    if (Next.HasValue)
                    {
                        Chunk.Forest.TreeEdits[Site] = Next.Value;
                    }
                    else
                    {
                        Chunk.Forest.TreeEdits.Remove(Site);
                    }
                }
                ForestScatter.Fill(Chunk);
                LifeSimRenderResources.ForgetForestChunk(Chunk);
                ForestCanopy.RefreshEditedTrees(Chunk);
                Chunk.Forest.CanopyChanged = true;
                if (Chunk.Physics != null)
                {
                    Chunk.Physics.SyncChunkSolids(Chunk);
                }
                WorldStream.QueueChunkSave(Chunk);
            }
            return true;
        }
    }

    // The Trees tab: plants one tree or paints a weighted mix of species, removes or erases trees, and marks exclusion zones.
    // Planting follows the filters and keeps its spacing from planned and existing trees and from structures.
    sealed class TreeBrush
    {
        public enum Tools { Plant, Grove, Remove, Erase, Exclude, Generate }

        const int MaximumSpeciesWeight = 3;

        public Tools Tool;
        public int Radius = 112;
        public int Density = 75;
        public int Spacing = 64;
        public string SingleModel;
        // The grove's species in the order they were chosen, and how often each is planted relative to the others.
        public readonly List<string> ListGroveModels;
        readonly Dictionary<string, int> DicWeightByModel;
        public readonly TreeFilters Filters;
        public readonly TreeGenerator Generator;
        // The tree list grouped by the folder each model sits in.
        internal readonly TagFolders Folders;
        public readonly List<TreePlacement> ListPreview;
        public readonly List<TreePlacement> ListStroke;
        readonly List<Structure> ListNearStructures;
        readonly List<PieceGroup> ListNearGroups;
        // Far triangles of one tree of each model, and whether it has a far impostor, learned when its model is drawn.
        readonly Dictionary<string, int> DicFarTrianglesByModel;
        readonly Dictionary<string, bool> DicImpostorByModel;
        public bool Dragging;

        public bool Removing
        {
            get
            {
                return Tool == Tools.Remove || Tool == Tools.Erase;
            }
        }

        public TreeBrush()
        {
            ListGroveModels = new List<string>();
            DicWeightByModel = new Dictionary<string, int>();
            Filters = new TreeFilters();
            Generator = new TreeGenerator();
            Folders = new TagFolders();
            ListPreview = new List<TreePlacement>();
            ListStroke = new List<TreePlacement>();
            ListNearStructures = new List<Structure>();
            ListNearGroups = new List<PieceGroup>();
            DicFarTrianglesByModel = new Dictionary<string, int>();
            DicImpostorByModel = new Dictionary<string, bool>();
        }

        public void Open()
        {
            if (SingleModel != null)
            {
                return;
            }
            foreach (string Model in ForestScatter.ArrayDetailedTrees)
            {
                if (File.Exists(Model))
                {
                    SingleModel = Model;
                    ListGroveModels.Add(Model);
                    DicWeightByModel[Model] = 1;
                    return;
                }
            }
        }

        public static string Name(string Model)
        {
            return Path.GetFileName(Path.GetDirectoryName(Model)) + " / " + Path.GetFileNameWithoutExtension(Model);
        }

        // The tree models found on disk, as the tab lists them.
        public void AddRows(List<string> ListRows, string Search)
        {
            Folders.Start(Search.Length == 0);
            foreach (string Model in ForestScatter.ArrayDetailedTrees)
            {
                string ModelName = Name(Model);
                string ModelFolder = Path.GetFileName(Path.GetDirectoryName(Model));
                if (File.Exists(Model) && ModelName.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0 && Folders.Shows(ModelName, ModelFolder))
                {
                    ListRows.Add(ModelName);
                }
            }
        }

        // The row is the planted model or one of the grove's species.
        public bool IsChosen(string ModelName)
        {
            if (Tool == Tools.Plant)
            {
                return SingleModel != null && Name(SingleModel) == ModelName;
            }
            if (Tool != Tools.Grove)
            {
                return false;
            }

            foreach (string GroveModel in ListGroveModels)
            {
                if (Name(GroveModel) == ModelName)
                {
                    return true;
                }
            }
            return false;
        }

        public void Choose(string Row)
        {
            foreach (string Model in ForestScatter.ArrayDetailedTrees)
            {
                if (Row != Name(Model))
                {
                    continue;
                }

                if (Tool == Tools.Generate)
                {
                    Generator.OpenModel(Model);
                }
                else
                {
                    Select(Model);
                }
                return;
            }
        }

        // Plant takes the model. Grove adds it, makes it more common up to three times, then takes it out of the mix.
        public void Select(string Model)
        {
            if (Tool == Tools.Plant)
            {
                SingleModel = Model;
                return;
            }
            if (Tool != Tools.Grove)
            {
                return;
            }

            int Weight;
            if (!DicWeightByModel.TryGetValue(Model, out Weight))
            {
                ListGroveModels.Add(Model);
                DicWeightByModel.Add(Model, 1);
                return;
            }
            if (Weight >= MaximumSpeciesWeight)
            {
                ListGroveModels.Remove(Model);
                DicWeightByModel.Remove(Model);
                return;
            }
            DicWeightByModel[Model] = Weight + 1;
        }

        public void Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.TreeTool:
                    Tool = Enum.GetValues<Tools>()[Button.Value];
                    Cancel();
                    if (Tool == Tools.Generate)
                    {
                        Generator.Open();
                    }
                    break;

                case EditorControls.TreeGeneratorAction:
                    Generator.Activate(Enum.GetValues<TreeGenerator.Actions>()[Button.Value]);
                    break;

                case EditorControls.TreeSettingDown:
                    Generator.ChangeSetting(Button.Value, -1);
                    break;

                case EditorControls.TreeSettingUp:
                    Generator.ChangeSetting(Button.Value, 1);
                    break;

                case EditorControls.TreeGraphNode:
                    Generator.SelectNode(Button.Value);
                    break;

                case EditorControls.TreeLeavesInput:
                    Generator.PickLeavesInput(Button.Value);
                    break;

                case EditorControls.TreeLeavesOutput:
                    Generator.PickLeavesOutput(Button.Value);
                    break;

                case EditorControls.TreeRadius:
                    ChangeRadius(Button.Value);
                    break;

                case EditorControls.TreeSpacing:
                    Spacing = Math.Clamp(Spacing + Button.Value * 8, 16, 256);
                    break;

                case EditorControls.TreeDensity:
                    Density = Math.Clamp(Density + Button.Value * 5, 5, 100);
                    break;

                case EditorControls.TreeSlope:
                    Filters.ChangeMaxSlope(Button.Value);
                    break;

                case EditorControls.TreeElevation:
                    if (Button.Value == 0)
                    {
                        Filters.CycleElevationMode();
                    }
                    else
                    {
                        Filters.Sampling = !Filters.Sampling;
                    }
                    break;

                case EditorControls.TreeKeep:
                    if (Button.Value == 0)
                    {
                        Filters.KeepRoadsClear = !Filters.KeepRoadsClear;
                    }
                    else if (Button.Value == 1)
                    {
                        Filters.KeepDoorsClear = !Filters.KeepDoorsClear;
                    }
                    else
                    {
                        Filters.KeepOutOfLots = !Filters.KeepOutOfLots;
                    }
                    break;

                case EditorControls.TreeZones:
                    Filters.ListZones.Clear();
                    break;
            }
        }

        // One step of 16 per wheel notch or button press.
        public void ChangeRadius(int Step)
        {
            Radius = Math.Clamp(Radius + Math.Sign(Step) * 16, 16, 384);
        }

        // Planting tools aim at the ground under pieces; removing a single tree aims at the tree itself.
        public bool PicksGround()
        {
            return Tool != Tools.Remove;
        }

        public void AimPointer(bool HasHit, ChunkSurfaceHit Hit)
        {
            if (HasHit)
            {
                AimHit(Hit);
            }
            else
            {
                ListPreview.Clear();
            }
        }

        // A left press over the world samples the level, adds or removes an exclusion zone, or starts a stroke. Holding the right
        // button orbits the camera instead. Returns the status line, or nothing.
        public string Press(bool HasHit, ChunkSurfaceHit Hit, MouseState Mouse)
        {
            Dragging = false;
            if (!HasHit || Mouse.RightButton == ButtonState.Pressed)
            {
                return "";
            }
            Vector2 Site = new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z);
            if (Filters.Sampling)
            {
                float Height;
                if (!PathReadout.SampleGround(Site, out Height))
                {
                    return "Sample the level on terrain ground.";
                }
                Filters.SetLevel(Height);
                return "Tree level set to " + Height.ToString("0") + ".";
            }
            if (Tool == Tools.Exclude)
            {
                return Filters.ToggleZone(Site, Radius);
            }
            // The generated tree is saved, not planted: a click asks for another one.
            if (Tool == Tools.Generate)
            {
                if (!Generator.IsReady())
                {
                    return "";
                }
                Generator.Activate(TreeGenerator.Actions.NewSeed);
                return "Seed " + Generator.Graph.Seed + ".";
            }
            Dragging = true;
            return "";
        }

        public void Paint(bool Down, bool HasHit)
        {
            if (Dragging && Down && HasHit)
            {
                Stamp();
            }
        }

        // Applies the stroke as one undo step and says what it did.
        public string FinishStroke(WorldEditHistory History)
        {
            string Result;
            if (ListStroke.Count > 0)
            {
                Result = "";
                TreeStroke Edit = new TreeStroke(ListStroke, Removing);
                if (Edit.Switch())
                {
                    History.Add(Edit);
                    Result = "Planted " + ListStroke.Count + " tree(s).";
                    if (Removing)
                    {
                        Result = "Removed " + ListStroke.Count + " tree(s).";
                    }
                }
            }
            else if (Removing)
            {
                Result = "No trees in reach.";
            }
            else
            {
                Result = "No clear planting sites. Check spacing, filters, water and nearby structures.";
            }

            Cancel();
            return Result;
        }

        // The Generate tool draws every frame, as that is where it builds its tree.
        public bool HasModelsToDraw()
        {
            return Tool == Tools.Generate || (!Removing && (ListPreview.Count > 0 || ListStroke.Count > 0));
        }

        // The brush's reach, the spot a single tree would take, the trees a removal would take, and the exclusion zones.
        public void DrawMarks(CustomSpriteBatch Batch, EditorRing Ring, bool HasHit, Vector3 HitPosition)
        {
            Filters.DrawZones(Batch, Ring);
            if (HasHit && (Tool == Tools.Grove || Tool == Tools.Erase))
            {
                Ring.Draw(Batch, HitPosition, Radius, new Color(125, 250, 186));
            }
            if (HasHit && Tool == Tools.Exclude)
            {
                Ring.Draw(Batch, HitPosition, Radius, Color.OrangeRed);
            }
            if (HasHit && ListPreview.Count == 0 && !Dragging && Tool == Tools.Plant)
            {
                Ring.Draw(Batch, HitPosition, 6f, Color.OrangeRed);
            }
            if (!Removing)
            {
                return;
            }

            foreach (TreePlacement RemovedTree in ListStroke)
            {
                Ring.Draw(Batch, ChunkOrigin.ModelWorld(RemovedTree.Spot.Position, ChunkOrigin.Shift(RemovedTree.Chunk)), 8f, Color.OrangeRed);
            }
            foreach (TreePlacement AimedTree in ListPreview)
            {
                Ring.Draw(Batch, ChunkOrigin.ModelWorld(AimedTree.Spot.Position, ChunkOrigin.Shift(AimedTree.Chunk)), 8f, Color.OrangeRed);
            }
        }

        // The grove's species mix, how many trees the brush would add, what the filters turned away, the densest chunk it reaches,
        // and the triangles the new trees add at the far level.
        public void AddReadout(List<string> ListLines)
        {
            if (Tool == Tools.Exclude)
            {
                ListLines.Add(Filters.ListZones.Count + " exclusion zone(s)");
                ListLines.Add("Click to add, click inside to remove");
                return;
            }
            if (Tool == Tools.Grove)
            {
                ListLines.Add(GetSpeciesMix());
            }
            if (Removing)
            {
                ListLines.Add((ListPreview.Count + ListStroke.Count) + " tree(s) in reach");
                return;
            }

            ListLines.Add("Adds " + (ListPreview.Count + ListStroke.Count) + " tree(s)");
            if (Filters.SlopeRejections + Filters.ElevationRejections + Filters.ClearanceRejections > 0)
            {
                ListLines.Add("Skipped: slope " + Filters.SlopeRejections + ", height " + Filters.ElevationRejections + ", clearance " + Filters.ClearanceRejections);
            }
            AddCostReadout(ListLines);
        }

        string GetSpeciesMix()
        {
            if (ListGroveModels.Count == 0)
            {
                return "Choose species in the list";
            }
            string Mix = "";
            foreach (string GroveModel in ListGroveModels)
            {
                if (Mix.Length > 0)
                {
                    Mix += ", ";
                }
                Mix += Path.GetFileNameWithoutExtension(GroveModel) + " x" + DicWeightByModel[GroveModel];
            }
            return Mix;
        }

        void AddCostReadout(List<string> ListLines)
        {
            Dictionary<MapInfo, int> DicAddedByChunk = new Dictionary<MapInfo, int>();
            List<string> ListWithoutImpostor = new List<string>();
            int FarTriangles = 0;
            bool FarKnown = true;
            AddCost(ListPreview, DicAddedByChunk, ListWithoutImpostor, ref FarTriangles, ref FarKnown);
            AddCost(ListStroke, DicAddedByChunk, ListWithoutImpostor, ref FarTriangles, ref FarKnown);
            if (DicAddedByChunk.Count == 0)
            {
                return;
            }

            int Densest = 0;
            foreach (KeyValuePair<MapInfo, int> AddedEntry in DicAddedByChunk)
            {
                int Trees = AddedEntry.Value;
                foreach (ScatterSpot Existing in AddedEntry.Key.Scatter)
                {
                    if (IsTree(Existing))
                    {
                        Trees++;
                    }
                }
                Densest = Math.Max(Densest, Trees);
            }
            ListLines.Add(DicAddedByChunk.Count + " chunk(s), densest " + Densest + " trees");
            if (FarKnown)
            {
                ListLines.Add("Far level +" + FarTriangles + " triangles");
            }
            if (ListWithoutImpostor.Count > 0)
            {
                ListLines.Add("No far impostor: " + string.Join(", ", ListWithoutImpostor));
            }
        }

        void AddCost(List<TreePlacement> ListPlacements, Dictionary<MapInfo, int> DicAddedByChunk, List<string> ListWithoutImpostor, ref int FarTriangles, ref bool FarKnown)
        {
            foreach (TreePlacement Planned in ListPlacements)
            {
                int Added;
                DicAddedByChunk.TryGetValue(Planned.Chunk, out Added);
                DicAddedByChunk[Planned.Chunk] = Added + 1;
                int Triangles;
                if (DicFarTrianglesByModel.TryGetValue(Planned.Spot.Model, out Triangles))
                {
                    FarTriangles += Triangles;
                }
                else
                {
                    FarKnown = false;
                }
                bool HasImpostor;
                string ModelName = Path.GetFileNameWithoutExtension(Planned.Spot.Model);
                if (DicImpostorByModel.TryGetValue(Planned.Spot.Model, out HasImpostor) && !HasImpostor && !ListWithoutImpostor.Contains(ModelName))
                {
                    ListWithoutImpostor.Add(ModelName);
                }
            }
        }

        static int Cell(float At)
        {
            return Convert.ToInt32(MathF.Floor(At / WorldStream.Slot.ChunkSize));
        }

        // The loaded chunks with ground and scatter within the range of a world site.
        static List<MapInfo> GetNearbyChunks(Vector2 Site, float Range)
        {
            List<MapInfo> ListChunks = new List<MapInfo>();
            for (int Y = Cell(Site.Y - Range); Y <= Cell(Site.Y + Range); Y++)
            {
                for (int X = Cell(Site.X - Range); X <= Cell(Site.X + Range); X++)
                {
                    MapInfo Chunk;
                    if (WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Y), out Chunk) && Chunk.Scatter != null && Chunk.Heights != null)
                    {
                        ListChunks.Add(Chunk);
                    }
                }
            }
            return ListChunks;
        }

        static bool IsTree(ScatterSpot Spot)
        {
            return Array.IndexOf(ForestScatter.ArrayDetailedTrees, Spot.Model) >= 0;
        }

        static Vector2 GetChunkOrigin(MapInfo Chunk)
        {
            return new Vector2(Convert.ToSingle(Chunk.MapMapContainer.OffsetX), Convert.ToSingle(Chunk.MapMapContainer.OffsetY));
        }

        bool IsSpaced(Vector2 Site)
        {
            float Limit = Spacing * Spacing;
            foreach (TreePlacement Planned in ListStroke)
            {
                if (Vector2.DistanceSquared(Site, Planned.World) < Limit)
                {
                    return false;
                }
            }
            foreach (TreePlacement Planned in ListPreview)
            {
                if (Vector2.DistanceSquared(Site, Planned.World) < Limit)
                {
                    return false;
                }
            }
            foreach (MapInfo Chunk in GetNearbyChunks(Site, Spacing))
            {
                Vector2 Local = Site - GetChunkOrigin(Chunk);
                foreach (ScatterSpot Existing in Chunk.Scatter)
                {
                    if (IsTree(Existing) && Vector2.DistanceSquared(Local, new Vector2(Existing.Position.X, Existing.Position.Y)) < Limit)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // The tree's trunk clearance overlaps no structure, loose piece or, widened by the road margin, road piece.
        bool ClearsStructures(MapInfo Chunk, ScatterSpot Spot)
        {
            float Margin = TreeTrunk.WalkingClearance;
            BoxVolume Bounds = new BoxVolume();
            Bounds.Position = Spot.Position;
            Bounds.Width = Margin * 2f;
            Bounds.Length = Margin * 2f;
            TreeTrunk Trunk;
            if (ForestScatter.GetTrunk(Spot, out Trunk))
            {
                BoundingBox Box = Trunk.Bounds();
                Bounds.Position.X = (Box.Min.X + Box.Max.X) * .5f;
                Bounds.Position.Y = (Box.Min.Z + Box.Max.Z) * .5f;
                Bounds.Width += Box.Max.X - Box.Min.X;
                Bounds.Length += Box.Max.Z - Box.Min.Z;
            }
            else
            {
                float Diameter = 2f * ForestScatter.TrunkReach(Spot);
                Bounds.Width += Diameter;
                Bounds.Length += Diameter;
            }
            float RoadMargin = Filters.GetRoadMargin();
            Vector3 At = Bounds.Position;
            float Reach = Math.Max(Bounds.Width, Bounds.Length) * .5f + RoadMargin;
            ListNearStructures.Clear();
            ListNearGroups.Clear();
            StructureWorld.Near(Chunk, At.X - Reach, At.Y - Reach, At.X + Reach, At.Y + Reach, ListNearStructures, ListNearGroups);
            foreach (Structure NearbyStructure in ListNearStructures)
            {
                // The index knows the bounds before the building's interior pieces are streamed.
                if (!NearbyStructure.PiecesLoaded)
                {
                    return false;
                }
            }
            Vector2 Center = new Vector2(At.X, At.Y) + GetChunkOrigin(Chunk);
            // Loose road segments can extend past the edge of their storage chunk.
            foreach (MapInfo Neighbor in GetNearbyChunks(Center, WorldStream.Slot.ChunkSize + Reach))
            {
                if (Neighbor == Chunk)
                {
                    continue;
                }
                BoxVolume NeighborBounds = Bounds;
                NeighborBounds.Position = ChunkOrigin.Rebase(At, Chunk, Neighbor);
                foreach (BuildingItem Piece in Neighbor.LooseBuildings)
                {
                    if (Piece != null && BlocksTree(NeighborBounds, Piece, RoadMargin))
                    {
                        return false;
                    }
                }
                foreach (FurnitureItem Piece in Neighbor.LooseFurniture)
                {
                    if (Piece != null && NeighborBounds.FootprintOverlaps(Piece.Body))
                    {
                        return false;
                    }
                }
            }
            foreach (PieceGroup Group in ListNearGroups)
            {
                BoxVolume Local = Bounds;
                Local.Position -= Group.Shift;
                foreach (BuildingItem Piece in Group.Buildings)
                {
                    if (Piece != null && BlocksTree(Local, Piece, RoadMargin))
                    {
                        return false;
                    }
                }
                foreach (FurnitureItem Piece in Group.Furniture)
                {
                    if (Piece != null && Local.FootprintOverlaps(Piece.Body))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // A road piece blocks a wider clearance than other buildings when Keep roads clear is on.
        bool BlocksTree(BoxVolume Clearance, BuildingItem Piece, float RoadMargin)
        {
            if (RoadMargin > 0f && RoadTile.IsTile(Piece))
            {
                Clearance.Width += RoadMargin * 2f;
                Clearance.Length += RoadMargin * 2f;
                if (Clearance.FootprintOverlaps(Piece.Body))
                {
                    Filters.CountClearanceRejection();
                    return true;
                }
                return false;
            }
            return Clearance.FootprintOverlaps(Piece.Body);
        }

        // The species a grove plants at a grid cell, picked by weight from the cell's hash.
        string GetGroveModel(int Seed, int X, int Y)
        {
            int Total = 0;
            foreach (string GroveModel in ListGroveModels)
            {
                Total += DicWeightByModel[GroveModel];
            }
            float Pick = ForestScatter.Hash(Seed, X, Y) * Total;
            foreach (string GroveModel in ListGroveModels)
            {
                Pick -= DicWeightByModel[GroveModel];
                if (Pick < 0f)
                {
                    return GroveModel;
                }
            }
            return ListGroveModels[ListGroveModels.Count - 1];
        }

        void Plant(Vector2 Site, int X, int Y, int Seed)
        {
            if (Tool == Tools.Plant && SingleModel == null)
            {
                return;
            }
            if (Tool == Tools.Grove && ListGroveModels.Count == 0)
            {
                return;
            }
            if (Tool == Tools.Generate && Generator.PreviewModel == null)
            {
                return;
            }
            MapInfo Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Cell(Site.X), Cell(Site.Y)), out Chunk) || Chunk.Heights == null || Chunk.Scatter == null || !IsSpaced(Site))
            {
                return;
            }
            Vector2 Local = Site - GetChunkOrigin(Chunk);
            float Z;
            float SlopeX;
            float SlopeY;
            if (!Chunk.Heights.Sample(Local.X, Local.Y, out Z, out SlopeX, out SlopeY) || Z <= Ocean.Level || ForestScatter.OnWater(Chunk, Local.X, Local.Y))
            {
                return;
            }
            if (!Filters.AllowsGround(Z, PathReadout.GetDegrees(MathF.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY), 1f)) || !Filters.AllowsSite(Site))
            {
                return;
            }

            string Model = SingleModel;
            if (Tool == Tools.Grove)
            {
                Model = GetGroveModel(Seed, X, Y);
            }
            else if (Tool == Tools.Generate)
            {
                Model = Generator.PreviewModel;
            }
            ScatterSpot Spot = new ScatterSpot();
            Spot.Model = Model;
            Spot.Meters = 6f;
            Spot.Height = ForestScatter.GetModelHeight(Model) * PracticeMath.UnitsPerMeter * (0.85f + 0.3f * ForestScatter.Hash(Seed ^ 241, X, Y));
            Spot.Position = new Vector3(Local, Z);
            if (ClearsStructures(Chunk, Spot))
            {
                ListPreview.Add(new TreePlacement(Chunk, Spot));
            }
        }

        public void AimHit(ChunkSurfaceHit Hit)
        {
            if (Tool == Tools.Remove && Hit.Solid)
            {
                ListPreview.Clear();
                if (Hit.ScatterIndex.HasValue && (!Dragging || ListStroke.Count == 0))
                {
                    ScatterSpot Selected = Hit.Chunk.Scatter[Hit.ScatterIndex.Value];
                    if (IsTree(Selected))
                    {
                        ListPreview.Add(new TreePlacement(Hit.Chunk, Selected));
                    }
                }
                return;
            }
            Aim(new Vector2(Hit.WorldPosition.X, Hit.WorldPosition.Z));
        }

        bool IsInStroke(MapInfo Chunk, Vector2 Local)
        {
            foreach (TreePlacement Planned in ListStroke)
            {
                if (Planned.Chunk == Chunk && Planned.Local == Local)
                {
                    return true;
                }
            }
            return false;
        }

        public void Aim(Vector2 Site)
        {
            ListPreview.Clear();
            Filters.ResetCounts();
            if (WorldStream.Slot == null || Tool == Tools.Exclude || (Dragging && ListStroke.Count > 0 && (Tool == Tools.Plant || Tool == Tools.Remove)))
            {
                return;
            }
            int Seed = WorldStream.Slot.Seed;
            if (Removing)
            {
                AimRemoval(Site);
            }
            else if (Tool == Tools.Plant || Tool == Tools.Generate)
            {
                Plant(Site, Convert.ToInt32(Site.X), Convert.ToInt32(Site.Y), Seed);
            }
            else
            {
                float Step = Spacing * 1.3f;
                int MinY = Convert.ToInt32(MathF.Floor((Site.Y - Radius) / Step));
                int MaxY = Convert.ToInt32(MathF.Ceiling((Site.Y + Radius) / Step));
                int MinX = Convert.ToInt32(MathF.Floor((Site.X - Radius) / Step));
                int MaxX = Convert.ToInt32(MathF.Ceiling((Site.X + Radius) / Step));
                for (int Y = MinY; Y <= MaxY; Y++)
                {
                    for (int X = MinX; X <= MaxX; X++)
                    {
                        if (Density < 100 && ForestScatter.Hash(Seed ^ 31, X, Y) * 100f >= Density)
                        {
                            continue;
                        }
                        Vector2 Point = new Vector2(X + .2f + .6f * ForestScatter.Hash(Seed ^ 73, X, Y), Y + .2f + .6f * ForestScatter.Hash(Seed ^ 97, X, Y)) * Step;
                        if (Vector2.DistanceSquared(Site, Point) <= Radius * Radius)
                        {
                            Plant(Point, X, Y, Seed);
                        }
                    }
                }
            }
        }

        // Remove takes the nearest tree within reach; Erase takes every tree within the brush.
        void AimRemoval(Vector2 Site)
        {
            float Reach = 32f;
            if (Tool == Tools.Erase)
            {
                Reach = Radius;
            }
            float Limit = Reach * Reach;
            foreach (MapInfo Chunk in GetNearbyChunks(Site, Reach))
            {
                foreach (ScatterSpot Spot in Chunk.Scatter)
                {
                    if (!IsTree(Spot))
                    {
                        continue;
                    }
                    TreePlacement Found = new TreePlacement(Chunk, Spot);
                    float Distance = Vector2.DistanceSquared(Found.World, Site);
                    if (Distance > Limit || IsInStroke(Chunk, Found.Local))
                    {
                        continue;
                    }
                    if (Tool == Tools.Remove)
                    {
                        Limit = Distance;
                        ListPreview.Clear();
                    }
                    ListPreview.Add(Found);
                }
            }
        }

        public void Stamp()
        {
            ListStroke.AddRange(ListPreview);
            ListPreview.Clear();
        }

        public void Cancel()
        {
            Dragging = false;
            ListStroke.Clear();
            ListPreview.Clear();
        }

        public void DrawModels(GraphicsDevice Device, Matrix View, Matrix Lens)
        {
            if (Tool == Tools.Generate)
            {
                Generator.UpdatePreview(Device);
            }
            Dictionary<string, List<Matrix>> DicWorldsByModel = new Dictionary<string, List<Matrix>>();
            AddModels(ListStroke, DicWorldsByModel);
            AddModels(ListPreview, DicWorldsByModel);
            foreach (KeyValuePair<string, List<Matrix>> ModelEntry in DicWorldsByModel)
            {
                LifeSimForestModel Model = ForestScatter.TreeModel(Device, ModelEntry.Key);
                if (Model == null)
                {
                    continue;
                }
                DicFarTrianglesByModel[ModelEntry.Key] = Model.GetFarTriangleCount();
                DicImpostorByModel[ModelEntry.Key] = Model.Impostor != null && Model.Impostor.Ready;
                Matrix[] ArrayWorlds = ModelEntry.Value.ToArray();
                Model.DrawMany(View, Lens, ArrayWorlds, ArrayWorlds.Length, false);
                Model.DrawMany(View, Lens, ArrayWorlds, ArrayWorlds.Length, true);
            }
        }

        static void AddModels(List<TreePlacement> ListPlacements, Dictionary<string, List<Matrix>> DicWorldsByModel)
        {
            foreach (TreePlacement Tree in ListPlacements)
            {
                Matrix World;
                if (!ForestScatter.GlbWorld(Tree.Spot, ChunkOrigin.Near(Tree.Chunk), out World))
                {
                    continue;
                }
                List<Matrix> ListWorlds;
                if (!DicWorldsByModel.TryGetValue(Tree.Spot.Model, out ListWorlds))
                {
                    ListWorlds = new List<Matrix>();
                    DicWorldsByModel.Add(Tree.Spot.Model, ListWorlds);
                }
                ListWorlds.Add(World);
            }
        }
    }
}
