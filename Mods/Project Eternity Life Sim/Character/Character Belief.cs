using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ChunkHop
    {
        public string Name;
        public MapInfo FromChunk;
        public Vector3 FromPosition;
        public MapInfo ToChunk;
        public Vector3 ToPosition;
        public bool IsOpen;

        public bool IsPortal
        {
            get
            {
                return Name != "Border";
            }
        }

        public ChunkHop Copy()
        {
            ChunkHop Clone = new ChunkHop();
            Clone.Name = Name;
            Clone.FromChunk = FromChunk;
            Clone.FromPosition = FromPosition;
            Clone.ToChunk = ToChunk;
            Clone.ToPosition = ToPosition;
            Clone.IsOpen = IsOpen;
            return Clone;
        }

        public bool Joins(MapInfo A, MapInfo B)
        {
            return (FromChunk == A && ToChunk == B) || (FromChunk == B && ToChunk == A);
        }

        public ChunkHop Reversed()
        {
            ChunkHop Hop = Copy();
            Hop.FromChunk = ToChunk;
            Hop.ToChunk = FromChunk;
            Hop.FromPosition = ToPosition;
            Hop.ToPosition = FromPosition;
            return Hop;
        }
    }

    public enum WorldMarkerKind { Object, Door, Window, Bridge, Blocker, Obstacle, }

    public class WorldMarker
    {
        public string Name;
        public string Tag;
        public Vector3 LocalPosition;
        public WorldMarkerKind Kind;
        public PassageState State;
        public string KeyName;
        public ChunkHop Link;
        public float CutRadius;
        public bool HasTraversal;
        public Traversal TraversalKind;
        public Vector3 TraversalEnd;

        public bool IsOpen
        {
            get
            {
                return Passage.LetsPeopleThrough(State);
            }
        
            set
            {
                if (value)
                {
                    State = PassageState.Open;
                }
                else if (State == PassageState.Open)
                {
                    State = PassageState.Closed;
                }
            }
        }
    }

    public class BelievedObject
    {
        public string Name;
        public string Tag;
        public FurnitureItem Furniture;
        public MapInfo Chunk;
        public Vector3 LocalPosition;
        public Vector3 ApproachPosition;
        public float Width;
        public float Length;
        public float Angle;
        public int Floor;
        public WorldMarkerKind Kind;
        public PassageState State;
        public string KeyName;
        public ChunkHop Hop;
        public float CutRadius;
        public bool HasTraversal;
        public Traversal TraversalKind;
        public Vector3 TraversalEnd;

        public bool IsOpen
        {
            get
            {
                return Passage.LetsPeopleThrough(State);
            }
        
            set
            {
                if (value)
                {
                    State = PassageState.Open;
                }
                else if (State == PassageState.Open)
                {
                    State = PassageState.Closed;
                }
            }
        }

        public void SetFurniture(MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition, Vector3 ApproachPosition)
        {
            Tag = Furniture.Interaction;
            this.Furniture = Furniture;
            this.Chunk = Chunk;
            this.LocalPosition = LocalPosition;
            this.ApproachPosition = ApproachPosition;
            Width = Furniture.Width;
            Length = Furniture.Length;
            Angle = Furniture.Angle;
            Floor = Furniture.Floor;
            Kind = WorldMarkerKind.Object;
            if (Furniture.Open)
            {
                State = PassageState.Open;
            }
            else
            {
                State = PassageState.Closed;
            }
        }
    }

    public static class LifeKnowledge
    {
        public static void SharePlacedFurniture(BuildingZone Zone, MapInfo Chunk, FurnitureItem Furniture, PlaySession Session)
        {
            if (Zone == null || Chunk == null || Furniture == null)
            {
                return;
            }

            Vector3 LocalPosition = ChunkOrigin.PieceToChunk(Chunk, Furniture, Furniture.Position);
            double WorldXAdjustment;

            if (Chunk.MapMapContainer == null)
            {
                WorldXAdjustment = 0d;
            }
            else
            {
                WorldXAdjustment = Chunk.MapMapContainer.OffsetX;
            }

            double WorldX = (WorldXAdjustment) + LocalPosition.X;
            double WorldYAdjustment;

            if (Chunk.MapMapContainer == null)
            {
                WorldYAdjustment = 0d;
            }
            else
            {
                WorldYAdjustment = Chunk.MapMapContainer.OffsetY;
            }

            double WorldY = (WorldYAdjustment) + LocalPosition.Y;
            if (!Zone.ContainsWorld(WorldX, WorldY))
            {
                return;
            }

            Vector3 ApproachPosition = ChunkOrigin.PieceToChunk(Chunk, Furniture, Furniture.Beside());
            HashSet<PlayerCharacter> Recipients = ZoneRecipients(Zone, Chunk, Session);

            foreach (PlayerCharacter ActiveRecipient in Recipients)
            {
                if (ActiveRecipient.AI.Belief != null)
                {
                    ActiveRecipient.AI.Belief.LearnFurniture(Chunk, Furniture, LocalPosition, ApproachPosition);
                }
            }
        }

        public static void ShareMovedFurniture(PlayerCharacter FurnitureMover, MapInfo OldChunk, Vector3 OldLocalPosition, MapInfo NewChunk, FurnitureItem Furniture, PlaySession Session)
        {
            if (OldChunk == null || NewChunk == null || Furniture == null)
            {
                return;
            }

            Vector3 NewLocalPosition = ChunkOrigin.PieceToChunk(NewChunk, Furniture, Furniture.Position);
            Vector3 ApproachPosition = ChunkOrigin.PieceToChunk(NewChunk, Furniture, Furniture.Beside());
            BuildingZone OldZone = BuildingZones.At(OldChunk, OldLocalPosition.X, OldLocalPosition.Y);
            BuildingZone NewZone = BuildingZones.At(NewChunk, NewLocalPosition.X, NewLocalPosition.Y);
            HashSet<PlayerCharacter> OldRecipients;
            if (OldZone == null)
            {
                OldRecipients = new HashSet<PlayerCharacter>();
            }
            else
            {
                OldRecipients = ZoneRecipients(OldZone, OldChunk, Session);
            }
            HashSet<PlayerCharacter> NewRecipients;
            if (NewZone == null)
            {
                NewRecipients = new HashSet<PlayerCharacter>();
            }
            else
            {
                NewRecipients = ZoneRecipients(NewZone, NewChunk, Session);
            }

            if (FurnitureMover != null)
            {
                OldRecipients.Add(FurnitureMover);
                NewRecipients.Add(FurnitureMover);
            }

            foreach (PlayerCharacter ActiveRecipient in OldRecipients)
            {
                if (ActiveRecipient.AI.Belief != null)
                {
                    ActiveRecipient.AI.Belief.ForgetFurniture(OldChunk, Furniture, OldLocalPosition);
                }
            }

            foreach (PlayerCharacter ActiveRecipient in NewRecipients)
            {
                if (ActiveRecipient.AI.Belief != null)
                {
                    ActiveRecipient.AI.Belief.LearnFurniture(NewChunk, Furniture, NewLocalPosition, ApproachPosition);
                }
            }
        }

        public static void ShareRemovedFurniture(BuildingZone Zone, MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition, PlaySession Session, PlayerCharacter FurnitureRemover = null)
        {
            if (Chunk == null || Furniture == null)
            {
                return;
            }

            HashSet<PlayerCharacter> Recipients;
            if (Zone == null)
            {
                Recipients = new HashSet<PlayerCharacter>();
            }
            else
            {
                Recipients = ZoneRecipients(Zone, Chunk, Session);
            }
            if (FurnitureRemover != null)
            {
                Recipients.Add(FurnitureRemover);
            }

            foreach (PlayerCharacter ActiveRecipient in Recipients)
            {
                if (ActiveRecipient.AI.Belief != null)
                {
                    ActiveRecipient.AI.Belief.ForgetFurniture(Chunk, Furniture, LocalPosition);
                }
            }
        }

        static HashSet<PlayerCharacter> ZoneRecipients(BuildingZone Zone, MapInfo Chunk, PlaySession Session)
        {
            HashSet<PlayerCharacter> Recipients = new HashSet<PlayerCharacter>();
            if (Zone == null)
            {
                return Recipients;
            }

            if (Session != null && !string.IsNullOrEmpty(Zone.OwnerId) && Zone.OwnerId == Session.HouseholdId)
            {
                foreach (PlayerCharacter ActiveCharacter in Session.Assigned)
                {
                    if (ActiveCharacter != null)
                    {
                        Recipients.Add(ActiveCharacter);
                    }
                }
            }

            if (Zone.Footprints.Count > 0)
            {
                foreach (ZoneFootprint ActiveFootprint in Zone.Footprints)
                {
                    MapInfo SelectedChunk;

                    if (ActiveFootprint == null)
                    {
                        SelectedChunk = null;
                    }
                    else
                    {
                        SelectedChunk = ActiveFootprint.Chunk;
                    }

                    AddResidentsInside(Zone, SelectedChunk, Recipients);
                }
            }
            else
            {
                AddResidentsInside(Zone, Chunk, Recipients);
            }

            return Recipients;
        }

        public static void ShareFurnitureState(PlayerCharacter FurnitureUser, MapInfo Chunk, FurnitureItem Furniture)
        {
            if (Chunk == null || Furniture == null)
            {
                return;
            }

            Vector3 LocalPosition = ChunkOrigin.PieceToChunk(Chunk, Furniture, Furniture.Position);
            BuildingZone Zone = BuildingZones.At(Chunk, LocalPosition.X, LocalPosition.Y);
            Vector3 ApproachPosition = ChunkOrigin.PieceToChunk(Chunk, Furniture, Furniture.Beside());
            HashSet<PlayerCharacter> Recipients = new HashSet<PlayerCharacter>();
            if (FurnitureUser != null)
            {
                Recipients.Add(FurnitureUser);
            }

            if (Zone != null && Zone.Footprints.Count > 0)
            {
                foreach (ZoneFootprint ActiveFootprint in Zone.Footprints)
                {
                    MapInfo SelectedChunk2;

                    if (ActiveFootprint == null)
                    {
                        SelectedChunk2 = null;
                    }
                    else
                    {
                        SelectedChunk2 = ActiveFootprint.Chunk;
                    }

                    AddResidentsInside(Zone, SelectedChunk2, Recipients);
                }
            }
            else if (Zone != null)
            {
                AddResidentsInside(Zone, Chunk, Recipients);
            }

            foreach (PlayerCharacter ActiveRecipient in Recipients)
            {
                if (ActiveRecipient.AI.Belief == null)
                {
                    continue;
                }

                if (ActiveRecipient == FurnitureUser)
                {
                    ActiveRecipient.AI.Belief.LearnFurniture(Chunk, Furniture, LocalPosition, ApproachPosition);
                }
                else
                {
                    ActiveRecipient.AI.Belief.UpdateFurnitureState(Chunk, Furniture, LocalPosition);
                }
            }
        }

        public static bool FurniturePresent(MapInfo Chunk, FurnitureItem Furniture)
        {
            bool CanObserveFurniture = Chunk != null && Furniture != null;

            if (CanObserveFurniture)
            {
                bool Contains2;
                if (Furniture.Structure == null)
                {
                    Contains2 = Chunk.LooseFurniture.Contains(Furniture);
                }
                else
                {
                    Contains2 = Furniture.Structure.Furniture.Contains(Furniture);
                }
            
                CanObserveFurniture = (Contains2);
            }

            return CanObserveFurniture;
        }

        public static Vector3 FurniturePosition(MapInfo Chunk, FurnitureItem Furniture, Vector3 Position)
        {
            if (Furniture.Structure == null || Chunk == null || Chunk.MapMapContainer == null)
            {
                return Position;
            }

            return new Vector3((float)(Furniture.Structure.OriginX + Position.X - Chunk.MapMapContainer.OffsetX), (float)(Furniture.Structure.OriginY + Position.Y - Chunk.MapMapContainer.OffsetY), Position.Z);
        }

        public static bool TakeKnownFood(PlayerCharacter FoodCollector, BelievedObject Source)
        {
            if (FoodCollector == null || Source == null || Source.Chunk == null || string.IsNullOrEmpty(Source.Tag))
            {
                return false;
            }

            if (FoodCollector.SharedMapContex == null || FoodCollector.SharedMapContex.CurrentMapInfo != Source.Chunk || Vector3.DistanceSquared(FoodCollector.Position,
                Source.LocalPosition) > LifeOrder.Reach * LifeOrder.Reach)
            {
                FoodCollector.Logs.AddLog("Could not take " + Source.Name + ": the remembered food is out of reach.");
                return false;
            }

            WorldMarker SourceMarker = null;
            foreach (WorldMarker ActiveMarker in Source.Chunk.ListMarker)
            {
                if (ActiveMarker.Name == Source.Name && ActiveMarker.LocalPosition == Source.LocalPosition && ActiveMarker.Tag == Source.Tag)
                {
                    SourceMarker = ActiveMarker;
                    break;
                }
            }

            if (SourceMarker == null)
            {
                if (FoodCollector.AI.Belief != null)
                {
                    FoodCollector.AI.Belief.ForgetObject(Source.Chunk, Source.Name, Source.LocalPosition);
                }
                FoodCollector.Logs.AddLog("Could not take " + Source.Name + ": the remembered food is no longer there.");
                return false;
            }

            SourceMarker.Tag = string.Empty;
            Source.Tag = string.Empty;

            foreach (PlayerCharacter ActiveCharacter in Source.Chunk.People)
            {
                if (ActiveCharacter == null || ActiveCharacter.AI.Belief == null || Vector3.Distance(ActiveCharacter.Position, Source.LocalPosition) > ActiveCharacter.AI.PerceptionRadius)
                {
                    continue;
                }

                ActiveCharacter.AI.Belief.ForgetObject(Source.Chunk, Source.Name, Source.LocalPosition);
            }

            if (FoodCollector.AI.Belief != null)
            {
                FoodCollector.AI.Belief.ForgetObject(Source.Chunk, Source.Name, Source.LocalPosition);
            }
            return true;
        }

        static void AddResidentsInside(BuildingZone Zone, MapInfo Chunk, HashSet<PlayerCharacter> Recipients)
        {
            if (Chunk == null || Chunk.People == null)
            {
                return;
            }

            double OffsetX;
            if (Chunk.MapMapContainer == null)
            {
                OffsetX = 0d;
            }
            else
            {
                OffsetX = Chunk.MapMapContainer.OffsetX;
            }
            double OffsetY;
            if (Chunk.MapMapContainer == null)
            {
                OffsetY = 0d;
            }
            else
            {
                OffsetY = Chunk.MapMapContainer.OffsetY;
            }
            foreach (PlayerCharacter ActiveCharacter in Chunk.People)
            {
                if (ActiveCharacter != null && Zone.ContainsWorld(OffsetX + ActiveCharacter.Position.X, OffsetY + ActiveCharacter.Position.Y))
                {
                    Recipients.Add(ActiveCharacter);
                }
            }
        }
    }

    [FirstUpdateMethods(nameof(Perceive), nameof(PerceiveFurniture), nameof(LearnVisibleFurniture))]
    public class CharacterBelief
    {
        public List<MapInfo> ListKnownArea;
        public List<ChunkHop> ListLink;
        public List<BelievedObject> ListObject;
        public readonly List<PlayerCharacter> ListVisibleCharacter;
        // Those of them who are farther than what the character notices in every case, as of the last look at them.
        private readonly List<PlayerCharacter> ListFarCharacter;
        readonly List<Structure> VisibleStructures;

        public CharacterBelief()
        {
            ListVisibleCharacter = new List<PlayerCharacter>();
            ListFarCharacter = new List<PlayerCharacter>();
            VisibleStructures = new List<Structure>();
            ListKnownArea = new List<MapInfo>();
            ListLink = new List<ChunkHop>();
            ListObject = new List<BelievedObject>();
        }

        public void LearnArea(MapInfo Area)
        {
            if (Area == null || ListKnownArea.Contains(Area))
            {
                return;
            }

            ListKnownArea.Add(Area);
        }

        public bool KnowsArea(MapInfo Area)
        {
            return ListKnownArea.Contains(Area);
        }

        public void LearnLink(ChunkHop Source)
        {
            if (Source == null)
            {
                return;
            }

            ChunkHop Known = FindKind(Source.FromChunk, Source.ToChunk, Source.IsPortal);
            if (Known == null)
            {
                ListLink.Add(Source.Copy());
                return;
            }

            Known.Name = Source.Name;
            if (Source.FromChunk == Known.FromChunk)
            {
                Known.FromPosition = Source.FromPosition;
            }
            else
            {
                Known.FromPosition = Source.ToPosition;
            }
            if (Source.FromChunk == Known.FromChunk)
            {
                Known.ToPosition = Source.ToPosition;
            }
            else
            {
                Known.ToPosition = Source.FromPosition;
            }
            if (Source.IsOpen)
            {
                Known.IsOpen = true;
            }
        }

        public void SetLinkOpen(MapInfo From, MapInfo To, bool IsOpen)
        {
            ChunkHop Known = FindStoredLink(From, To);
            if (Known != null)
            {
                Known.IsOpen = IsOpen;
            }
        }

        public ChunkHop OpenLink(MapInfo From, MapInfo To)
        {
            foreach (ChunkHop OpenLink in ListLink)
            {
                if (!OpenLink.IsOpen)
                {
                    continue;
                }

                if (OpenLink.FromChunk == From && OpenLink.ToChunk == To)
                {
                    return OpenLink;
                }

                if (OpenLink.FromChunk == To && OpenLink.ToChunk == From)
                {
                    return OpenLink.Reversed();
                }
            }

            return null;
        }

        public ChunkHop RouteLink(MapInfo From, MapInfo To)
        {
            ChunkHop Best = null;
            float BestCost = float.MaxValue;
            foreach (ChunkHop StoredLink in ListLink)
            {
                bool Forward = StoredLink.FromChunk == From && StoredLink.ToChunk == To;
                bool Backward = StoredLink.FromChunk == To && StoredLink.ToChunk == From;
                if (!Forward && !Backward)
                {
                    continue;
                }

                ChunkHop Link;
                if (Forward)
                {
                    Link = StoredLink;
                }
                else
                {
                    Link = StoredLink.Reversed();
                }
                if (Rejected(Link))
                {
                    continue;
                }

                float Cost;
                if (Link.IsPortal)
                {
                    Cost = InterMapMovementAlgorithm.PortalCost;
                }
                else
                {
                    Cost = 1f;
                }
                if (Cost < BestCost)
                {
                    Best = Link;
                    BestCost = Cost;
                }
            }

            return Best;
        }

        bool Rejected(ChunkHop Link)
        {
            foreach (BelievedObject OpeningBelief in ListObject)
            {
                if (OpeningBelief.Hop == null || !OpeningBelief.Hop.Joins(Link.FromChunk, Link.ToChunk))
                {
                    continue;
                }

                if (OpeningBelief.Kind != WorldMarkerKind.Door && OpeningBelief.Kind != WorldMarkerKind.Window)
                {
                    continue;
                }

                if (OpeningBelief.Hop.IsPortal != Link.IsPortal)
                {
                    continue;
                }

                return OpeningBelief.State == PassageState.Locked || !Link.IsOpen;
            }

            return !Link.IsOpen;
        }

        public void LearnThatItIsLocked(BelievedObject Door, ChunkHop Hop)
        {
            if (Door != null)
            {
                Door.State = PassageState.Locked;
            }

            ChunkHop Known = Hop;
            if (Door != null && Door.Hop != null)
            {
                Known = Door.Hop;
            }

            if (Known == null)
            {
                return;
            }

            SetLinkOpen(Known.FromChunk, Known.ToChunk, false);
            if (Door != null)
            {
                Door.Hop = FindStoredLink(Known.FromChunk, Known.ToChunk);
            }
        }

        public BelievedObject FindObject(string Name)
        {
            foreach (BelievedObject KnownObject in ListObject)
            {
                if (KnownObject.Name == Name)
                {
                    return KnownObject;
                }
            }

            return null;
        }

        public BelievedObject FindTagged(string Name)
        {
            BelievedObject ByName = FindObject(Name);
            if (ByName != null)
            {
                return ByName;
            }

            foreach (BelievedObject KnownObject in ListObject)
            {
                if (KnownObject.Tag == Name)
                {
                    return KnownObject;
                }
            }

            return null;
        }

        public void ForgetObject(MapInfo Chunk, string Name, Vector3 LocalPosition)
        {
            for (int O = ListObject.Count - 1; O >= 0; O--)
            {
                BelievedObject ActiveObject = ListObject[O];
                if (ActiveObject.Chunk == Chunk && ActiveObject.Name == Name && ActiveObject.LocalPosition == LocalPosition)
                {
                    ListObject.RemoveAt(O);
                }
            }
        }

        public void LearnFurniture(MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition, Vector3 ApproachPosition)
        {
            if (Chunk == null || Furniture == null || string.IsNullOrEmpty(Furniture.Interaction))
            {
                return;
            }

            string Name = FurnitureName(Chunk, Furniture, LocalPosition);
            BelievedObject Known = FindObject(Name);
            if (Known == null)
            {
                Known = new BelievedObject();
                ListObject.Add(Known);
            }

            Known.Name = Name;
            Known.SetFurniture(Chunk, Furniture, LocalPosition, ApproachPosition);
        }

        public void UpdateFurnitureState(MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition)
        {
            if (Chunk == null || Furniture == null || string.IsNullOrEmpty(Furniture.Interaction))
            {
                return;
            }

            BelievedObject Known = FindObject(FurnitureName(Chunk, Furniture, LocalPosition));
            if (Known != null)
            {
                if (Furniture.Open)
                {
                    Known.State = PassageState.Open;
                }
                else
                {
                    Known.State = PassageState.Closed;
                }
            }
        }

        public void ForgetFurniture(MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition)
        {
            if (Chunk == null || Furniture == null || string.IsNullOrEmpty(Furniture.Interaction))
            {
                return;
            }

            BelievedObject Known = FindObject(FurnitureName(Chunk, Furniture, LocalPosition));
            if (Known != null)
            {
                ListObject.Remove(Known);
            }
        }

        static string FurnitureName(MapInfo Chunk, FurnitureItem Furniture, Vector3 LocalPosition)
        {
            string AreaName;
            if (Chunk.MapMapContainer == null)
            {
                AreaName = string.Empty;
            }
            else
            {
                AreaName = Chunk.MapMapContainer.AreaName;
            }
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}:{1}:{2}:{3}:{4:R}:{5:R}:{6:R}", AreaName, Chunk.ChunkX, Chunk.ChunkZ, Furniture.Interaction, LocalPosition.X, LocalPosition.Y, LocalPosition.Z);
        }

        public MapInfo FindAreaNamed(string Name)
        {
            foreach (MapInfo Area in ListKnownArea)
            {
                if (Area.MapMapContainer != null && Area.MapMapContainer.AreaName == Name)
                {
                    return Area;
                }
            }

            return null;
        }

        public bool HasCategory(string Category)
        {
            foreach (MapInfo Area in ListKnownArea)
            {
                if (Area.MapMapContainer != null && Area.MapMapContainer.AreaName == Category)
                {
                    return true;
                }
            }

            foreach (BelievedObject KnownObject in ListObject)
            {
                if (KnownObject.Name == Category || KnownObject.Tag == Category)
                {
                    return true;
                }
            }

            return false;
        }

        public void Perceive(MapInfo Chunk, Vector3 ViewerPosition, float Radius, PlayerCharacter Viewer = null)
        {
            Perceive(Chunk, ViewerPosition, Radius, Viewer, true);
        }

        // LooksFar: false when those who are far, outside the dungeons, are only the ones seen at the last look at them.
        public void Perceive(MapInfo Chunk, Vector3 ViewerPosition, float Radius, PlayerCharacter Viewer, bool LooksFar)
        {
            if (Chunk == null)
            {
                return;
            }

            LearnArea(Chunk);
            PerceiveFurniture(Chunk, ViewerPosition, Radius);
            // In a dungeon people see each other from further, but not through its walls.
            DungeonPlace ViewerPlace = null;
            float PeopleRadius = Radius;
            if (Viewer != null)
            {
                ViewerPlace = WorldStream.DungeonPlaces.GetPlaceOf(Viewer);
                if (ViewerPlace != null)
                {
                    PeopleRadius = DungeonSight.GetRange();
                }
                else
                {
                    PeopleRadius = OutdoorSight.GetRange(Viewer, Radius);
                }
            }

            // A chunk border does not hide anyone: the viewer sees the people of the chunks its sight reaches, each where it stands in the viewer's frame.
            ListVisibleCharacter.Clear();
            if (LooksFar)
            {
                ListFarCharacter.Clear();
            }

            foreach (MapInfo NearChunk in ChunkCross.ChunksNear(Chunk, ViewerPosition, PeopleRadius))
            {
                if (NearChunk.People == null)
                {
                    continue;
                }

                foreach (PlayerCharacter ActiveCharacter in NearChunk.People)
                {
                    if (ActiveCharacter == null || ActiveCharacter == Viewer || ActiveCharacter.CurrentHP <= 0)
                    {
                        continue;
                    }

                    float Distance = Vector3.Distance(ViewerPosition, ChunkOrigin.Rebase(ActiveCharacter.Position, NearChunk, Chunk));
                    if (Distance > PeopleRadius)
                    {
                        continue;
                    }

                    if (ViewerPlace == null && Distance > Radius)
                    {
                        // The houses and the hills hide those who aren't right beside the viewer.
                        if (LooksFar && ConditionRules.SeesCreature(Viewer, ActiveCharacter))
                        {
                            ListFarCharacter.Add(ActiveCharacter);
                        }

                        if (!ListFarCharacter.Contains(ActiveCharacter))
                        {
                            continue;
                        }
                    }

                    if (ViewerPlace != null && !ViewerPlace.IsInSight(ArenaGround.GetWorldPosition(Chunk, ViewerPosition), ArenaGround.GetWorldPosition(NearChunk, ActiveCharacter.Position)))
                    {
                        continue;
                    }

                    ListVisibleCharacter.Add(ActiveCharacter);
                }
            }

            foreach (ChunkHop Link in Chunk.ListLink)
            {
                bool StartsHere = Link.FromChunk == Chunk && Vector3.Distance(ViewerPosition, Link.FromPosition) <= Radius;
                bool EndsHere = Link.ToChunk == Chunk && Vector3.Distance(ViewerPosition, Link.ToPosition) <= Radius;
                if (StartsHere || EndsHere)
                {
                    LearnLink(Link);
                }
            }

            foreach (WorldMarker Marker in Chunk.ListMarker)
            {
                if (Vector3.Distance(ViewerPosition, Marker.LocalPosition) > Radius)
                {
                    continue;
                }

                LearnObject(Chunk, Marker);
                if (Marker.Link != null)
                {
                    LearnLink(Marker.Link);
                    BelievedObject Known = FindObject(Marker.Name);
                    if (Known != null)
                    {
                        Known.Hop = FindStoredLink(Marker.Link.FromChunk, Marker.Link.ToChunk);
                    }

                    if (Marker.Kind == WorldMarkerKind.Door || Marker.Kind == WorldMarkerKind.Window)
                    {
                        RememberVisiblePassage(Known);
                    }
                    else
                    {
                        SetLinkOpen(Marker.Link.FromChunk, Marker.Link.ToChunk, Passage.LetsPeopleThrough(Marker.State));
                    }
                }
            }
        }

        void PerceiveFurniture(MapInfo Chunk, Vector3 ViewerPosition, float Radius)
        {
            for (int O = ListObject.Count - 1; O >= 0; O--)
            {
                BelievedObject Known = ListObject[O];
                if (Known.Furniture == null || Known.Chunk != Chunk || Vector3.DistanceSquared(ViewerPosition, Known.LocalPosition) > Radius * Radius)
                {
                    continue;
                }

                if (!LifeKnowledge.FurniturePresent(Chunk, Known.Furniture) || LifeKnowledge.FurniturePosition(Chunk, Known.Furniture, Known.Furniture.Position) != Known.LocalPosition)
                {
                    ListObject.RemoveAt(O);
                }
            }

            LearnVisibleFurniture(Chunk, Chunk.LooseFurniture, ViewerPosition, Radius);
            if (Chunk.Structures != null)
            {
                Vector2 Origin = StructureWorld.OriginOf(Chunk);
                VisibleStructures.Clear();
                Chunk.Structures.Overlapping(Origin.X + ViewerPosition.X - Radius, Origin.Y + ViewerPosition.Y - Radius, Origin.X + ViewerPosition.X + Radius, Origin.Y + ViewerPosition.Y + Radius, VisibleStructures);
                foreach (Structure ActiveStructure in VisibleStructures)
                {
                    LearnVisibleFurniture(Chunk, ActiveStructure.Furniture, ViewerPosition, Radius);
                }
            }
        }

        void LearnVisibleFurniture(MapInfo Chunk, IList<FurnitureItem> Furniture, Vector3 ViewerPosition, float Radius)
        {
            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                Vector3 Position = LifeKnowledge.FurniturePosition(Chunk, ActiveFurniture, ActiveFurniture.Position);
                if (Vector3.DistanceSquared(ViewerPosition, Position) <= Radius * Radius)
                {
                    LearnFurniture(Chunk, ActiveFurniture, Position, LifeKnowledge.FurniturePosition(Chunk, ActiveFurniture, ActiveFurniture.Beside()));
                }
            }
        }

        void RememberVisiblePassage(BelievedObject Known)
        {
            if (Known == null || Known.Hop == null)
            {
                return;
            }

            if (Known.State == PassageState.Open || Known.State == PassageState.Broken)
            {
                SetLinkOpen(Known.Hop.FromChunk, Known.Hop.ToChunk, true);
            }
            else if (Known.State == PassageState.Locked)
            {
                SetLinkOpen(Known.Hop.FromChunk, Known.Hop.ToChunk, false);
            }
        }

        void LearnObject(MapInfo Chunk, WorldMarker Marker)
        {
            BelievedObject Known = FindObject(Marker.Name);
            bool AlreadyKnown = Known != null;
            PassageState Believed;
            if (AlreadyKnown)
            {
                Believed = Known.State;
            }
            else
            {
                Believed = PassageState.Closed;
            }
            if (Known == null)
            {
                Known = new BelievedObject();
                ListObject.Add(Known);
            }

            Known.Name = Marker.Name;
            Known.Tag = Marker.Tag;
            Known.Chunk = Chunk;
            Known.LocalPosition = Marker.LocalPosition;
            Known.Kind = Marker.Kind;
            Known.KeyName = Marker.KeyName;
            Known.CutRadius = Marker.CutRadius;
            Known.HasTraversal = Marker.HasTraversal;
            Known.TraversalKind = Marker.TraversalKind;
            Known.TraversalEnd = Marker.TraversalEnd;
            if (Marker.Kind == WorldMarkerKind.Door || Marker.Kind == WorldMarkerKind.Window)
            {
                Known.State = Passage.AsSeen(Believed, Marker.State, AlreadyKnown);
            }
            else
            {
                Known.State = Marker.State;
            }
        }

        ChunkHop FindKind(MapInfo From, MapInfo To, bool Portal)
        {
            foreach (ChunkHop Link in ListLink)
            {
                bool Forward = Link.FromChunk == From && Link.ToChunk == To;
                bool Backward = Link.FromChunk == To && Link.ToChunk == From;
                if ((Forward || Backward) && Link.IsPortal == Portal)
                {
                    return Link;
                }
            }

            return null;
        }

        ChunkHop FindStoredLink(MapInfo From, MapInfo To)
        {
            foreach (ChunkHop Link in ListLink)
            {
                bool Forward = Link.FromChunk == From && Link.ToChunk == To;
                bool Backward = Link.FromChunk == To && Link.ToChunk == From;
                if (Forward || Backward)
                {
                    return Link;
                }
            }

            return null;
        }
    }
}
