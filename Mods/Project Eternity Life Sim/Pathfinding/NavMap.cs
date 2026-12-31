using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct Door
    {
        public bool IsClosed;
        public int TimeToOpen;
        public int TimeToClose;
        public bool CanBeLocked;
        public bool IsLocked;
        public bool RequireKeyName;
        public int TimeToUnlock;
        public int TimeToLock;
        public int HP;

        public Vector3 Position;

        public PassageState State
        {
            get
            {
                return Passage.Read(IsClosed, IsLocked, HP);
            }
        
            set
            {
                Passage.Apply(value, ref IsClosed, ref IsLocked, ref HP);
            }
        }

        public Door(bool IsClosed, int TimeToOpen, int TimeToClose, bool CanBeLocked, bool IsLocked, bool RequireKeyName, int TimeToUnlock, int TimeToLock, int HP, Vector3 Position)
        {
            this.IsClosed = IsClosed;
            this.TimeToOpen = TimeToOpen;
            this.TimeToClose = TimeToClose;
            this.CanBeLocked = CanBeLocked;
            this.IsLocked = IsLocked;
            this.RequireKeyName = RequireKeyName;
            this.TimeToUnlock = TimeToUnlock;
            this.TimeToLock = TimeToLock;
            this.HP = HP;
            this.Position = Position;
        }

        public static Door CreateDefaultDoor(Vector3 Position)
        {
            return new Door(true, 1, 1, false, false, false, 0, 0, 10, Position);
        }
    }

    public class Window
    {
        public bool IsClosed = true;
        public int TimeToOpen;
        public int TimeToClose;
        public bool CanBeLocked;
        public bool IsLocked;
        public bool RequireKeyName;
        public int TimeToUnlock;
        public int TimeToLock;
        public int HP = 10;

        public Vector3 Position;

        public PassageState State
        {
            get
            {
                return Passage.Read(IsClosed, IsLocked, HP);
            }
        
            set
            {
                Passage.Apply(value, ref IsClosed, ref IsLocked, ref HP);
            }
        }
    }

    public class Building
    {
        public Window[] ArrayWindow;
        public Door[] ArrayDoor;
        public PolygonMesh[] ArrayCollision;
    }

    public class Road
    {
        public string RoadName;
        public List<AITunnel> ListAITunnel;
    }

    /// <summary>
    /// Shared chunk state and spatial links. Character knowledge is stored separately.
    /// </summary>
    public class MapInfo
    {
        public Vector3[] ArrayExitPoint;
        public Vector3[] ArrayEntryPointIntoOtherMap;
        public MapContainer MapMapContainer;

        public float MovementCost;
        public MapInfo ParentTemp;
        public MapInfo HierarchicParent;

        internal List<MapInfo> ListConnectedMapByName;
        internal Dictionary<string, MapInfo> DicNeighbourByName;
        internal Dictionary<string, MapInfo> DicNestedMapByName;

        public List<ChunkHop> ListLink;
        public List<WorldMarker> ListMarker;
        public readonly List<FurnitureItem> LooseFurniture;
        internal readonly List<LifeSimStep> PrivateFurnitureUsers;
        public readonly List<BuildingItem> LooseBuildings;
        internal readonly List<DroppedWeapon> ListDroppedWeapon;
        // The weapons that fight on their own over the chunk.
        public readonly List<FreedWeapon> ListFreedWeapon;
        public readonly List<GatherNode> ResourceNodes;
        public List<BuildingZone> Zones;
        public readonly List<WaterVolume> Water;
        public WaterTracks Tracks;
        internal int EditorPropViews;
        public int ChunkX;
        public int ChunkZ;
        public GroundKind Kind;
        public bool HeaderReady;
        public bool BodyReady;
        internal long GroundBodyOffset;
        internal bool HasStoredExcavation;
        internal long PreparationStarted;
        public HeightField Heights;
        // What the ground brush painted over it. Null without any. Its revision goes up each time a stroke changes it.
        public GroundPaint Paint;
        public int PaintRevision;
        // The collision of Heights, built ahead of the player. Null while the simulation holds it, and far from the players.
        public PreparedGroundMesh GroundMesh;
        // The land this chunk is a share of, when it is not of the map.
        public OpenLandscape Landscape;
        public string GridPath = string.Empty;
        public string MeshPath = string.Empty;
        public List<MeshBand> Bands;
        public int ActiveBand = -1;
        internal WorldSlot TerrainSlot;
        public ForestRecipe Forest;
        public List<LandmarkHeader> Landmarks;
        public List<ScatterSpot> Scatter;
        internal TreelineCover Treeline;
        public readonly List<PlayerCharacter> People;
        public bool ViewReady;
        public Vector3[] MeshVertices;
        public int[] MeshIndices;
        public ProjectEternity.Core.Graphics.FbxModel MeshModel;
        public float MeshScale = 16f;
        public PhysicsManager Physics { get; internal set; }
        public StructureWorld Structures { get; internal set; }
        public LotWorld Lots { get; internal set; }

        public MapInfo(MapContainer MapMapContainer, Vector3[] ArrayExitPoint, Vector3[] ArrayEntryPointIntoOtherMap, PhysicsManager Physics = null)
        {
            PrivateFurnitureUsers = new List<LifeSimStep>();
            this.Physics = Physics;
            this.ArrayExitPoint = ArrayExitPoint;
            this.ArrayEntryPointIntoOtherMap = ArrayEntryPointIntoOtherMap;
            this.MapMapContainer = MapMapContainer;

            MovementCost = 1;
            ParentTemp = null;
            HierarchicParent = null;

            ListConnectedMapByName = new List<MapInfo>();
            DicNeighbourByName = new Dictionary<string, MapInfo>();
            DicNestedMapByName = new Dictionary<string, MapInfo>();
            ListLink = new List<ChunkHop>();
            ListMarker = new List<WorldMarker>();
            LooseFurniture = new List<FurnitureItem>();
            LooseBuildings = new List<BuildingItem>();
            ListDroppedWeapon = new List<DroppedWeapon>();
            ListFreedWeapon = new List<FreedWeapon>();
            ResourceNodes = new List<GatherNode>();
            Zones = new List<BuildingZone>();
            Water = new List<WaterVolume>();
            Tracks = new WaterTracks();
            Landmarks = new List<LandmarkHeader>();
            Bands = new List<MeshBand>();
            Scatter = new List<ScatterSpot>();
            Forest = new ForestRecipe();
            People = new List<PlayerCharacter>();
            if (MapMapContainer != null && MapMapContainer.ActiveMap is LifeSimMap Live)
            {
                if (Physics != null)
                {
                    this.Physics = Physics;
                }
                else
                {
                    this.Physics = Live.Physics;
                }
                Kind = GroundKind.Grid;
                LooseFurniture = Live.Furniture;
                LooseBuildings = Live.Buildings;

                Water = Live.Water;
                People = Live.ListCharacter;
                Structures = Live.Structures;
                Lots = Live.Lots;
            }
        }

        internal bool DropHeldWeapon(PlayerCharacter Holder, Weapon HeldWeapon)
        {
            if (Holder.SharedMapContex.CurrentMapInfo != this || !Holder.Combat.IsHoldingWeapon(HeldWeapon) || !WeaponGrip.CanLose(Holder, HeldWeapon))
            {
                return false;
            }

            AddDroppedWeapon(HeldWeapon, Holder.Position, Holder);
            Holder.Combat.RemoveHeldWeapon(HeldWeapon);
            return true;
        }

        // The weapon falls from Position, at the feet of a body, to what is under it. LastHolder: the character that lost the weapon.
        internal void AddDroppedWeapon(Weapon Weapon, Vector3 Position, PlayerCharacter LastHolder)
        {
            // The fall starts half a body higher, so that it starts above what the feet stand on.
            Vector3 Start = ChunkOrigin.ModelWorld(Position, ChunkOrigin.Shift(this)) + Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            if (TraversalSurfaces.Pick(new MapInfo[] { this }, new Ray(Start, Vector3.Down), 4096f, false, out ChunkSurfaceHit Ground))
            {
                Position.Z = Ground.LocalPosition.Y;
            }

            ListDroppedWeapon.Add(new DroppedWeapon(Weapon, Position, LastHolder));
            WorldStream.UpdateDroppedWeapons(this);
        }

        // Null when the weapon doesn't lie in this chunk.
        public DroppedWeapon GetDroppedWeapon(Weapon Weapon)
        {
            foreach (DroppedWeapon ActiveDrop in ListDroppedWeapon)
            {
                if (ActiveDrop.Weapon == Weapon)
                {
                    return ActiveDrop;
                }
            }

            return null;
        }

        // Takes the weapon off the ground when it lies in this chunk, as one of a spell that ends.
        public void RemoveDroppedWeapon(Weapon Weapon)
        {
            for (int D = ListDroppedWeapon.Count - 1; D >= 0; D--)
            {
                if (ListDroppedWeapon[D].Weapon == Weapon)
                {
                    ListDroppedWeapon.RemoveAt(D);
                    WorldStream.UpdateDroppedWeapons(this);
                }
            }
        }

        internal bool CanPickUpDroppedWeapon(PlayerCharacter Character, DroppedWeapon Drop)
        {
            if (!ListDroppedWeapon.Contains(Drop) || Character.Combat.IsRestrained())
            {
                return false;
            }

            return WeaponGrip.CountUsableHands(Character) >= Drop.Weapon.GetRequiredHandCount() && Character.Inventory.CanCarryAdditionalWeapon(Drop.Weapon);
        }

        internal bool PickUpDroppedWeapon(PlayerCharacter Character, DroppedWeapon Drop)
        {
            if (!CanPickUpDroppedWeapon(Character, Drop))
            {
                return false;
            }
            ListDroppedWeapon.Remove(Drop);
            WorldStream.UpdateDroppedWeapons(this);
            Character.Combat.PickUpHeldWeapon(Drop.Weapon);
            return true;
        }

        public PieceSelection SelectPieces(Vector3 LocalPosition)
        {
            if (MapMapContainer == null)
            {
                return new PieceSelection(this, null, null, LooseFurniture, LooseBuildings, LocalPosition);
            }

            double WorldX = MapMapContainer.OffsetX + LocalPosition.X;
            double WorldY = MapMapContainer.OffsetY + LocalPosition.Y;
            LotWorld LotRegistry;

            if (Lots != null)
            {
                LotRegistry = Lots;
            }
            else
            {
                LotRegistry = WorldStream.Lots;
            }
            StructureWorld StructureRegistry;

            if (Structures != null)
            {
                StructureRegistry = Structures;
            }
            else
            {
                StructureRegistry = WorldStream.Structures;
            }
            BuildingZone Lot;
            if (LotRegistry == null)
            {
                Lot = null;
            }
            else
            {
                Lot = LotRegistry.At(WorldX, WorldY);
            }
            if (Lot != null && StructureRegistry != null)
            {
                Structure Owner;

                if (Lot.Structure != null)
                {
                    Owner = Lot.Structure;
                }
                else
                {
                    Owner = StructureRegistry.Create(Lot, this);
                }
                Vector3 Point = new Vector3((float)(WorldX - Owner.OriginX), (float)(WorldY - Owner.OriginY), LocalPosition.Z);
                return new PieceSelection(this, Lot, Owner, Owner.Furniture, Owner.Buildings, Point);
            }

            return new PieceSelection(this, null, null, LooseFurniture, LooseBuildings, LocalPosition);
        }

        public bool HasNeighbour(string AreaName)
        {
            return DicNeighbourByName.ContainsKey(AreaName);
        }

        public sealed class PieceSelection
        {
            public readonly MapInfo Chunk;
            public readonly BuildingZone Lot;
            public readonly Structure Structure;
            public readonly IList<FurnitureItem> Furniture;
            public readonly IList<BuildingItem> Buildings;
            public readonly Vector3 Point;

            public Vector3 RenderShift
            {
                get
                {
                    if (Structure == null)
                    {
                        return ChunkOrigin.Near(Chunk);
                    }
                    else
                    {
                        return ChunkOrigin.Near(Structure.OriginX, Structure.OriginY);
                    }
                }
            }

            public PieceSelection(MapInfo Chunk, BuildingZone Lot, Structure Structure, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Point)
            {
                this.Chunk = Chunk;
                this.Lot = Lot;
                this.Structure = Structure;
                this.Furniture = Furniture;
                this.Buildings = Buildings;
                this.Point = Point;
            }

            public Vector3 ToChunk(Vector3 Position)
            {
                if (Structure == null || Chunk.MapMapContainer == null)
                {
                    return Position;
                }

                double WorldX = Structure.OriginX + Position.X;
                double WorldY = Structure.OriginY + Position.Y;
                return new Vector3((float)(WorldX - Chunk.MapMapContainer.OffsetX), (float)(WorldY - Chunk.MapMapContainer.OffsetY), Position.Z);
            }
        }

        public bool HasNested(string AreaName)
        {
            return DicNestedMapByName.ContainsKey(AreaName);
        }

        public void Adopt(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return;
            }

            MapInfo Previous;

            if (Who.Movement.ResidentChunk != null)
            {
                Previous = Who.Movement.ResidentChunk;
            }
            else
 if (Who.SharedMapContex == null)
                {
                    Previous = null;
                }
                else
                {
                    Previous = Who.SharedMapContex.CurrentMapInfo;
                }
            if (Previous != null && Previous != this && !ReferenceEquals(Previous.People, People))
            {
                Previous.Drop(Who);
            }

            if (!People.Contains(Who))
            {
                People.Add(Who);
            }

            Who.Movement.ResidentChunk = this;
            if (Who.SharedMapContex != null)
            {
                Who.SharedMapContex.CurrentMapInfo = this;
            }
        }

        public void Drop(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return;
            }

            Who.Orders.ReleaseFurnitureReservations();
            People.Remove(Who);

            if (Who.Movement.ResidentChunk == this)
            {
                Who.Movement.ResidentChunk = null;
            }
        }

        public void AddNeighbour(MapInfo MapToAdd)
        {
            if (!DicNeighbourByName.ContainsKey(MapToAdd.MapMapContainer.AreaName))
            {
                ListConnectedMapByName.Add(MapToAdd);
                DicNeighbourByName.Add(MapToAdd.MapMapContainer.AreaName, MapToAdd);
            }
        }

        public void AddNestedMap(MapInfo MapToAdd)
        {
            MapToAdd.HierarchicParent = this;

            if (!DicNestedMapByName.ContainsKey(MapToAdd.MapMapContainer.AreaName))
            {
                ListConnectedMapByName.Add(MapToAdd);
                DicNestedMapByName.Add(MapToAdd.MapMapContainer.AreaName, MapToAdd);
            }
        }

        public MapInfo FindOwnerMap(string LocationName)
        {
            if (DicNestedMapByName.ContainsKey(LocationName))
            {
                return this;
            }

            foreach (MapInfo ActiveNestedMap in DicNestedMapByName.Values)
            {
                MapInfo FoundNestedMap = ActiveNestedMap.FindOwnerMap(LocationName);

                if (FoundNestedMap != null)
                {
                    return FoundNestedMap;
                }
            }

            return null;
        }

        public override string ToString()
        {
            return MapMapContainer.ToString();
        }
    }

    /// <summary>
    /// Identifies a spatial area and optionally its loaded grid-map representation.
    /// </summary>
    public class MapContainer
    {
        public string AreaName;
        public string[] ArrayTag;

        public LifeSimMap ActiveMap;
        public long OffsetX;
        public long OffsetY;
        public long OffsetZ;
        public float SpanX;
        public float SpanY;

        public MapContainer(string AreaName, LifeSimMap ActiveMap)
        {
            this.AreaName = AreaName;
            this.ActiveMap = ActiveMap;
        }

        public override string ToString()
        {
            return AreaName;
        }
    }
}
