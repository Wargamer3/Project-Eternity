using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CatalogPlacement
    {
        internal Guid Id;
        internal string Source;
        internal int HouseId, ChunkX, ChunkZ, Floor;
        internal Vector3 Origin;
        internal float Angle;
        internal BuildResult Baseline;
        // The source members this placement keeps as they are. Source updates and publishing leave them alone.
        internal readonly List<Guid> ListOverriddenMember;

        internal CatalogPlacement()
        {
            ListOverriddenMember = new List<Guid>();
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write(Id.ToByteArray());
            Writer.Write(Source);
            Writer.Write(HouseId);
            Writer.Write(ChunkX);
            Writer.Write(ChunkZ);
            Writer.Write(Floor);
            PlaytestStop.WritePoint(Writer, Origin);
            Writer.Write(Angle);
            ChunkFile.WriteBuildings(Writer, Baseline.AddBuilding);
            ChunkFile.WriteFurniture(Writer, Baseline.AddFurniture);
            Writer.Write(ListOverriddenMember.Count);
            foreach (Guid OverriddenMember in ListOverriddenMember)
            {
                Writer.Write(OverriddenMember.ToByteArray());
            }
        }

        internal static CatalogPlacement Read(BinaryReader Reader)
        {
            CatalogPlacement Placement = new CatalogPlacement { Id = new Guid(Reader.ReadBytes(16)), Source = Reader.ReadString(), HouseId = Reader.ReadInt32(),
                ChunkX = Reader.ReadInt32(), ChunkZ = Reader.ReadInt32(), Floor = Reader.ReadInt32(), Origin = PlaytestStop.ReadPoint(Reader), Angle = Reader.ReadSingle(), Baseline = new BuildResult() };
            Placement.Baseline.AddBuilding.AddRange(ChunkFile.ReadBuildings(Reader));
            Placement.Baseline.AddFurniture.AddRange(ChunkFile.ReadFurniture(Reader));
            int OverrideCount = Reader.ReadInt32();
            for (int O = 0; O < OverrideCount; O++)
            {
                Placement.ListOverriddenMember.Add(new Guid(Reader.ReadBytes(16)));
            }
            return Placement;
        }

        internal Guid InstanceKey(Guid Member)
        {
            byte[] ArrayKey = Member.ToByteArray();
            byte[] ArrayPlacement = Id.ToByteArray();
            for (int B = 0; B < ArrayKey.Length; B++)
            {
                ArrayKey[B] ^= ArrayPlacement[B];
            }
            return new Guid(ArrayKey);
        }

        // The source member a live piece of this placement stands for. The instance key is the member key mixed with the placement id,
        // so mixing it again gives the member key back.
        internal Guid GetMemberId(PlacedPiece Live)
        {
            return InstanceKey(Live.CatalogMemberId);
        }

        // Whether the live piece belongs to this placement's current layout.
        internal bool HasMember(PlacedPiece Live)
        {
            if (Live.CatalogMemberId == Guid.Empty)
            {
                return false;
            }
            Guid Member = GetMemberId(Live);
            foreach (PlacedPiece Part in CatalogLayout.Pieces(Baseline.AddBuilding, Baseline.AddFurniture))
            {
                if (Part.CatalogMemberId == Member)
                {
                    return true;
                }
            }
            return false;
        }

        internal MapInfo.PieceSelection Container()
        {
            MapInfo Chunk = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
            if (Chunk == null)
            {
                return null;
            }
            if (HouseId < 0)
            {
                return new MapInfo.PieceSelection(Chunk, null, null, Chunk.LooseFurniture, Chunk.LooseBuildings, Origin);
            }
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (House.Id == HouseId && House.Alive)
                {
                    StructureFile.LoadPieces(WorldStream.Slot, House.World, House);
                    return new MapInfo.PieceSelection(Chunk, House.Lot, House, House.Furniture, House.Buildings, Origin);
                }
            }
            return null;
        }

        internal PlacedPiece InWorld(PlacedPiece Template)
        {
            PlacedPiece Copy = CatalogLayout.Clone(Template);
            Copy.SetTransform(Origin + Vector3.Transform(Template.Position, Matrix.CreateRotationZ(Angle)), Template.Angle + Angle);
            Copy.Floor += Floor;
            return Copy;
        }

        internal PlacedPiece InCatalog(PlacedPiece Live, Guid Key)
        {
            PlacedPiece Copy = CatalogLayout.Clone(Live);
            Copy.SetTransform(Vector3.Transform(Live.Position - Origin, Matrix.CreateRotationZ(-Angle)), Live.Angle - Angle);
            Copy.Floor -= Floor;
            Copy.CatalogMemberId = Key;
            return Copy;
        }

        internal void Align(PlacedPiece Live, PlacedPiece Template)
        {
            Angle = Live.Angle - Template.Angle;
            Origin = Live.Position - Vector3.Transform(Template.Position, Matrix.CreateRotationZ(Angle));
            Floor = Live.Floor - Template.Floor;
        }
    }

    internal static class CatalogLayout
    {
        internal const string Cottage = "Furnished cottage";
        internal const string Tavern = "Hearthvale roadside inn";
        internal const string TimberHouse = "Timber house";
        internal const string TimberCottage = "Timber cottage";
        internal const string TimberLongHouse = "Timber long house";
        internal const string TimberInn = "Timber inn";
        internal const string TimberBakery = "Timber bakery";
        internal const string TimberApothecary = "Timber apothecary";
        internal const string SlateHouse = "Slate house";
        internal const string SlateCottage = "Slate cottage";
        internal const string SlateLongHouse = "Slate long house";
        internal const string SlateSmithy = "Slate smithy";
        internal const string SlateSawmill = "Slate sawmill";
        internal const string SlatePotter = "Slate potter";
        internal const string SlateBellTower = "Slate bell tower";
        internal const string SlateVillageHall = "Slate village hall";
        internal const string WornHouse = "Worn house";
        internal const string WornCottage = "Worn cottage";
        internal const string WornLongHouse = "Worn long house";
        internal const string WornMill = "Worn mill";
        internal const string WornStable = "Worn stable";
        internal const string WornMarket = "Worn covered market";
        internal const string Prefix = "Group / ";
        // Separates a variant's name from the source it varies, as in "Group / Hearthvale roadside inn ~ Winter".
        internal const string VariantSeparator = " ~ ";

        // The houses a layout of the game builds, unlike the groups saved from the editor.
        internal static readonly string[] ArrayHouse = new string[]
        {
            Cottage, Tavern, TimberHouse, TimberCottage, TimberLongHouse, TimberInn, TimberBakery, TimberApothecary,
            SlateHouse, SlateCottage, SlateLongHouse, SlateSmithy, SlateSawmill, SlatePotter, SlateBellTower, SlateVillageHall,
            WornHouse, WornCottage, WornLongHouse, WornMill, WornStable, WornMarket,
        };

        internal static bool IsHouse(string Source)
        {
            return Array.IndexOf(ArrayHouse, Source) >= 0;
        }

        // Adds the pieces of the house to the group. Returns false when one of its models is missing.
        internal static bool AddHouse(string Source, BuildResult Group)
        {
            switch (Source)
            {
                case Cottage:
                    CottageLayout CottageHouse = new CottageLayout(true);
                    Group.Valid = CottageHouse.Build();
                    Group.AddBuilding.AddRange(CottageHouse.Buildings);
                    Group.AddFurniture.AddRange(CottageHouse.Furniture);
                    break;

                case Tavern:
                    AddVillageHouse(new TavernLayout(), Group);
                    break;

                case TimberHouse:
                    AddVillageHouse(new GableHouseLayout(VillageHouses.TimberStyle), Group);
                    break;

                case TimberCottage:
                    AddVillageHouse(new SmallHouseLayout(VillageHouses.TimberStyle), Group);
                    break;

                case TimberLongHouse:
                    AddVillageHouse(new LongHouseLayout(VillageHouses.TimberStyle), Group);
                    break;

                case TimberInn:
                    AddVillageHouse(new TimberInnLayout(), Group);
                    break;

                case TimberBakery:
                    AddVillageHouse(new TimberBakeryLayout(), Group);
                    break;

                case TimberApothecary:
                    AddVillageHouse(new TimberApothecaryLayout(), Group);
                    break;

                case SlateHouse:
                    AddVillageHouse(new GableHouseLayout(VillageHouses.SlateStyle), Group);
                    break;

                case SlateCottage:
                    AddVillageHouse(new SmallHouseLayout(VillageHouses.SlateStyle), Group);
                    break;

                case SlateLongHouse:
                    AddVillageHouse(new LongHouseLayout(VillageHouses.SlateStyle), Group);
                    break;

                case SlateSmithy:
                    AddVillageHouse(new SlateSmithyLayout(), Group);
                    break;

                case SlateSawmill:
                    AddVillageHouse(new SlateSawmillLayout(), Group);
                    break;

                case SlatePotter:
                    AddVillageHouse(new SlatePotterLayout(), Group);
                    break;

                case SlateBellTower:
                    AddVillageHouse(new SlateBellTowerLayout(), Group);
                    break;

                case SlateVillageHall:
                    AddVillageHouse(new SlateVillageHallLayout(), Group);
                    break;

                case WornHouse:
                    AddVillageHouse(new GableHouseLayout(VillageHouses.WornStyle), Group);
                    break;

                case WornCottage:
                    AddVillageHouse(new SmallHouseLayout(VillageHouses.WornStyle), Group);
                    break;

                case WornLongHouse:
                    AddVillageHouse(new LongHouseLayout(VillageHouses.WornStyle), Group);
                    break;

                case WornMill:
                    AddVillageHouse(new WornMillLayout(), Group);
                    break;

                case WornStable:
                    AddVillageHouse(new WornStableLayout(), Group);
                    break;

                case WornMarket:
                    AddVillageHouse(new WornCoveredMarketLayout(), Group);
                    break;
            }

            return Group.Valid;
        }

        static void AddVillageHouse(VillageHouseLayout House, BuildResult Group)
        {
            Group.Valid = House.Complete;
            Group.AddBuilding.AddRange(House.Buildings);
            Group.AddFurniture.AddRange(House.Furniture);
        }

        internal static string SourcePath(string Source)
        {
            if (Source.StartsWith(Prefix, StringComparison.Ordinal))
            {
                string Name = Source.Substring(Prefix.Length);
                if (Name.Length > 0 && Name == Path.GetFileName(Name) && Name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                {
                    return Path.Combine(SceneGroup.GroupFolder, Name + ".bin");
                }
            }
            return null;
        }

        // The source a variant belongs to, without the group prefix. A source that is not a variant is its own base.
        internal static string GetVariantBase(string Source)
        {
            string Name = Source;
            if (Name.StartsWith(Prefix, StringComparison.Ordinal))
            {
                Name = Name.Substring(Prefix.Length);
            }
            int SeparatorIndex = Name.IndexOf(VariantSeparator, StringComparison.Ordinal);
            if (SeparatorIndex >= 0)
            {
                Name = Name.Substring(0, SeparatorIndex);
            }
            return Name;
        }

        // The variant's own name, or Original for the source it varies.
        internal static string GetVariantName(string Source)
        {
            int SeparatorIndex = Source.IndexOf(VariantSeparator, StringComparison.Ordinal);
            if (SeparatorIndex < 0)
            {
                return "Original";
            }
            return Source.Substring(SeparatorIndex + VariantSeparator.Length);
        }

        internal static string GetVariantSource(string Source, string VariantName)
        {
            return Prefix + GetVariantBase(Source) + VariantSeparator + VariantName;
        }

        internal static BuildResult Load(string Source)
        {
            BuildResult Group = new BuildResult();
            if (IsHouse(Source))
            {
                if (!AddHouse(Source, Group))
                {
                    throw new InvalidDataException("The house could not load its pieces.");
                }
            }
            else
            {
                string FileName = SourcePath(Source);
                if (FileName == null)
                {
                    throw new InvalidDataException("Unknown Catalog source.");
                }
                Group = StructureFile.ReadGroup(FileName, true);
                if (Group == null)
                {
                    throw new InvalidDataException("The Catalog group is empty or incomplete.");
                }
            }
            Dictionary<string, int> DicOccurrences = new Dictionary<string, int>();
            HashSet<Guid> Keys = new HashSet<Guid>();
            foreach (PlacedPiece Piece in Pieces(Group.AddBuilding, Group.AddFurniture))
            {
                string Role = "building/";
                if (Piece is FurnitureItem)
                {
                    Role = "furniture/";
                }
                Role += Label(Piece);
                if (IsHouse(Source))
                {
                    // Generated layouts have no authored IDs. Inserting a repeated wall should not renumber the others.
                    Role += FormattableString.Invariant($"/{Piece.Position.X:R}/{Piece.Position.Y:R}/{Piece.Position.Z:R}/{Piece.Angle:R}/{Piece.Floor}");
                }
                DicOccurrences.TryGetValue(Role, out int Count);
                DicOccurrences[Role] = Count + 1;
                if (Piece.CatalogMemberId == Guid.Empty)
                {
                    byte[] ArrayDigest = SHA256.HashData(Encoding.UTF8.GetBytes(Role + "/" + Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    Piece.CatalogMemberId = new Guid(ArrayDigest.AsSpan(0, 16));
                }
                if (!Keys.Add(Piece.CatalogMemberId))
                {
                    throw new InvalidDataException("Duplicate member in Catalog source.");
                }
            }
            return Group;
        }

        internal static List<PlacedPiece> Pieces(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            List<PlacedPiece> ListPieces = new List<PlacedPiece>(Buildings.Count + Furniture.Count);
            ListPieces.AddRange(Buildings);
            ListPieces.AddRange(Furniture);
            return ListPieces;
        }

        internal static void Add(BuildResult Group, PlacedPiece Piece)
        {
            if (Piece is FurnitureItem Furniture)
            {
                Group.AddFurniture.Add(Furniture);
            }
            else if (Piece is BuildingItem Building)
            {
                Group.AddBuilding.Add(Building);
            }
        }

        internal static PlacedPiece Clone(PlacedPiece Source)
        {
            PlacedPiece Copy = SceneGroup.CopyPiece(Source, new BuildResult());
            Copy.CatalogMemberId = Source.CatalogMemberId;
            return Copy;
        }

        internal static string Label(PlacedPiece Piece)
        {
            if (!string.IsNullOrEmpty(Piece.Interaction))
            {
                return Piece.Interaction;
            }
            if (!string.IsNullOrEmpty(Piece.Model))
            {
                return Path.GetFileNameWithoutExtension(Piece.Model);
            }
            if (Piece is BuildingItem Building)
            {
                return Building.Kind.ToString();
            }
            return ((FurnitureItem)Piece).Kind.ToString();
        }

        internal static bool SameRole(PlacedPiece Left, PlacedPiece Right)
        {
            return Left.GetType() == Right.GetType() && Label(Left) == Label(Right);
        }

        internal static void KeepGeneratedKeys(BuildResult Source, BuildResult Previous)
        {
            List<PlacedPiece> Old = Pieces(Previous.AddBuilding, Previous.AddFurniture);
            List<PlacedPiece> Moved = new List<PlacedPiece>();
            HashSet<Guid> Reserved = new HashSet<Guid>();
            foreach (PlacedPiece Member in Old)
            {
                Reserved.Add(Member.CatalogMemberId);
            }
            foreach (PlacedPiece Part in Pieces(Source.AddBuilding, Source.AddFurniture))
            {
                int Index = Old.FindIndex(Member => SameRole(Member, Part) && SamePose(Member, Part));
                if (Index >= 0)
                {
                    Part.CatalogMemberId = Old[Index].CatalogMemberId;
                    Old.RemoveAt(Index);
                }
                else
                {
                    Moved.Add(Part);
                }
            }
            foreach (PlacedPiece Part in Moved)
            {
                List<PlacedPiece> OldRole = Old.FindAll(Member => SameRole(Member, Part));
                if (OldRole.Count == 1 && !Moved.Exists(Other => Other != Part && SameRole(Other, Part)))
                {
                    Part.CatalogMemberId = OldRole[0].CatalogMemberId;
                }
                else
                {
                    // Reusing a vacated position creates a new member, even if its generated key belonged to the old one.
                    while (!Reserved.Add(Part.CatalogMemberId))
                    {
                        byte[] Digest = SHA256.HashData(Part.CatalogMemberId.ToByteArray());
                        Part.CatalogMemberId = new Guid(Digest.AsSpan(0, 16));
                    }
                }
            }
        }

        internal static bool SamePose(PlacedPiece Left, PlacedPiece Right)
        {
            return Left.Floor == Right.Floor && Vector3.DistanceSquared(Left.Position, Right.Position) < .0004f && Math.Abs(MathHelper.WrapAngle(Left.Angle - Right.Angle)) < .0005f;
        }

        internal static bool Same(PlacedPiece Left, PlacedPiece Right)
        {
            if (!SameRole(Left, Right) || !SamePose(Left, Right) || !(Left.Model == Right.Model || string.IsNullOrEmpty(Left.Model) && string.IsNullOrEmpty(Right.Model))
                || Left.Swatch != Right.Swatch || Left.Paint != Right.Paint || Left.Price != Right.Price || Left.ModelMeters != Right.ModelMeters || Left.ModelShift != Right.ModelShift
                || Left.Width != Right.Width || Left.Height != Right.Height || Left.Length != Right.Length || Left.Pitch != Right.Pitch || Left.Roll != Right.Roll)
            {
                return false;
            }
            if (Left is BuildingItem Building && Right is BuildingItem OtherBuilding)
            {
                return Building.Kind == OtherBuilding.Kind;
            }
            FurnitureItem A = (FurnitureItem)Left;
            FurnitureItem B = (FurnitureItem)Right;
            if (A.Kind != B.Kind || A.Upright != B.Upright)
            {
                return false;
            }
            int Count = 0;
            if (A.Brushes != null)
            {
                Count = A.Brushes.Count;
            }
            if (B.Brushes == null)
            {
                return Count == 0;
            }
            if (Count != B.Brushes.Count)
            {
                return false;
            }
            for (int C = 0; C < Count; C++)
            {
                if (A.Brushes[C].Planes.Count != B.Brushes[C].Planes.Count)
                {
                    return false;
                }
                for (int P = 0; P < A.Brushes[C].Planes.Count; P++)
                {
                    if (Vector4.DistanceSquared(A.Brushes[C].Planes[P], B.Brushes[C].Planes[P]) > .0004f)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // Preserve live references held by playtests, seats, doors and dungeon entrances.
        internal static void SetShape(PlacedPiece Live, PlacedPiece Shape)
        {
            Live.Body = Shape.Body;
            Live.Interaction = Shape.Interaction;
            Live.Model = Shape.Model;
            Live.ModelMeters = Shape.ModelMeters;
            Live.ModelShift = Shape.ModelShift;
            Live.Swatch = Shape.Swatch;
            Live.Paint = Shape.Paint;
            Live.Price = Shape.Price;
            if (Live is BuildingItem Building && Shape is BuildingItem Surface)
            {
                Building.Kind = Surface.Kind;
            }
            if (Live is FurnitureItem Furniture && Shape is FurnitureItem Fixture)
            {
                Furniture.Kind = Fixture.Kind;
                Furniture.Upright = Fixture.Upright;
                Furniture.CopyEmitter(Fixture);
                Furniture.Brushes = null;
                if (Fixture.Brushes != null)
                {
                    Furniture.Brushes = new List<ConvexBrush>();
                    foreach (ConvexBrush Brush in Fixture.Brushes)
                    {
                        Furniture.Brushes.Add(Brush.Clone());
                    }
                }
            }
            Live.Moved();
        }
    }
}
