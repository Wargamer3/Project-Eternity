using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CatalogChange
    {
        internal PlacedPiece Live, Before, After;
        internal Guid OldKey, NewKey;
        internal bool Conflict, UseSource, HadPiece;
        internal string Name;

        internal bool WillExist()
        {
            return After != null && (!Conflict || UseSource) || Conflict && !UseSource && HadPiece;
        }
    }

    internal sealed class CatalogUpdate : WorldEdit
    {
        internal readonly CatalogPlacement Placement;
        internal readonly BuildResult Template;
        internal readonly List<CatalogChange> Changes;
        internal readonly bool Adopting;
        internal int Extra;
        MapInfo.PieceSelection Home;
        readonly BuildResult Previous;
        internal bool Detaching;
        bool Applied;
        // The variant the placement switches to when the update is applied, or null to keep its source.
        internal readonly string NewSource;
        readonly string PreviousSource;

        internal CatalogUpdate(CatalogPlacement Placement, BuildResult Template, MapInfo.PieceSelection Home, bool Adopting)
            : this(Placement, Template, Home, Adopting, null)
        {
        }

        internal CatalogUpdate(CatalogPlacement Placement, BuildResult Template, MapInfo.PieceSelection Home, bool Adopting, string NewSource)
            : base(GetLabel(Placement, NewSource))
        {
            this.Placement = Placement;
            this.Template = Template;
            this.Home = Home;
            this.Adopting = Adopting;
            this.NewSource = NewSource;
            PreviousSource = Placement.Source;
            Previous = Placement.Baseline;
            Changes = new List<CatalogChange>();
        }

        static string GetLabel(CatalogPlacement Placement, string NewSource)
        {
            if (NewSource == null)
            {
                return "Catalog link / " + Placement.Source;
            }
            return "Catalog variant / " + NewSource;
        }

        internal void Compare(List<PlacedPiece> Members)
        {
            List<PlacedPiece> Parts = CatalogLayout.Pieces(Template.AddBuilding, Template.AddFurniture);
            Dictionary<Guid, PlacedPiece> DicOld = new Dictionary<Guid, PlacedPiece>();
            if (!Adopting)
            {
                foreach (PlacedPiece Old in CatalogLayout.Pieces(Previous.AddBuilding, Previous.AddFurniture))
                {
                    DicOld.Add(Old.CatalogMemberId, Old);
                }
            }
            Dictionary<Guid, PlacedPiece> DicLive = new Dictionary<Guid, PlacedPiece>();
            List<PlacedPiece> Unbound = new List<PlacedPiece>();
            foreach (PlacedPiece Live in Members)
            {
                if (Live.CatalogMemberId == Guid.Empty)
                {
                    Unbound.Add(Live);
                }
                else
                {
                    DicLive.Add(Live.CatalogMemberId, Live);
                }
            }
            Dictionary<Guid, PlacedPiece> DicAdopt = new Dictionary<Guid, PlacedPiece>();
            if (Adopting)
            {
                // Bind exact positions first so a moved chair cannot take another chair's identity.
                foreach (PlacedPiece Part in Parts)
                {
                    PlacedPiece Expected = Placement.InWorld(Part);
                    for (int P = 0; P < Unbound.Count; P++)
                    {
                        if (CatalogLayout.SameRole(Unbound[P], Part) && CatalogLayout.SamePose(Unbound[P], Expected))
                        {
                            DicAdopt.Add(Part.CatalogMemberId, Unbound[P]);
                            Unbound.RemoveAt(P);
                            break;
                        }
                    }
                }
                foreach (PlacedPiece Part in Parts)
                {
                    if (DicAdopt.ContainsKey(Part.CatalogMemberId))
                    {
                        continue;
                    }
                    PlacedPiece Only = null;
                    foreach (PlacedPiece Live in Unbound)
                    {
                        if (CatalogLayout.SameRole(Live, Part))
                        {
                            if (Only != null)
                            {
                                Only = null;
                                break;
                            }
                            Only = Live;
                        }
                    }
                    if (Only != null && !Parts.Exists(Other => Other != Part && !DicAdopt.ContainsKey(Other.CatalogMemberId) && CatalogLayout.SameRole(Other, Part)))
                    {
                        DicAdopt.Add(Part.CatalogMemberId, Only);
                        Unbound.Remove(Only);
                    }
                }
                Extra = Unbound.Count;
            }
            foreach (PlacedPiece Part in Parts)
            {
                Guid Key = Placement.InstanceKey(Part.CatalogMemberId);
                DicLive.TryGetValue(Key, out PlacedPiece Live);
                if (Adopting)
                {
                    DicAdopt.TryGetValue(Part.CatalogMemberId, out Live);
                }
                DicOld.Remove(Part.CatalogMemberId, out PlacedPiece Old);
                PlacedPiece Expected = Placement.InWorld(Part);
                bool Custom = false;
                if (Old != null)
                {
                    Custom = Live == null || !CatalogLayout.Same(Live, Placement.InWorld(Old));
                }
                else if (Adopting && Live != null)
                {
                    Custom = !CatalogLayout.Same(Live, Expected);
                }
                bool AlreadyCurrent = Live != null && CatalogLayout.Same(Live, Expected);
                if (!Adopting && AlreadyCurrent)
                {
                    continue;
                }
                string Name = "Update ";
                if (Live == null)
                {
                    Name = "Add ";
                }
                if (Custom)
                {
                    Name = "Local edit / ";
                    if (Live == null)
                    {
                        Name = "Locally deleted / ";
                    }
                }
                if (Adopting && Live == null && Unbound.Exists(Other => CatalogLayout.SameRole(Other, Part)))
                {
                    Custom = true;
                    Name = "Unmatched source / ";
                }
                if (Adopting && AlreadyCurrent)
                {
                    Name = "Link ";
                }
                // An overridden piece keeps its local shape unless the review chooses the source for this update.
                if (Placement.ListOverriddenMember.Contains(Part.CatalogMemberId))
                {
                    Custom = true;
                    Name = "Override / ";
                }
                AddChange(Live, Expected, Key, Custom, Name + CatalogLayout.Label(Part));
            }
            foreach (PlacedPiece Old in DicOld.Values)
            {
                if (DicLive.TryGetValue(Placement.InstanceKey(Old.CatalogMemberId), out PlacedPiece Live))
                {
                    bool Custom = !CatalogLayout.Same(Live, Placement.InWorld(Old)) || Placement.ListOverriddenMember.Contains(Old.CatalogMemberId);
                    AddChange(Live, null, Guid.Empty, Custom, "Remove / " + CatalogLayout.Label(Live));
                }
            }
            // Old houses have no record of which unmatched pieces came from the template.
            if (Adopting)
            {
                foreach (PlacedPiece Live in Unbound)
                {
                    AddChange(Live, null, Guid.Empty, true, "Unmatched / " + CatalogLayout.Label(Live));
                }
            }
        }

        void AddChange(PlacedPiece Live, PlacedPiece After, Guid Key, bool Conflict, string Name)
        {
            CatalogChange Change = new CatalogChange { Live = Live, After = After, NewKey = Key, Conflict = Conflict, Name = Name, HadPiece = Live != null };
            if (Live != null)
            {
                Change.Before = CatalogLayout.Clone(Live);
                Change.OldKey = Live.CatalogMemberId;
            }
            else if (After != null)
            {
                Change.Live = CatalogLayout.Clone(After);
            }
            Changes.Add(Change);
        }

        internal void Unlink()
        {
            Detaching = true;
            HashSet<Guid> Keys = new HashSet<Guid>();
            foreach (PlacedPiece Part in CatalogLayout.Pieces(Previous.AddBuilding, Previous.AddFurniture))
            {
                Keys.Add(Placement.InstanceKey(Part.CatalogMemberId));
            }
            foreach (PlacedPiece Live in CatalogLayout.Pieces(Home.Buildings, Home.Furniture))
            {
                if (Keys.Contains(Live.CatalogMemberId))
                {
                    AddChange(Live, CatalogLayout.Clone(Live), Guid.Empty, false, "Unlink " + CatalogLayout.Label(Live));
                }
            }
        }

        bool Present(PlacedPiece Piece)
        {
            if (Piece is BuildingItem Building)
            {
                return Home.Buildings.Contains(Building);
            }
            return Home.Furniture.Contains((FurnitureItem)Piece);
        }

        internal bool ReadyForBatch()
        {
            BuildResult Expected = Previous;
            if (Applied)
            {
                Expected = Template;
            }
            if (!WorldStream.Slot.CatalogPlacements.Contains(Placement) || Placement.Baseline != Expected)
            {
                return false;
            }
            MapInfo.PieceSelection LoadedHome = Placement.Container();
            if (LoadedHome == null)
            {
                return false;
            }
            Home = LoadedHome;
            List<PlacedPiece> Members = CatalogLayout.Pieces(Home.Buildings, Home.Furniture);
            foreach (CatalogChange Change in Changes)
            {
                bool Exists = Change.HadPiece;
                Guid Key = Change.OldKey;
                PlacedPiece Shape = Change.Before;
                if (Applied)
                {
                    Exists = Change.WillExist();
                    Key = Change.NewKey;
                    if (!Change.Conflict || Change.UseSource)
                    {
                        Shape = Change.After;
                    }
                }
                if (!Present(Change.Live))
                {
                    PlacedPiece Found = null;
                    foreach (PlacedPiece Member in Members)
                    {
                        if (Member.CatalogMemberId != Key || Key == Guid.Empty && (!Exists || !CatalogLayout.Same(Member, Shape)))
                        {
                            continue;
                        }
                        if (Found != null || !Exists)
                        {
                            return false;
                        }
                        Found = Member;
                    }
                    if (Exists && Found == null)
                    {
                        return false;
                    }
                    if (Found != null)
                    {
                        Change.Live = Found;
                    }
                }
            }
            return CanSwitch();
        }

        bool CanSwitch()
        {
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Home.Chunk.ChunkX, Home.Chunk.ChunkZ), out MapInfo Loaded) || Loaded != Home.Chunk ||
                Home.Structure != null && (!Home.Structure.Alive || !Home.Structure.PiecesLoaded))
            {
                return false;
            }
            if ((Adopting && WorldStream.Slot.CatalogPlacements.Contains(Placement) != Applied) ||
                (Detaching && WorldStream.Slot.CatalogPlacements.Contains(Placement) == Applied))
            {
                return false;
            }
            int Remaining = Home.Furniture.Count + Home.Buildings.Count;
            foreach (CatalogChange Change in Changes)
            {
                bool Was = Change.HadPiece;
                bool Next = Change.WillExist();
                PlacedPiece Expected = Change.Before;
                Guid ExpectedId = Change.OldKey;
                if (Applied)
                {
                    Was = Change.WillExist();
                    Next = Change.HadPiece;
                    ExpectedId = Change.NewKey;
                    if (!Change.Conflict || Change.UseSource)
                    {
                        Expected = Change.After;
                    }
                }
                if (Present(Change.Live) != Was || Was && (Change.Live.CatalogMemberId != ExpectedId || !CatalogLayout.Same(Change.Live, Expected)))
                {
                    return false;
                }
                if (Was && !Next)
                {
                    Remaining--;
                }
                if (!Was && Next)
                {
                    Remaining++;
                }
            }
            if (Remaining == 0 && Home.Structure != null)
            {
                return false;
            }
            return true;
        }

        internal override bool Switch()
        {
            if (!CanSwitch())
            {
                return false;
            }
            // Add before removing so a replacement cannot transiently delete its owning structure.
            foreach (CatalogChange Change in Changes)
            {
                bool Keep = Change.WillExist();
                PlacedPiece Shape = Change.After;
                Guid Key = Change.NewKey;
                if (Applied)
                {
                    Keep = Change.HadPiece;
                    Shape = Change.Before;
                    Key = Change.OldKey;
                }
                if (!Keep)
                {
                    continue;
                }
                if (Shape != null && (Applied || !Change.Conflict || Change.UseSource) && !CatalogLayout.Same(Change.Live, Shape))
                {
                    CatalogLayout.SetShape(Change.Live, Shape);
                }
                Change.Live.CatalogMemberId = Key;
                if (!Present(Change.Live))
                {
                    if (Change.Live is BuildingItem Building)
                    {
                        BoxPlace.Keep(Home, Building);
                    }
                    else if (Change.Live is FurnitureItem Furniture)
                    {
                        BoxPlace.Keep(Home, Furniture);
                    }
                }
                Change.Live.Moved();
            }
            foreach (CatalogChange Change in Changes)
            {
                bool Keep = Change.WillExist();
                if (Applied)
                {
                    Keep = Change.HadPiece;
                }
                if (!Keep && Present(Change.Live))
                {
                    if (Home.Structure != null)
                    {
                        Home.Structure.World.Remove(Change.Live);
                    }
                    else if (Change.Live is FurnitureItem Furniture)
                    {
                        FurnitureUse.ReleaseAll(Furniture);
                        Home.Furniture.Remove(Furniture);
                    }
                    else
                    {
                        Home.Buildings.Remove((BuildingItem)Change.Live);
                    }
                }
            }
            Applied = !Applied;
            if (Detaching)
            {
                if (Applied)
                {
                    WorldStream.Slot.CatalogPlacements.Remove(Placement);
                }
                else
                {
                    WorldStream.Slot.CatalogPlacements.Add(Placement);
                }
            }
            Placement.Baseline = Previous;
            if (Applied)
            {
                Placement.Baseline = Template;
                if (Adopting)
                {
                    WorldStream.Slot.CatalogPlacements.Add(Placement);
                }
            }
            else if (Adopting)
            {
                WorldStream.Slot.CatalogPlacements.Remove(Placement);
            }
            if (NewSource != null)
            {
                Placement.Source = PreviousSource;
                if (Applied)
                {
                    Placement.Source = NewSource;
                }
                WorldStream.Slot.CatalogLinksNeedSave = true;
            }
            if (Home.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Home.Structure);
            }
            WorldStream.QueueChunkSave(Home.Chunk);
            BuildingZones.Refresh(Home.Chunk);
            return true;
        }
    }

    internal sealed class CatalogBatchEdit : WorldEdit
    {
        readonly List<CatalogUpdate> ListUpdates;
        bool Applied;

        internal CatalogBatchEdit(List<CatalogUpdate> ListUpdates)
            : base("Catalog updates (" + ListUpdates.Count + " placements)")
        {
            this.ListUpdates = ListUpdates;
        }

        internal override bool Switch()
        {
            foreach (CatalogUpdate Update in ListUpdates)
            {
                if (!Update.ReadyForBatch())
                {
                    return false;
                }
            }
            if (Applied)
            {
                ListUpdates.Reverse();
            }
            int Completed = 0;
            foreach (CatalogUpdate Update in ListUpdates)
            {
                if (!Update.Switch())
                {
                    for (int U = Completed - 1; U >= 0; U--)
                    {
                        ListUpdates[U].Switch();
                    }
                    if (Applied)
                    {
                        ListUpdates.Reverse();
                    }
                    return false;
                }
                Completed++;
            }
            if (Applied)
            {
                ListUpdates.Reverse();
            }
            Applied = !Applied;
            return true;
        }
    }

    internal sealed class PlacedCatalogEdit : WorldEdit
    {
        readonly WorldEdit PlacementEdit;
        readonly CatalogPlacement Link;
        bool Placed = true;

        internal PlacedCatalogEdit(WorldEdit PlacementEdit, CatalogPlacement Link)
            : base(PlacementEdit.Label)
        {
            this.PlacementEdit = PlacementEdit;
            this.Link = Link;
        }

        internal override bool Switch()
        {
            if (!PlacementEdit.Switch())
            {
                return false;
            }
            if (Placed)
            {
                WorldStream.Slot.CatalogPlacements.Remove(Link);
            }
            else
            {
                WorldStream.Slot.CatalogPlacements.Add(Link);
            }
            Placed = !Placed;
            return true;
        }

        internal static WorldEdit Attach(WorldEdit Edit, string Source, BuildResult Template, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, MapInfo Chunk)
        {
            if (Template == null)
            {
                return Edit;
            }
            List<PlacedPiece> ListLive = CatalogLayout.Pieces(Buildings, Furniture);
            List<PlacedPiece> Parts = CatalogLayout.Pieces(Template.AddBuilding, Template.AddFurniture);
            CatalogPlacement Placement = new CatalogPlacement { Source = Source, Id = Guid.NewGuid(), HouseId = -1, ChunkX = Chunk.ChunkX, ChunkZ = Chunk.ChunkZ, Baseline = Template };
            Structure Owner = ListLive[0].Structure;
            if (Owner != null)
            {
                Placement.HouseId = Owner.Id;
                if (Owner.StorageChunkX.HasValue && Owner.StorageChunkZ.HasValue)
                {
                    Placement.ChunkX = Owner.StorageChunkX.Value;
                    Placement.ChunkZ = Owner.StorageChunkZ.Value;
                }
            }
            Placement.Align(ListLive[0], Parts[0]);
            for (int P = 0; P < Parts.Count; P++)
            {
                ListLive[P].CatalogMemberId = Placement.InstanceKey(Parts[P].CatalogMemberId);
                ListLive[P].Moved();
            }
            WorldStream.Slot.CatalogPlacements.Add(Placement);
            WorldStream.QueueChunkSave(Chunk);
            if (Owner != null)
            {
                WorldStream.QueueWildStructureSave(Owner);
            }
            return new PlacedCatalogEdit(Edit, Placement);
        }
    }

    internal sealed class CatalogLinks
    {
        internal readonly List<string> Sources;
        internal readonly List<CatalogPlacement> Placements;
        internal readonly List<string> PlacementLabels;
        internal string Source, Message = "";
        internal CatalogUpdate Preview;
        internal CatalogPlacement Selected;
        internal int First, FirstDetail, Alignment;
        internal bool Whole, Publishing, MapUpdates;
        internal readonly List<CatalogUpdate> ListQueued;
        internal int PublishCount;
        // The open source and its other variants, in Catalog order.
        internal readonly List<string> ListVariants;
        // What the open source uses and where it is placed, shown while no placement is under review.
        internal readonly List<string> ListDependencies;
        // The name being typed for a new variant of the reviewed placement, or null when none is being named.
        internal string PendingVariantName;
        BuildResult Template, Publication;
        List<PlacedPiece> ListAnchors;
        readonly Dictionary<PlacedPiece, Guid> DicAdditions;
        readonly SceneGroup Group;
        readonly Structure House;
        readonly MapInfo Chunk;

        internal CatalogLinks(SceneGroup Group, Structure House, MapInfo Chunk)
        {
            ListQueued = new List<CatalogUpdate>();
            ListVariants = new List<string>();
            ListDependencies = new List<string>();
            DicAdditions = new Dictionary<PlacedPiece, Guid>();
            this.Group = Group;
            this.House = House;
            this.Chunk = Chunk;
            Sources = new List<string> { CatalogLayout.Cottage, CatalogLayout.Tavern };
            Placements = new List<CatalogPlacement>();
            PlacementLabels = new List<string>();
            if (Directory.Exists(SceneGroup.GroupFolder))
            {
                string[] ArrayFiles = Directory.GetFiles(SceneGroup.GroupFolder, "*.bin");
                Array.Sort(ArrayFiles, StringComparer.OrdinalIgnoreCase);
                foreach (string FileName in ArrayFiles)
                {
                    Sources.Add(CatalogLayout.Prefix + Path.GetFileNameWithoutExtension(FileName));
                }
            }
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                if (!Sources.Contains(Link.Source))
                {
                    Sources.Add(Link.Source);
                }
            }
        }

        // A map update for this placement waits in the batch.
        internal bool IsQueued(CatalogPlacement Placement)
        {
            foreach (CatalogUpdate QueuedUpdate in ListQueued)
            {
                if (QueuedUpdate.Placement == Placement)
                {
                    return true;
                }
            }
            return false;
        }

        internal void Open(string Name)
        {
            Template = CatalogLayout.Load(Name);
            Source = Name;
            Preview = null;
            Selected = null;
            Publishing = false;
            First = FirstDetail = 0;
            Placements.Clear();
            PlacementLabels.Clear();
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                if (Link.Source == Source)
                {
                    Placements.Add(Link);
                    string Status = "Current / ";
                    BuildResult Current = ForPlacement(Link, Template);
                    if (!Equivalent(Link.Baseline, Current))
                    {
                        Status = "Update / ";
                    }
                    PlacementLabels.Add(Status + PlacementName(Link));
                }
            }
            ListVariants.Clear();
            string VariantBase = CatalogLayout.GetVariantBase(Source);
            foreach (string FamilySource in Sources)
            {
                if (CatalogLayout.GetVariantBase(FamilySource) == VariantBase)
                {
                    ListVariants.Add(FamilySource);
                }
            }
            DescribeDependencies();
            Message = "Choose a placement to preview, or link the current selection.";
        }

        // The placements, the variants and the files the open source needs: models, effects and sounds. Missing files come first.
        void DescribeDependencies()
        {
            ListDependencies.Clear();
            ListDependencies.Add("Placed " + Placements.Count + " times on this map.");
            List<string> ListVariantNames = new List<string>();
            foreach (string VariantSource in ListVariants)
            {
                ListVariantNames.Add(CatalogLayout.GetVariantName(VariantSource));
            }
            ListDependencies.Add("Variants: " + string.Join(", ", ListVariantNames));
            BuildingDependencies Dependencies = BuildingDependencies.GetLocalDependencies(Template.AddBuilding, Template.AddFurniture);
            ListDependencies.Add("Uses " + Dependencies.GetSummary());
            ListDependencies.AddRange(Dependencies.GetReportLines());
        }

        static BuildResult ForPlacement(CatalogPlacement Link, BuildResult Layout)
        {
            if (Link.Source != CatalogLayout.Cottage && Link.Source != CatalogLayout.Tavern)
            {
                return Layout;
            }
            BuildResult Current = new BuildResult();
            foreach (PlacedPiece Part in CatalogLayout.Pieces(Layout.AddBuilding, Layout.AddFurniture))
            {
                CatalogLayout.Add(Current, CatalogLayout.Clone(Part));
            }
            CatalogLayout.KeepGeneratedKeys(Current, Link.Baseline);
            return Current;
        }

        internal void ScanMap()
        {
            MapUpdates = true;
            Preview = null;
            Publishing = false;
            First = FirstDetail = 0;
            ListQueued.Clear();
            Placements.Clear();
            PlacementLabels.Clear();
            Dictionary<string, BuildResult> DicSources = new Dictionary<string, BuildResult>();
            List<string> ListUnavailable = new List<string>();
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                if (!DicSources.TryGetValue(Link.Source, out BuildResult Latest))
                {
                    try
                    {
                        Latest = CatalogLayout.Load(Link.Source);
                    }
                    catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is InvalidDataException || Error is ArgumentException)
                    {
                        ListUnavailable.Add(Link.Source);
                    }
                    DicSources.Add(Link.Source, Latest);
                }
                if (Latest != null && !Equivalent(Link.Baseline, ForPlacement(Link, Latest)))
                {
                    Placements.Add(Link);
                    PlacementLabels.Add(Link.Source + " / " + PlacementName(Link));
                }
            }
            Message = Placements.Count + " placements have Catalog updates.";
            if (ListUnavailable.Count > 0)
            {
                Message += " Could not check " + string.Join(", ", ListUnavailable) + ".";
            }
        }

        internal void QueueSelection()
        {
            if (Preview == null)
            {
                return;
            }
            if (!ListQueued.Remove(Preview))
            {
                ListQueued.Add(Preview);
            }
            Message = ListQueued.Count + " placements selected for update.";
        }

        internal void ApplyMapUpdates(WorldEditHistory History, bool Batch)
        {
            List<CatalogUpdate> ListUpdates = new List<CatalogUpdate>();
            if (Batch)
            {
                ListUpdates.AddRange(ListQueued);
            }
            else if (Preview != null)
            {
                ListUpdates.Add(Preview);
            }
            if (ListUpdates.Count == 0)
            {
                return;
            }
            Dictionary<string, BuildResult> DicSources = new Dictionary<string, BuildResult>();
            foreach (CatalogUpdate Update in ListUpdates)
            {
                if (!DicSources.TryGetValue(Update.Placement.Source, out BuildResult Latest))
                {
                    Latest = CatalogLayout.Load(Update.Placement.Source);
                    DicSources.Add(Update.Placement.Source, Latest);
                }
                if (!Equivalent(Update.Template, ForPlacement(Update.Placement, Latest)))
                {
                    Message = "A Catalog source changed. Refresh the list and review it again.";
                    return;
                }
            }
            CatalogBatchEdit Edit = new CatalogBatchEdit(ListUpdates);
            if (!Edit.Switch())
            {
                Message = "A placement changed. Refresh the list and review it again.";
                return;
            }
            History.Add(Edit);
            List<CatalogUpdate> ListRemaining = new List<CatalogUpdate>(ListQueued);
            ScanMap();
            foreach (CatalogUpdate Pending in ListRemaining)
            {
                if (Placements.Contains(Pending.Placement) && !ListUpdates.Contains(Pending))
                {
                    ListQueued.Add(Pending);
                }
            }
            Message = "Updated " + ListUpdates.Count + " placements in one undo step. " + Message;
        }

        internal void Inspect(int Index)
        {
            Selected = Placements[Index];
            Source = Selected.Source;
            MapInfo.PieceSelection Home = Selected.Container();
            if (Home == null)
            {
                Preview = null;
                Message = "The linked structure is no longer present.";
                return;
            }
            CatalogUpdate Queued = ListQueued.Find(Update => Update.Placement == Selected);
            if (Queued != null)
            {
                Preview = Queued;
                FirstDetail = 0;
                Message = "This placement is selected for the batch.";
                return;
            }
            Template = CurrentTemplate(Selected, Selected.Source);
            Preview = new CatalogUpdate(Selected, Template, Home, false);
            Preview.Compare(CatalogLayout.Pieces(Home.Buildings, Home.Furniture));
            Publishing = false;
            FirstDetail = 0;
            Message = "Review the changes. Click a local edit to choose whether to keep it.";
        }

        // The source layout an update of the placement uses. Generated layouts keep the member keys the placement already has.
        BuildResult CurrentTemplate(CatalogPlacement Link, string Name)
        {
            BuildResult Layout = CatalogLayout.Load(Name);
            if (Link != null && (Name == CatalogLayout.Cottage || Name == CatalogLayout.Tavern))
            {
                CatalogLayout.KeepGeneratedKeys(Layout, Link.Baseline);
            }
            return Layout;
        }

        internal void Detach(WorldEditHistory History)
        {
            MapInfo.PieceSelection Home = Selected.Container();
            if (Home == null)
            {
                Message = "The linked building is unavailable.";
                return;
            }
            CatalogUpdate Edit = new CatalogUpdate(Selected, Selected.Baseline, Home, false);
            Edit.Unlink();
            if (Edit.Switch())
            {
                History.Add(Edit);
                Open(Source);
                Message = "Unlinked this placement. Undo restores the link.";
            }
        }

        internal void Adopt(bool WholeBuilding, bool NextAlignment)
        {
            Selected = null;
            Template = CatalogLayout.Load(Source);
            Preview = null;
            Publishing = false;
            Whole = WholeBuilding;
            Structure Owner = House;
            PlacedPiece Anchor = Group.Reference;
            MapInfo HomeChunk = Chunk;
            if (Anchor != null)
            {
                Owner = Anchor.Structure;
                HomeChunk = Group.DicSelected[Anchor];
            }
            if (HomeChunk == null || Whole && Owner == null || !Whole && Group.DicSelected.Count == 0)
            {
                Message = "Select the placed pieces or open their building in Scene.";
                return;
            }
            Guid Key = Guid.NewGuid();
            CatalogPlacement Link = new CatalogPlacement { Source = Source, ChunkX = HomeChunk.ChunkX, ChunkZ = HomeChunk.ChunkZ, HouseId = -1, Id = Key };
            if (Owner != null)
            {
                Link.HouseId = Owner.Id;
                if (Owner.StorageChunkX.HasValue && Owner.StorageChunkZ.HasValue)
                {
                    Link.ChunkX = Owner.StorageChunkX.Value;
                    Link.ChunkZ = Owner.StorageChunkZ.Value;
                }
            }
            MapInfo.PieceSelection Home = Link.Container();
            if (Home == null)
            {
                Message = "The building is unavailable.";
                return;
            }
            List<PlacedPiece> Members = new List<PlacedPiece>();
            if (Whole)
            {
                Members = CatalogLayout.Pieces(Home.Buildings, Home.Furniture);
            }
            else
            {
                foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
                {
                    if (Entry.Key.Structure != Owner || Owner == null && Entry.Value != HomeChunk)
                    {
                        Message = "Select pieces belonging to one building or ground chunk.";
                        return;
                    }
                    Members.Add(Entry.Key);
                }
            }
            if (Members.Exists(Piece => Piece.CatalogMemberId != Guid.Empty))
            {
                Message = "This selection includes linked pieces. Select the placement below to update it.";
                return;
            }
            List<PlacedPiece> Parts = CatalogLayout.Pieces(Template.AddBuilding, Template.AddFurniture);
            if (Anchor == null)
            {
                int Best = int.MaxValue;
                foreach (PlacedPiece Live in Members)
                {
                    int Count = Parts.FindAll(Part => CatalogLayout.SameRole(Part, Live)).Count;
                    if (Count > 0 && Count < Best)
                    {
                        Best = Count;
                        Anchor = Live;
                    }
                }
            }
            if (Anchor == null)
            {
                Message = "Select an unchanged piece shared by the building and the source.";
                return;
            }
            ListAnchors = Parts.FindAll(Part => CatalogLayout.SameRole(Part, Anchor));
            if (ListAnchors.Count == 0)
            {
                Message = "Use an unchanged wall, door or other shared piece as your selection reference.";
                return;
            }
            if (!NextAlignment)
            {
                Alignment = 0;
                int Best = -1;
                for (int A = 0; A < ListAnchors.Count; A++)
                {
                    Link.Align(Anchor, ListAnchors[A]);
                    int Score = 0;
                    foreach (PlacedPiece Part in Parts)
                    {
                        PlacedPiece Expected = Link.InWorld(Part);
                        if (Members.Exists(Live => CatalogLayout.SameRole(Live, Part) && CatalogLayout.SamePose(Live, Expected)))
                        {
                            Score++;
                        }
                    }
                    if (Score > Best)
                    {
                        Best = Score;
                        Alignment = A;
                    }
                }
            }
            else
            {
                Alignment = (Alignment + 1) % ListAnchors.Count;
            }
            Link.Align(Anchor, ListAnchors[Alignment]);
            Preview = new CatalogUpdate(Link, Template, Home, true);
            Preview.Compare(Members);
            Preview.Changes.Sort((Left, Right) => Left.Name.StartsWith("Link ", StringComparison.Ordinal).CompareTo(Right.Name.StartsWith("Link ", StringComparison.Ordinal)));
            FirstDetail = 0;
            Message = "Aligned on " + CatalogLayout.Label(Anchor) + " (" + (Alignment + 1) + "/" + ListAnchors.Count + "). Unmatched pieces default to keep.";
        }

        internal bool OtherAlignment()
        {
            return Preview != null && Preview.Adopting && ListAnchors != null && ListAnchors.Count > 1;
        }

        internal string PlacementName(CatalogPlacement Link)
        {
            string Name = "Ground";
            foreach (Structure Building in WorldStream.Structures.Structures)
            {
                if (Building.Id == Link.HouseId)
                {
                    Name = "Building " + Building.Id;
                    if (Building.Lot != null && !string.IsNullOrEmpty(Building.Lot.Name))
                    {
                        Name = Building.Lot.Name + " #" + Building.Id;
                    }
                    break;
                }
            }
            return Name + " / " + Link.ChunkX + "," + Link.ChunkZ + " / " + Link.Origin.X.ToString("0") + "," + Link.Origin.Y.ToString("0");
        }

        internal void Apply(WorldEditHistory History)
        {
            if (Preview == null)
            {
                return;
            }
            string TemplateSource = Source;
            if (Selected != null)
            {
                TemplateSource = Selected.Source;
            }
            if (Preview.NewSource != null)
            {
                TemplateSource = Preview.NewSource;
            }
            if (!Equivalent(Template, CurrentTemplate(Selected, TemplateSource)))
            {
                Open(Source);
                Message = "The Catalog changed. Open a new preview.";
                return;
            }
            if (!Preview.Switch())
            {
                Message = "The placement changed. Open a new preview.";
                return;
            }
            History.Add(Preview);
            Open(Preview.Placement.Source);
            Message = "Applied to this placement. Undo restores it.";
        }

        // Previews switching the reviewed placement to another variant of its source. Shared members keep their identity.
        internal void PreviewVariant(string VariantSource)
        {
            MapInfo.PieceSelection Home = Selected.Container();
            if (Home == null)
            {
                Preview = null;
                Message = "The linked structure is no longer present.";
                return;
            }
            Template = CurrentTemplate(Selected, VariantSource);
            Preview = new CatalogUpdate(Selected, Template, Home, false, VariantSource);
            Preview.Compare(CatalogLayout.Pieces(Home.Buildings, Home.Furniture));
            Publishing = false;
            FirstDetail = 0;
            Message = "Review the switch to " + CatalogLayout.GetVariantName(VariantSource) + ", then apply it. Click a local edit to choose whether to keep it.";
        }

        internal void BeginVariant()
        {
            PendingVariantName = "";
            Message = "Name the variant, then press Enter. Esc cancels.";
        }

        // Saves the reviewed placement's layout as a new variant of its source and switches the placement to it.
        // The variant keeps the member keys, so other variants can update the same pieces. Like publishing, it is not an undo step.
        internal void SaveVariant()
        {
            string VariantName = PendingVariantName.Trim();
            if (VariantName.Length == 0 || VariantName.IndexOf('~') >= 0 || VariantName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Message = "Use a name without ~ or characters that a file name cannot hold.";
                return;
            }
            string VariantSource = CatalogLayout.GetVariantSource(Source, VariantName);
            string FileName = CatalogLayout.SourcePath(VariantSource);
            if (FileName == null || File.Exists(FileName))
            {
                Message = "A Catalog source with that name already exists.";
                return;
            }
            MapInfo.PieceSelection Home = Selected.Container();
            if (Home == null)
            {
                Message = "The placement is unavailable.";
                return;
            }
            BuildPublication(Home, Selected.Baseline);
            if (PublishCount == 0)
            {
                Message = "This placement has no pieces to save.";
                return;
            }

            Directory.CreateDirectory(SceneGroup.GroupFolder);
            string Temporary = Path.Combine(SceneGroup.GroupFolder, Path.GetRandomFileName());
            StructureFile.WriteGroup(Temporary, Publication);
            File.Move(Temporary, FileName);
            foreach (KeyValuePair<PlacedPiece, Guid> Addition in DicAdditions)
            {
                Addition.Key.CatalogMemberId = Selected.InstanceKey(Addition.Value);
                Addition.Key.Moved();
            }
            Selected.Source = VariantSource;
            Selected.Baseline = Publication;
            WorldStream.Slot.CatalogLinksNeedSave = true;
            WorldStream.QueueChunkSave(Home.Chunk);
            if (Home.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Home.Structure);
            }
            Sources.Add(VariantSource);
            PendingVariantName = null;
            CatalogPlacement SavedPlacement = Selected;
            Open(VariantSource);
            Inspect(Placements.IndexOf(SavedPlacement));
            Message = "Saved the variant " + VariantName + " and switched this placement to it. Other placements keep their variant.";
        }

        // The placement's live layout in source coordinates. Overridden members keep their source shape, and selected unlinked pieces of
        // the building join as new members.
        void BuildPublication(MapInfo.PieceSelection Home, BuildResult Reference)
        {
            Dictionary<Guid, PlacedPiece> DicMemberByKey = new Dictionary<Guid, PlacedPiece>();
            foreach (PlacedPiece Part in CatalogLayout.Pieces(Reference.AddBuilding, Reference.AddFurniture))
            {
                DicMemberByKey.Add(Selected.InstanceKey(Part.CatalogMemberId), Part);
            }
            DicAdditions.Clear();
            Publication = new BuildResult();
            foreach (PlacedPiece Live in CatalogLayout.Pieces(Home.Buildings, Home.Furniture))
            {
                PlacedPiece Member;
                if (DicMemberByKey.TryGetValue(Live.CatalogMemberId, out Member))
                {
                    DicMemberByKey.Remove(Live.CatalogMemberId);
                    if (Selected.ListOverriddenMember.Contains(Member.CatalogMemberId))
                    {
                        CatalogLayout.Add(Publication, CatalogLayout.Clone(Member));
                    }
                    else
                    {
                        CatalogLayout.Add(Publication, Selected.InCatalog(Live, Member.CatalogMemberId));
                    }
                }
                else if (Live.CatalogMemberId == Guid.Empty && Group.DicSelected.ContainsKey(Live))
                {
                    Guid Key = Guid.NewGuid();
                    DicAdditions.Add(Live, Key);
                    CatalogLayout.Add(Publication, Selected.InCatalog(Live, Key));
                }
            }
            // An overridden member deleted here stays in the source.
            foreach (PlacedPiece Member in DicMemberByKey.Values)
            {
                if (Selected.ListOverriddenMember.Contains(Member.CatalogMemberId))
                {
                    CatalogLayout.Add(Publication, CatalogLayout.Clone(Member));
                }
            }
            PublishCount = Publication.AddBuilding.Count + Publication.AddFurniture.Count;
        }

        static bool Equivalent(BuildResult A, BuildResult B)
        {
            List<PlacedPiece> Left = CatalogLayout.Pieces(A.AddBuilding, A.AddFurniture);
            List<PlacedPiece> Right = CatalogLayout.Pieces(B.AddBuilding, B.AddFurniture);
            if (Left.Count != Right.Count)
            {
                return false;
            }
            Dictionary<Guid, PlacedPiece> DicRight = new Dictionary<Guid, PlacedPiece>();
            foreach (PlacedPiece Piece in Right)
            {
                DicRight.Add(Piece.CatalogMemberId, Piece);
            }
            foreach (PlacedPiece Piece in Left)
            {
                if (!DicRight.TryGetValue(Piece.CatalogMemberId, out PlacedPiece Other) || !CatalogLayout.Same(Piece, Other))
                {
                    return false;
                }
            }
            return true;
        }

        internal void ReviewPublication()
        {
            if (Selected == null || CatalogLayout.SourcePath(Source) == null)
            {
                return;
            }
            Template = CatalogLayout.Load(Source);
            if (!Equivalent(Selected.Baseline, Template))
            {
                Message = "Review the latest Catalog revision on this placement before publishing.";
                return;
            }
            MapInfo.PieceSelection Home = Selected.Container();
            if (Home == null)
            {
                Message = "The placement is unavailable.";
                return;
            }
            BuildPublication(Home, Template);
            if (PublishCount == 0 || Equivalent(Template, Publication))
            {
                Message = "This placement has no publishable layout changes.";
                return;
            }
            Publishing = true;
            Message = "Publish " + PublishCount + " members, including " + DicAdditions.Count + " selected additions? Other placements update when you apply their previews.";
        }

        internal void Publish()
        {
            if (!Publishing)
            {
                return;
            }
            string FileName = CatalogLayout.SourcePath(Source);
            string Temporary = Path.Combine(SceneGroup.GroupFolder, Path.GetRandomFileName());
            try
            {
                StructureFile.WriteGroup(Temporary, Publication);
                if (!Equivalent(Template, CatalogLayout.Load(Source)))
                {
                    Publishing = false;
                    Message = "The source changed. Review the publication again.";
                    return;
                }
                File.Move(Temporary, FileName, true);
                foreach (KeyValuePair<PlacedPiece, Guid> Addition in DicAdditions)
                {
                    Addition.Key.CatalogMemberId = Selected.InstanceKey(Addition.Value);
                    Addition.Key.Moved();
                }
                Selected.Baseline = Publication;
                MapInfo.PieceSelection Home = Selected.Container();
                WorldStream.QueueChunkSave(Home.Chunk);
                if (Home.Structure != null)
                {
                    WorldStream.QueueWildStructureSave(Home.Structure);
                }
            }
            finally
            {
                if (File.Exists(Temporary))
                {
                    File.Delete(Temporary);
                }
            }
            Open(Source);
            Message = "Published. Choose a placement to preview its update.";
        }
    }
}
