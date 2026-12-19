using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The editor's cost overlay: what the last frame drew by category and by group, which representation each building or foliage set
    // drew as, and what the stream keeps loaded. Editor previews and buildings only the editor keeps open are counted apart from the
    // saved world, so the numbers say what the game will pay.
    sealed class PerformanceOverlay
    {
        public enum Tabs { Frame, Groups, Streaming }

        // Frames between two snapshots, so the numbers stay readable.
        const int RefreshFrames = 15;
        // How many of the costliest groups get a label in the view.
        const int LabelledGroups = 12;
        // How many chunks around the focus get an outline in the Streaming tab, and how many segments make each side.
        const int OutlineChunkReach = 4;
        const int OutlineSteps = 8;
        const float OutlineInset = 8f;
        const float OutlineLift = 16f;
        const float SelectedRingRadius = 4f * PracticeMath.UnitsPerMeter;

        public bool Open;
        public Tabs Tab;
        public int FirstGroup;
        // The groups of the latest snapshot, costliest first.
        public readonly List<RenderCostGroup> ListSortedGroups;
        // The groups of the latest snapshot gathered by how they drew.
        public readonly List<RenderCostTally> ListTallies;
        // The text of the Frame and Streaming tabs.
        public readonly List<string> ListLines;
        readonly long[] ArrayCategoryDraws;
        readonly long[] ArrayCategoryTriangles;
        RenderCostGroup SelectedGroup;
        Vector3 Focus;
        int FramesToRefresh;
        bool WasShowingPassTimings;
        long FrameDraws;
        long FrameTriangles;
        long KeptTriangles;
        long KeptDraws;
        int KeptGroupCount;
        bool HasUncountedTriangles;
        int ChunkCount;
        int BodyChunkCount;
        int HeaderChunkCount;
        int KeptChunkCount;
        int EditedChunkCount;
        int StructureCount;
        int LoadedStructureCount;
        int ReadingStructureCount;
        int KeptStructureCount;
        int UnsavedStructureCount;
        int PendingReadCount;

        public PerformanceOverlay()
        {
            ListSortedGroups = new List<RenderCostGroup>();
            ListTallies = new List<RenderCostTally>();
            ListLines = new List<string>();
            ArrayCategoryDraws = new long[RenderCostFrame.CategoryCount];
            ArrayCategoryTriangles = new long[RenderCostFrame.CategoryCount];
        }

        // Starts counting, and shows the pass timings with the counts. The timings overlay is put back as it was on Hide.
        public void Show(NavMapGameManager MapManager, RenderCostFrame Costs)
        {
            if (Open)
            {
                return;
            }
            Open = true;
            WasShowingPassTimings = MapManager.ShowPassTimings;
            MapManager.ShowPassTimings = true;
            Costs.Enabled = true;
            FramesToRefresh = 0;
        }

        public void Hide(NavMapGameManager MapManager, RenderCostFrame Costs)
        {
            if (!Open)
            {
                return;
            }
            Open = false;
            MapManager.ShowPassTimings = WasShowingPassTimings;
            Costs.Enabled = false;
            SelectedGroup = null;
        }

        public void ChangeTab(Tabs Tab)
        {
            this.Tab = Tab;
            FirstGroup = 0;
            BuildLines();
        }

        public void Scroll(int Rows)
        {
            FirstGroup = Math.Max(0, FirstGroup + Rows);
        }

        // Selects a group of the snapshot and returns where it drew, in absolute render space.
        public Vector3 SelectGroup(int GroupIndex)
        {
            SelectedGroup = ListSortedGroups[GroupIndex];
            return GetRenderPoint(SelectedGroup);
        }

        public bool IsSelected(int GroupIndex)
        {
            return ListSortedGroups[GroupIndex] == SelectedGroup;
        }

        // Takes a new snapshot every few frames. Focus is the editor's focus in absolute render space.
        public void Refresh(RenderCostFrame Costs, Vector3 Focus)
        {
            this.Focus = Focus;
            if (FramesToRefresh > 0)
            {
                FramesToRefresh--;
                return;
            }

            FramesToRefresh = RefreshFrames;
            FrameDraws = Costs.ShownFrameDraws;
            FrameTriangles = Costs.ShownFrameTriangles;
            foreach (RenderCostFrame.Categories ShownCategory in Enum.GetValues<RenderCostFrame.Categories>())
            {
                int CategoryIndex = Convert.ToInt32(ShownCategory);
                ArrayCategoryDraws[CategoryIndex] = Costs.GetDraws(ShownCategory);
                ArrayCategoryTriangles[CategoryIndex] = Costs.GetTriangles(ShownCategory);
            }
            SortGroups(Costs.ListShownGroups);
            TallyGroups();
            CountStream();
            BuildLines();
        }

        // Copies the groups costliest first, by triangles and then by draws.
        void SortGroups(List<RenderCostGroup> ListShownGroups)
        {
            ListSortedGroups.Clear();
            foreach (RenderCostGroup ShownGroup in ListShownGroups)
            {
                int Position = ListSortedGroups.Count;
                while (Position > 0 && IsCostlier(ShownGroup, ListSortedGroups[Position - 1]))
                {
                    Position--;
                }
                ListSortedGroups.Insert(Position, ShownGroup);
            }
        }

        static bool IsCostlier(RenderCostGroup Group, RenderCostGroup Other)
        {
            if (Group.Triangles != Other.Triangles)
            {
                return Group.Triangles > Other.Triangles;
            }
            return Group.Draws > Other.Draws;
        }

        void TallyGroups()
        {
            ListTallies.Clear();
            KeptTriangles = 0;
            KeptDraws = 0;
            KeptGroupCount = 0;
            HasUncountedTriangles = false;
            foreach (RenderCostGroup SortedGroup in ListSortedGroups)
            {
                if (SortedGroup.HasUncountedTriangles)
                {
                    HasUncountedTriangles = true;
                }
                if (IsKeptByEditor(SortedGroup))
                {
                    KeptTriangles += SortedGroup.Triangles;
                    KeptDraws += SortedGroup.Draws;
                    KeptGroupCount++;
                }
                RenderCostTally GroupTally = null;
                foreach (RenderCostTally ExistingTally in ListTallies)
                {
                    if (ExistingTally.Representation == SortedGroup.Representation)
                    {
                        GroupTally = ExistingTally;
                        break;
                    }
                }
                if (GroupTally == null)
                {
                    GroupTally = new RenderCostTally(SortedGroup.Representation);
                    ListTallies.Add(GroupTally);
                }
                GroupTally.Add(SortedGroup);
            }
        }

        // A building the editor keeps open beyond the reach where the game releases its pieces: the game would draw it as a proxy.
        bool IsKeptByEditor(RenderCostGroup Group)
        {
            if (Group.House == null || Group.House.EditorViewCount == 0)
            {
                return false;
            }
            float DeltaX = Group.WorldPoint.X - Focus.X;
            float DeltaY = Group.WorldPoint.Y - Focus.Z;
            return DeltaX * DeltaX + DeltaY * DeltaY >= WorldStream.BuildingReleaseReach * WorldStream.BuildingReleaseReach;
        }

        void CountStream()
        {
            ChunkCount = 0;
            BodyChunkCount = 0;
            HeaderChunkCount = 0;
            KeptChunkCount = 0;
            foreach (MapInfo KnownChunk in WorldStream.ByCoord.Values)
            {
                ChunkCount++;
                if (KnownChunk.BodyReady)
                {
                    BodyChunkCount++;
                }
                else if (KnownChunk.HeaderReady)
                {
                    HeaderChunkCount++;
                }
                if (KnownChunk.EditorPropViews > 0)
                {
                    KeptChunkCount++;
                }
            }
            EditedChunkCount = WorldStream.Slot.SetEditedChunk.Count;
            StructureCount = 0;
            LoadedStructureCount = 0;
            ReadingStructureCount = 0;
            KeptStructureCount = 0;
            UnsavedStructureCount = 0;
            foreach (Structure KnownStructure in WorldStream.Structures.Structures)
            {
                StructureCount++;
                if (KnownStructure.PiecesLoaded)
                {
                    LoadedStructureCount++;
                }
                if (KnownStructure.PieceRead != null && !KnownStructure.PieceRead.IsCompleted)
                {
                    ReadingStructureCount++;
                }
                if (KnownStructure.EditorViewCount > 0)
                {
                    KeptStructureCount++;
                }
                if (KnownStructure.Revision != KnownStructure.SavedRevision)
                {
                    UnsavedStructureCount++;
                }
            }
            PendingReadCount = WorldStream.CountPendingReads();
        }

        void BuildLines()
        {
            ListLines.Clear();
            if (Tab == Tabs.Frame)
            {
                BuildFrameLines();
            }
            else if (Tab == Tabs.Streaming)
            {
                BuildStreamingLines();
            }
        }

        void BuildFrameLines()
        {
            int PreviewIndex = Convert.ToInt32(RenderCostFrame.Categories.EditorPreview);
            long PreviewDraws = ArrayCategoryDraws[PreviewIndex];
            long PreviewTriangles = ArrayCategoryTriangles[PreviewIndex];
            ListLines.Add("Frame  " + FormatCount(FrameDraws) + " draws  " + FormatCount(FrameTriangles) + " tris");
            ListLines.Add("Saved world  " + FormatCount(FrameDraws - PreviewDraws - KeptDraws) + " draws  " + FormatCount(FrameTriangles - PreviewTriangles - KeptTriangles) + " tris");
            ListLines.Add("Editor previews  " + FormatCount(PreviewDraws) + " draws  " + FormatCount(PreviewTriangles) + " tris");
            ListLines.Add("Kept open by editor  " + KeptGroupCount + " groups  " + FormatCount(KeptTriangles) + " tris");
            if (HasUncountedTriangles)
            {
                ListLines.Add("+ GPU-culled draws hide their triangles");
            }
            ListLines.Add(string.Empty);
            ListLines.Add("Category  draws / tris");
            foreach (RenderCostFrame.Categories ShownCategory in Enum.GetValues<RenderCostFrame.Categories>())
            {
                int CategoryIndex = Convert.ToInt32(ShownCategory);
                if (ArrayCategoryDraws[CategoryIndex] == 0 && ArrayCategoryTriangles[CategoryIndex] == 0)
                {
                    continue;
                }
                string CategoryName = ShownCategory.ToString();
                if (ShownCategory == RenderCostFrame.Categories.EditorPreview)
                {
                    CategoryName = "Editor previews";
                }
                ListLines.Add(CategoryName + "  " + FormatCount(ArrayCategoryDraws[CategoryIndex]) + " / " + FormatCount(ArrayCategoryTriangles[CategoryIndex]));
            }
            ListLines.Add("Interface panels are not counted.");
        }

        void BuildStreamingLines()
        {
            ListLines.Add("Chunks  " + ChunkCount + " known, " + BodyChunkCount + " loaded, " + HeaderChunkCount + " header only");
            ListLines.Add("Buildings  " + LoadedStructureCount + " of " + StructureCount + " with pieces, " + ReadingStructureCount + " reading");
            ListLines.Add("Chunk reads pending  " + PendingReadCount);
            ListLines.Add("Kept by editor  " + KeptChunkCount + " chunks, " + KeptStructureCount + " buildings");
            ListLines.Add("Unsaved  " + EditedChunkCount + " chunks, " + UnsavedStructureCount + " buildings");
            ListLines.Add(string.Empty);
            ListLines.Add("Drew as  groups / draws / tris");
            foreach (RenderCostTally ShownTally in ListTallies)
            {
                ListLines.Add(ShownTally.Representation + "  " + ShownTally.Groups + " / " + FormatCount(ShownTally.Draws) + " / " + FormatCount(ShownTally.Triangles));
            }
            ListLines.Add(string.Empty);
            ListLines.Add("Outlines: green loaded, orange header, magenta kept");
        }

        public string GetGroupLabel(int GroupIndex)
        {
            RenderCostGroup ShownGroup = ListSortedGroups[GroupIndex];
            string GroupLabel = FormatCount(ShownGroup.Triangles);
            if (ShownGroup.HasUncountedTriangles)
            {
                GroupLabel += "+";
            }
            GroupLabel += "  " + ShownGroup.Label + " - " + ShownGroup.Representation;
            if (ShownGroup.Detail.Length > 0)
            {
                GroupLabel += " (" + ShownGroup.Detail + ")";
            }
            if (IsKeptByEditor(ShownGroup))
            {
                GroupLabel = "[editor] " + GroupLabel;
            }
            return GroupLabel;
        }

        public static string FormatCount(long Count)
        {
            if (Count >= 1000000)
            {
                return (Count / 1000000.0).ToString("0.0") + "M";
            }
            if (Count >= 1000)
            {
                return (Count / 1000.0).ToString("0.0") + "k";
            }
            return Count.ToString();
        }

        // Labels the costliest groups where they drew, coloured by representation, and rings the selected one. The Streaming tab also
        // outlines the chunks around the focus by load state.
        public void Draw(CustomSpriteBatch Batch, EditorRing Ring)
        {
            if (Tab == Tabs.Streaming)
            {
                DrawChunkOutlines(Batch, Ring);
            }
            for (int G = 0; G < ListSortedGroups.Count && G < LabelledGroups; G++)
            {
                RenderCostGroup ShownGroup = ListSortedGroups[G];
                Ring.DrawLabel(Batch, GetRenderPoint(ShownGroup), ShownGroup.Representation + "  " + FormatCount(ShownGroup.Triangles), GetInk(ShownGroup));
            }
            if (SelectedGroup != null)
            {
                Vector3 SelectedPoint = GetRenderPoint(SelectedGroup);
                Ring.Draw(Batch, SelectedPoint, SelectedRingRadius, Color.Yellow);
                Ring.DrawLabel(Batch, SelectedPoint, SelectedGroup.Label, Color.Yellow);
            }
        }

        Color GetInk(RenderCostGroup Group)
        {
            if (IsKeptByEditor(Group))
            {
                return Color.Magenta;
            }
            switch (Group.Category)
            {
                case RenderCostFrame.Categories.Horizon:
                    return Color.DarkGray;

                case RenderCostFrame.Categories.Trees:
                case RenderCostFrame.Categories.Canopy:
                case RenderCostFrame.Categories.Grass:
                    return Color.LightGreen;

                case RenderCostFrame.Categories.People:
                    return Color.Pink;

                case RenderCostFrame.Categories.Landmarks:
                    return Color.LightBlue;

                case RenderCostFrame.Categories.EditorPreview:
                    return Color.Violet;
            }

            if (Group.Representation == "Proxy")
            {
                return Color.Orange;
            }
            if (Group.Representation == "Horizon mass")
            {
                return Color.DarkGray;
            }
            return Color.White;
        }

        void DrawChunkOutlines(CustomSpriteBatch Batch, EditorRing Ring)
        {
            float Size = WorldStream.Slot.ChunkSize;
            int CenterX = Convert.ToInt32(MathF.Floor(Focus.X / Size));
            int CenterZ = Convert.ToInt32(MathF.Floor(Focus.Z / Size));
            for (int X = CenterX - OutlineChunkReach; X <= CenterX + OutlineChunkReach; X++)
            {
                for (int Z = CenterZ - OutlineChunkReach; Z <= CenterZ + OutlineChunkReach; Z++)
                {
                    MapInfo OutlinedChunk;
                    if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Z), out OutlinedChunk))
                    {
                        continue;
                    }
                    Color Tint = Color.DimGray;
                    if (OutlinedChunk.EditorPropViews > 0)
                    {
                        Tint = Color.Magenta;
                    }
                    else if (OutlinedChunk.BodyReady)
                    {
                        Tint = Color.LimeGreen;
                    }
                    else if (OutlinedChunk.HeaderReady)
                    {
                        Tint = Color.Orange;
                    }
                    float MinX = X * Size + OutlineInset;
                    float MinZ = Z * Size + OutlineInset;
                    float MaxX = (X + 1) * Size - OutlineInset;
                    float MaxZ = (Z + 1) * Size - OutlineInset;
                    DrawOutlineSide(Batch, Ring, OutlinedChunk, MinX, MinZ, MaxX, MinZ, Tint);
                    DrawOutlineSide(Batch, Ring, OutlinedChunk, MaxX, MinZ, MaxX, MaxZ, Tint);
                    DrawOutlineSide(Batch, Ring, OutlinedChunk, MaxX, MaxZ, MinX, MaxZ, Tint);
                    DrawOutlineSide(Batch, Ring, OutlinedChunk, MinX, MaxZ, MinX, MinZ, Tint);
                }
            }
        }

        // One side of a chunk outline, following the ground so it stays visible over hills.
        static void DrawOutlineSide(CustomSpriteBatch Batch, EditorRing Ring, MapInfo Chunk, float FromX, float FromZ, float ToX, float ToZ, Color Tint)
        {
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            Vector3 Last = GetOutlinePoint(Chunk, Corner, FromX, FromZ);
            for (int S = 1; S <= OutlineSteps; S++)
            {
                float Along = Convert.ToSingle(S) / OutlineSteps;
                Vector3 Next = GetOutlinePoint(Chunk, Corner, MathHelper.Lerp(FromX, ToX, Along), MathHelper.Lerp(FromZ, ToZ, Along));
                Ring.DrawSegment(Batch, Last, Next, Tint);
                Last = Next;
            }
        }

        static Vector3 GetOutlinePoint(MapInfo Chunk, Vector3 Corner, float WorldX, float WorldZ)
        {
            return new Vector3(WorldX, HeightField.View(Chunk, WorldX - Corner.X, WorldZ - Corner.Z, 0) + OutlineLift, WorldZ);
        }

        // World X and Y on the ground with the height in Z, turned into absolute render space.
        static Vector3 GetRenderPoint(RenderCostGroup Group)
        {
            return new Vector3(Group.WorldPoint.X, Group.WorldPoint.Z, Group.WorldPoint.Y);
        }
    }
}
