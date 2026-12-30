using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Advance))]
    public static class TownLife
    {
        public const float TownReach = TownBook.DefaultRadius;
        // Villagers get up around this hour, and tire so that most of them go to bed before midnight.
        const double WakingHour = 7d;
        const double TirednessPerHour = 4.5d;
        const int TirednessSpread = 15;

        public static TownBook Book;
        public static WorldSlot Slot;
        public static NavMapGameManager Game;
        // How far from every building of their town someone is away from it, and how near a player sees someone show up.
        private const float AwayMeters = 60f;
        private const float NearbyMeters = 40f;
        private const float DoorstepMeters = 2f;

        static readonly Dictionary<string, PlayerCharacter> Bodies;
        static readonly Dictionary<string, PlayerCharacter> Parked;

        static TownLife()
        {
            Bodies = new Dictionary<string, PlayerCharacter>();
            Parked = new Dictionary<string, PlayerCharacter>();
        }


        public static void Open(WorldSlot World, NavMapGameManager Manager)
        {
            Slot = World;
            Game = Manager;
            Bodies.Clear();
            Parked.Clear();
            if (World == null)
            {
                Book = new TownBook();
            }
            else
            {
                Book = TownBook.Load(World.GetReadPath(World.CitiesPath));
                bool HasNewJob = TavernLife.Seed(World, Book, WorldStream.Lots);
                HasNewJob |= GuardPosts.Seed(Book, WorldStream.Lots);
                if (HasNewJob)
                {
                    Save();
                }
            }
        }

        public static void Save()
        {
            if (Book == null || Slot == null || string.IsNullOrEmpty(Slot.Folder))
            {
                return;
            }

            Book.Save(Slot.CitiesPath);
        }

        public static void Advance(NavMapGameManager Manager, double Hours)
        {
            if (Book == null || Manager == null || Hours <= 0)
            {
                return;
            }

            bool[] ArrayWas = new bool[Book.People.Count];
            for (int P = 0; P < Book.People.Count; P++)
            {
                ArrayWas[P] = Book.People[P].Traveling;
            }

            NoteDeaths();
            Law.Advance(Hours);
            TownFavors.Advance(Hours);
            Companions.Advance(Hours);
            Dictionary<string, int> DicHome = Pantry();
            bool Arrived = Book.Step(Hours, DicHome);
            if (Book.Deliver(Hours, DicHome))
            {
                Arrived = true;
            }

            for (int P = 0; P < Book.People.Count; P++)
            {
                if (!ArrayWas[P])
                {
                    continue;
                }

                Catch(Manager, Book.People[P]);
            }

            if (Arrived)
            {
                Save();
            }
        }

        // Whoever dies in the world is written in the book, and never comes back.
        static void NoteDeaths()
        {
            foreach (PlayerCharacter AwakeResident in Bodies.Values)
            {
                TownPerson Resident = Book.Find(AwakeResident.TownPersonId);
                if (AwakeResident.Combat.Dead && Resident != null && !Resident.IsDead)
                {
                    Resident.IsDead = true;
                    Law.NoteDeath(Resident);
                }
            }
        }

        /// <summary>
        /// The player and anyone you are not filing in a town keep the ground around them open.
        /// A townsperson, including one on the road, does not, and neither does anyone who waits on a dungeon floor.
        /// </summary>
        public static bool KeepsChunk(NavMapGameManager Manager, PlayerCharacter Who)
        {
            if (Who == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(Who.TownPersonId) && !WorldStream.DungeonPlaces.IsDweller(Who))
            {
                return true;
            }

            return Held(Manager, Who);
        }

        public static void Wake(NavMapGameManager Manager, MapInfo Map)
        {
            if (Book == null || Manager == null || Map == null)
            {
                return;
            }

            for (int P = 0; P < Book.People.Count; P++)
            {
                TownPerson Person = Book.People[P];
                if (Person.IsDead || !InChunk(Person, Map))
                {
                    continue;
                }

                if (Bodies.ContainsKey(Person.Id))
                {
                    continue;
                }

                Enter(Manager, Map, Person);
            }
        }

        // Puts the body of a resident who sleeps back where the book left them.
        static void Enter(NavMapGameManager Manager, MapInfo Map, TownPerson Person)
        {
            PlayerCharacter Who = Attach(Manager, Map, Person);
            if (Who != null)
            {
                Settle(Who, Map, Person);
                if (Person.Traveling)
                {
                    Who.CityId = -1;
                }
                else
                {
                    Who.CityId = Person.Town;
                }
            }
        }

        // Someone who lives on past the chunks that are open around the players.
        public static void WakeDistantResident(NavMapGameManager Manager, TownPerson Resident)
        {
            MapInfo Home = ChunkCross.At(Resident.X, Resident.Z);
            if (Home != null && !Resident.IsDead && !IsAwake(Resident))
            {
                Manager.OpenDistantMap(Home);
                Enter(Manager, Home, Resident);
            }
        }

        // Those who are now too far from the players. The ones in the chunks open around the players stay.
        public static void ParkDistantResidents(NavMapGameManager Manager)
        {
            foreach (PlayerCharacter AwakeResident in GetAwakeResidents())
            {
                TownPerson Resident = Book.Find(AwakeResident.TownPersonId);
                if (Resident != null && !WorldStream.DistantResidents.IsNear(Resident) && !Held(Manager, AwakeResident) && Manager.DistantMaps.Contains(AwakeResident.SharedMapContex.CurrentMapInfo))
                {
                    Park(AwakeResident, true);
                }
            }
        }

        public static List<PlayerCharacter> GetAwakeResidents()
        {
            return new List<PlayerCharacter>(Bodies.Values);
        }

        public static bool IsAwake(TownPerson Resident)
        {
            return Bodies.ContainsKey(Resident.Id);
        }

        // Null for someone who isn't in the world now.
        public static PlayerCharacter FindBody(string PersonId)
        {
            PlayerCharacter Body;
            Bodies.TryGetValue(PersonId, out Body);
            return Body;
        }

        // Place: in the world, with the height of the feet as Y.
        public static void PlaceResident(NavMapGameManager Manager, TownPerson Resident, Vector3 Place)
        {
            Resident.X = Place.X;
            Resident.Z = Place.Z;
            Resident.StandingHeight = Place.Y;
            MapInfo Chunk = ChunkCross.At(Place.X, Place.Z);
            if (!Awake(Manager, Chunk))
            {
                return;
            }

            PlayerCharacter Body = FindBody(Resident.Id);
            if (Body == null)
            {
                Enter(Manager, Chunk, Resident);
            }
            else
            {
                Body.Orders.EndAllOrders();
                Settle(Body, Chunk, Resident);
            }
        }

        // Where the resident is in the world, seen from above.
        public static Vector2 GetPlace(TownPerson Resident)
        {
            PlayerCharacter Body;
            float X;
            float Z;
            if (Bodies.TryGetValue(Resident.Id, out Body) && WorldOf(Body, out X, out Z))
            {
                return new Vector2(X, Z);
            }

            return new Vector2(Resident.X, Resident.Z);
        }

        // Those near enough to the players to live on in a chunk that closes keep their body.
        public static void Stow(NavMapGameManager Manager, MapInfo Map)
        {
            if (Book == null || Map == null || Map.MapMapContainer == null)
            {
                return;
            }

            if (Map.People == null)
            {
                return;
            }

            for (int P = Map.People.Count - 1; P >= 0; P--)
            {
                PlayerCharacter Who = Map.People[P];
                if (Who == null || string.IsNullOrEmpty(Who.TownPersonId) || Held(Manager, Who))
                {
                    continue;
                }

                TownPerson Resident = Book.Find(Who.TownPersonId);
                if (Resident != null && WorldStream.DistantResidents.IsNear(Resident))
                {
                    continue;
                }

                Park(Who, true);
            }
        }

        static void Catch(NavMapGameManager Manager, TownPerson Person)
        {
            if (Person == null)
            {
                return;
            }

            PlayerCharacter Who;
            if (!Bodies.TryGetValue(Person.Id, out Who) || Who == null)
            {
                return;
            }

            if (Held(Manager, Who))
            {
                Place(Manager, Person);
                return;
            }

            MapInfo Here;
            if (Who.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Who.SharedMapContex.CurrentMapInfo;
            }
            MapInfo Info = ChunkCross.At(Person.X, Person.Z);
            if (Info == null && InChunk(Person, Here))
            {
                Info = Here;
            }

            bool LivesOnFarAway = Info != null && Info.BodyReady && WorldStream.DistantResidents.IsNear(Person);
            if (!LivesOnFarAway && !Awake(Manager, Info))
            {
                Park(Who, false);
                return;
            }

            Settle(Who, Info, Person);
            if (Person.Traveling)
            {
                Who.CityId = -1;
            }
            else
            {
                Who.CityId = Person.Town;
            }
        }

        static bool Awake(NavMapGameManager Manager, MapInfo Info)
        {
            IList<MapInfo> ListOpen;
            if (Manager == null)
            {
                ListOpen = null;
            }
            else
            {
                ListOpen = Manager.UpdatedMaps;
            }
            if (Info == null || ListOpen == null)
            {
                return false;
            }

            for (int O = 0; O < ListOpen.Count; O++)
            {
                if (ListOpen[O] == Info)
                {
                    return true;
                }
            }

            return false;
        }

        // Nobody sees them anymore: whoever followed someone away from their town is at their own door by the time they are seen again.
        static void BringHome(PlayerCharacter Who)
        {
            TownPerson Resident = Book.Find(Who.TownPersonId);
            if (!Who.Agreement.HasFollowed || Who.Agreement.IsBoundToAnything() || Resident == null || Resident.Traveling || Resident.HomeLotId == 0 || IsInTown(Resident))
            {
                return;
            }

            BuildingZone Home = WorldStream.Lots.Find(Resident.HomeLotId);
            if (Home == null)
            {
                return;
            }

            Vector2 Door = new Vector2(Home.Door.X, Home.Door.Y);
            Vector2 Doorstep = new Vector2(Convert.ToSingle(Home.OriginX), Convert.ToSingle(Home.OriginY)) + Door + Vector2.Normalize(Door) * PracticeMath.UnitsPerMeter * DoorstepMeters;
            if (IsNearPlayer(Doorstep))
            {
                return;
            }

            Who.Agreement.HasFollowed = false;
            Resident.X = Doorstep.X;
            Resident.Z = Doorstep.Y;
            Resident.StandingHeight = float.NaN;
        }

        static bool IsInTown(TownPerson Resident)
        {
            foreach (BuildingZone ActiveBuilding in WorldStream.Lots.Lots)
            {
                Vector2 Building = new Vector2(Convert.ToSingle(ActiveBuilding.OriginX), Convert.ToSingle(ActiveBuilding.OriginY));
                if (ActiveBuilding.Town == Resident.Town && Vector2.Distance(new Vector2(Resident.X, Resident.Z), Building) <= AwayMeters * PracticeMath.UnitsPerMeter)
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsNearPlayer(Vector2 Place)
        {
            foreach (PlayerCharacter LedCharacter in GuardRules.GetPlayerCharacters())
            {
                Vector3 Corner = ChunkOrigin.Shift(LedCharacter.SharedMapContex.CurrentMapInfo);
                Vector2 Here = new Vector2(LedCharacter.Position.X + Corner.X, LedCharacter.Position.Y + Corner.Z);
                if (Vector2.Distance(Here, Place) <= NearbyMeters * PracticeMath.UnitsPerMeter)
                {
                    return true;
                }
            }

            return false;
        }

        static void Park(PlayerCharacter Who, bool WriteBack)
        {
            if (Who == null || string.IsNullOrEmpty(Who.TownPersonId))
            {
                return;
            }

            if (WriteBack)
            {
                Remember(Who);
                BringHome(Who);
            }

            MapInfo Map;
            if (Who.SharedMapContex == null)
            {
                Map = null;
            }
            else
            {
                Map = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Map != null)
            {
                Map.Drop(Who);
            }

            Bodies.Remove(Who.TownPersonId);
            Parked[Who.TownPersonId] = Who;
        }

        public static void Capture()
        {
            if (Slot != null)
            {
                Capture(Slot);
            }
        }

        internal static void Capture(WorldSlot Destination)
        {
            if (Book == null)
            {
                return;
            }

            foreach (PlayerCharacter RememberedCharacter in Bodies.Values)
            {
                Remember(RememberedCharacter);
            }

            foreach (PlayerCharacter KnownPerson in GetKnownPeople())
            {
                Book.Bonds.Remember(KnownPerson);
            }

            Book.Save(Destination.CitiesPath);
        }

        // The residents seen since the world opened and the characters of the household.
        static List<PlayerCharacter> GetKnownPeople()
        {
            List<PlayerCharacter> ListKnownPerson = new List<PlayerCharacter>();
            ListKnownPerson.AddRange(Bodies.Values);
            ListKnownPerson.AddRange(Parked.Values);
            foreach (PartyMember Member in Game.Home.Party.Roster)
            {
                if (Member.Body != null && !ListKnownPerson.Contains(Member.Body))
                {
                    ListKnownPerson.Add(Member.Body);
                }
            }

            return ListKnownPerson;
        }

        // Gives someone who just entered the world the friendships they had with those already in it, and the other way around.
        public static void RestoreBonds(PlayerCharacter Newcomer)
        {
            if (Book.Bonds.IsEmpty())
            {
                return;
            }

            foreach (PlayerCharacter KnownPerson in GetKnownPeople())
            {
                if (KnownPerson != Newcomer)
                {
                    Book.Bonds.Restore(Newcomer, KnownPerson);
                    Book.Bonds.Restore(KnownPerson, Newcomer);
                }
            }
        }

        // Before the world is read again, which may give back an earlier save, someone who stays in it leaves to the book what it keeps and forgets the bodies
        // that go. The world is already captured.
        public static void LeaveBondsToBook(PlayerCharacter KeptPerson, List<PlayerCharacter> ListKeptPerson)
        {
            bool HasKey = WorldLogic.GetPersonKey(KeptPerson).Length > 0;
            foreach (PlayerCharacter OtherPerson in new List<PlayerCharacter>(KeptPerson.DicRelationshipByCharacter.Keys))
            {
                if (!ListKeptPerson.Contains(OtherPerson) || (HasKey && WorldLogic.GetPersonKey(OtherPerson).Length > 0))
                {
                    KeptPerson.DicRelationshipByCharacter.Remove(OtherPerson);
                }
            }
        }

        // The body leaves the world for good, and another one takes its place under the same key. Everyone's feelings about it wait in the book.
        static void ForgetBody(PlayerCharacter ReplacedBody)
        {
            Book.Bonds.Remember(ReplacedBody);
            foreach (PlayerCharacter KnownPerson in GetKnownPeople())
            {
                Book.Bonds.Remember(KnownPerson);
                KnownPerson.DicRelationshipByCharacter.Remove(ReplacedBody);
            }
        }

        // The household did something for a town or a group, or against it. Its characters hear of it when that changes how they are seen.
        // The town the character stands in, or -1.
        public static int GetTownAround(PlayerCharacter Person)
        {
            float X;
            float Z;
            if (Book == null || !WorldOf(Person, out X, out Z))
            {
                return -1;
            }

            return Book.At(X, Z);
        }

        // Tells it to the player who follows the character.
        public static void ShowMessage(PlayerCharacter Person, string Message)
        {
            foreach (PlayerOverseer LocalPlayer in Game.ListLocalPlayer)
            {
                if (LocalPlayer.Session.InformationCharacter == Person)
                {
                    LocalPlayer.ShowMessage(Message);
                }
            }
        }

        // Tells it to every player, and to the character each one follows.
        public static void TellPlayers(string News)
        {
            foreach (PlayerOverseer LocalPlayer in Game.ListLocalPlayer)
            {
                LocalPlayer.ShowMessage(News);
                PlayerCharacter InformedCharacter = LocalPlayer.Session.InformationCharacter;
                if (InformedCharacter != null)
                {
                    InformedCharacter.Logs.AddLog(News);
                }
            }
        }

        public static void ReceiveDeed(string GroupName, ReputationDeeds Deed)
        {
            ReputationScore Score = Book.Reputations.GetScore(GroupName);
            ReputationTier.Tiers EarlierTier = Score.GetTier();
            Score.ReceiveDeed(Deed);
            Book.Reputations.Revision++;
            if (Score.GetTier() == EarlierTier)
            {
                return;
            }

            TellPlayers("Reputation with " + GroupName + ": " + Score.GetLabel() + ".");
        }

        public static bool PlaceSaved(NavMapGameManager Manager, PlayerCharacter Who)
        {
            if (Book == null || Manager == null || Who == null || string.IsNullOrEmpty(Who.TownPersonId))
            {
                return false;
            }

            TownPerson Person = Book.Find(Who.TownPersonId);
            if (Person == null)
            {
                string TownKey = WorldLogic.GetPersonKey(Who);
                Who.TownPersonId = string.Empty;
                Who.CityId = -1;
                Book.Bonds.ChangeKey(TownKey, WorldLogic.GetPersonKey(Who));
                return false;
            }

            if (Bodies.TryGetValue(Person.Id, out PlayerCharacter Current) && Current != Who)
            {
                if (!AttachSavedCharacter(Manager, Who))
                {
                    return false;
                }
            }
            Bodies[Person.Id] = Who;
            Parked.Remove(Person.Id);
            if (Person.Traveling)
            {
                Who.CityId = -1;
            }
            else
            {
                Who.CityId = Person.Town;
            }
            if (Who.SharedMapContex != null)
            {
                Who.SharedMapContex.RootMapContainer = Manager;
            }

            Place(Manager, Person);
            return true;
        }

        public static void Collect(NavMapGameManager Manager)
        {
            if (Book == null || Manager == null || Manager.UpdatedMaps == null || Book.Towns.Count == 0)
            {
                return;
            }

            for (int U = 0; U < Manager.UpdatedMaps.Count; U++)
            {
                MapInfo Info = Manager.UpdatedMaps[U];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Info.People.Count; P++)
                {
                    PlayerCharacter Who = Info.People[P];
                    if (Who == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(Who.TownPersonId) && Book.Find(Who.TownPersonId) != null)
                    {
                        continue;
                    }

                    FileStanding(Who);
                }
            }
        }

        internal static bool AttachSavedCharacter(NavMapGameManager Manager, PlayerCharacter Character)
        {
            string Id = Character.TownPersonId;
            if (Book == null || string.IsNullOrEmpty(Id) || Book.Find(Id) == null)
            {
                return true;
            }
            if (Bodies.TryGetValue(Id, out PlayerCharacter Resident))
            {
                if (Resident.CharacterSaveId != Guid.Empty || !string.IsNullOrEmpty(Resident.PartyId) || Held(Manager, Resident) || Resident.Combat.CombatEncounter != null)
                {
                    return false;
                }
                ForgetBody(Resident);
                MapInfo Map = Resident.SharedMapContex.CurrentMapInfo;
                if (Map != null)
                {
                    Map.Drop(Resident);
                    if (Map.Physics != null)
                    {
                        Map.Physics.Release(Resident);
                    }
                }
            }
            Parked.Remove(Id);
            Bodies[Id] = Character;
            return true;
        }

        internal static PlayerCharacter BodyForPlacement(NavMapGameManager Manager, TownPerson Resident)
        {
            if (Bodies.TryGetValue(Resident.Id, out PlayerCharacter Standing))
            {
                return Standing;
            }
            return Place(Manager, Resident);
        }

        internal static bool CanPlace(PlayerCharacter Person)
        {
            return Person != null && Person.SharedMapContex.User == null && Person.Combat.CombatEncounter == null && !Person.Life.Away.Busy && !Held(Game, Person);
        }

        internal static bool PlaceAt(NavMapGameManager Manager, TownPerson Resident, PlayerCharacter Person, Vector3 Point)
        {
            int X = Convert.ToInt32(Math.Floor(Point.X / Slot.ChunkSize));
            int Z = Convert.ToInt32(Math.Floor(Point.Y / Slot.ChunkSize));
            MapInfo Destination = WorldStream.ChunkAt(X, Z, true);
            if (Destination == null || Destination.Kind == GroundKind.None)
            {
                return false;
            }
            Manager.AwakeMap(Destination);
            Person.Orders.EndAllOrders();
            Resident.Template = Person.RelativePath;
            ReturnPlacement(Destination, Person, Resident, Point);
            return true;
        }

        internal static void ReturnPlacement(MapInfo Home, PlayerCharacter Person, TownPerson Resident, Vector3 Point)
        {
            Parked.Remove(Resident.Id);
            Bodies[Resident.Id] = Person;
            Home.Adopt(Person);
            Person.Movement.SetPosition(new Vector3(Point.X - OffsetX(Home), Point.Y - OffsetY(Home), Point.Z));
            Resident.X = Point.X;
            Resident.Z = Point.Y;
            Resident.StandingHeight = Point.Z;
        }

        internal static bool WithdrawPlacement(TownPerson Resident)
        {
            PlayerCharacter Person;
            if (!Bodies.TryGetValue(Resident.Id, out Person) && !Parked.TryGetValue(Resident.Id, out Person))
            {
                return false;
            }
            if (!CanPlace(Person) || Resident.Traveling || !string.IsNullOrEmpty(Person.PartyId) || Person.CharacterSaveId != Guid.Empty)
            {
                return false;
            }
            Person.Orders.EndAllOrders();
            MapInfo Here = Person.Movement.ResidentChunk;
            if (Here != null)
            {
                Here.Drop(Person);
            }
            if (Person.Movement.BodyPhysics != null)
            {
                Person.Movement.BodyPhysics.Release(Person);
            }
            Parked.Remove(Resident.Id);
            Bodies.Remove(Resident.Id);
            Book.People.Remove(Resident);
            return true;
        }

        public static void FileStanding(PlayerCharacter Who)
        {
            if (Book == null || Who == null || Book.Towns.Count == 0)
            {
                return;
            }

            float X;
            float Z;
            if (!WorldOf(Who, out X, out Z))
            {
                return;
            }

            int Town = Book.At(X, Z);
            if (Town < 0)
            {
                return;
            }

            if (!string.IsNullOrEmpty(Who.TownPersonId) && Book.Find(Who.TownPersonId) != null)
            {
                if (!Book.MoveTo(Who.TownPersonId, Town, X, Z))
                {
                    return;
                }
            }
            else
            {
                TownPerson Person = Book.Admit(Who.Name, Town, X, Z);
                if (Person == null)
                {
                    return;
                }

                string EarlierKey = WorldLogic.GetPersonKey(Who);
                Who.TownPersonId = Person.Id;
                Book.Bonds.ChangeKey(EarlierKey, WorldLogic.GetPersonKey(Who));
                Bodies[Person.Id] = Who;
            }

            Who.CityId = Town;
            Save();
        }

        public static PlayerCharacter Possess(NavMapGameManager Manager, string Id)
        {
            if (Book == null || Manager == null)
            {
                return null;
            }

            TownPerson Person = Book.Find(Id);
            if (Person == null || !Person.Playable)
            {
                return null;
            }

            return Place(Manager, Person);
        }

        public static void Gather(PlayerCharacter Who)
        {
            if (Book == null || Who == null || Who.CityId < 0)
            {
                return;
            }

            Book.Gather(Who.CityId, Who.Life, Pantry());
            Save();
        }

        public static bool Send(string Id, int Destination, string Item, int Count)
        {
            if (Book == null || !Book.Carry(Id, Destination, Item, Count, Pantry()))
            {
                return false;
            }

            Sync(Id);
            Save();
            return true;
        }

        public static bool Post(int From, int Destination, string Item, int Count)
        {
            if (Book == null || !Book.SendParcel(From, Destination, Item, Count, Pantry()))
            {
                return false;
            }

            Save();
            return true;
        }

        public static Dictionary<string, int> Pile(PlayerCharacter Who, Dictionary<string, int> Home)
        {
            if (Book == null || Who == null || Who.CityId < 0)
            {
                return Home;
            }

            return Book.Pile(Who.CityId, Home);
        }

        public static bool Riding(PlayerCharacter Who)
        {
            if (Book == null || Who == null || string.IsNullOrEmpty(Who.TownPersonId))
            {
                return false;
            }

            TownPerson Person = Book.Find(Who.TownPersonId);
            return Person != null && Person.Traveling;
        }

        static PlayerCharacter Place(NavMapGameManager Manager, TownPerson Person)
        {
            if (Person == null || Slot == null)
            {
                return null;
            }

            float Size;
            if (Slot.ChunkSize > 1f)
            {
                Size = Slot.ChunkSize;
            }
            else
            {
                Size = WorldSlot.DefaultChunkSize;
            }
            int ChunkX = (int)Math.Floor(Person.X / Size);
            int ChunkZ = (int)Math.Floor(Person.Z / Size);
            MapInfo Info = WorldStream.ChunkAt(ChunkX, ChunkZ, true);
            if (Info == null)
            {
                return null;
            }

            Manager.AwakeMap(Info);
            PlayerCharacter Who;
            if (!Bodies.TryGetValue(Person.Id, out Who))
            {
                Who = Attach(Manager, Info, Person);
            }

            if (Who == null)
            {
                return null;
            }

            Settle(Who, Info, Person);
            if (Person.Traveling)
            {
                Who.CityId = -1;
            }
            else
            {
                Who.CityId = Person.Town;
            }
            return Who;
        }

        static PlayerCharacter Attach(NavMapGameManager Manager, MapInfo Info, TownPerson Person)
        {
            LifeSimMap Map;
            if (Info.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Info.MapMapContainer.ActiveMap as LifeSimMap;
            }
            PlayerCharacter Who;
            bool EntersWorld = !Parked.TryGetValue(Person.Id, out Who);
            if (EntersWorld)
            {
                if (!string.IsNullOrEmpty(Person.Template) && File.Exists(Path.Combine("Content", "Life Sim", "Characters", Person.Template + ".pec")))
                {
                    Who = new PlayerCharacter(Person.Template, Manager.Content, Manager, Info);
                    Who.Name = Person.Name;
                }
                else if (TavernLife.HasTemplate(Person))
                {
                    Who = new PlayerCharacter(Person.Name, Manager.Content, Manager, Info);
                }
                else
                {
                    // The stand-in is prepared for a fight as a monster: the resident takes the side of the residents made from a character instead.
                    Who = Spellcast.Unlisted(Person.Name);
                    Who.Combat.Side = SkirmishSide.Hero;
                }

                Who.TownPersonId = Person.Id;
                if (Who.SharedMapContex != null)
                {
                    Who.SharedMapContex.RootMapContainer = Manager;
                    Who.SharedMapContex.CurrentMapInfo = Info;
                }

                float LocalX = Person.X - OffsetX(Info);
                float LocalY = Person.Z - OffsetY(Info);
                Vector3 FeetAt = new Vector3(LocalX, LocalY, Feet(Info, Person, LocalX, LocalY));
                if (Map != null)
                {
                    Map.SpawnCharacter(Who, 0, FeetAt);
                }
                else
                {
                    Who.Movement.SetPosition(FeetAt);
                    Who.AI.AIControlled = true;
                    Who.Movement.Body.CanJump = true;
                    Who.Movement.Body.CanWallRun = true;
                    Who.AI.SeedBelief();
                    Who.Init();
                    Info.Adopt(Who);
                }
                if (Person.SavedInventory != null && Person.SavedInventory.Length > 0)
                {
                    using MemoryStream Stream = new MemoryStream(Person.SavedInventory, false);
                    using BinaryReader Reader = new BinaryReader(Stream);
                    CharacterSave.ReadInventory(Reader, Who, Manager.Content);
                }
                PocketMoney.Earn(Person, Who);
            }
            else
            {
                Parked.Remove(Person.Id);
                if (Who.SharedMapContex != null)
                {
                    Who.SharedMapContex.RootMapContainer = Manager;
                    Who.SharedMapContex.CurrentMapInfo = Info;
                }

                Info.Adopt(Who);
            }

            Bodies[Person.Id] = Who;
            if (EntersWorld)
            {
                RestoreBonds(Who);
                if (VillagerTemplates.IsVillager(Person))
                {
                    GiveNeedsOfTheDay(Who);
                }
            }

            return Who;
        }

        // She already wants something, not the same thing as her neighbors, and is as tired as the hour is late.
        static void GiveNeedsOfTheDay(PlayerCharacter Villager)
        {
            Villager.Hunger = RandomHelper.Next(Motives.Full);
            Villager.Hygiene = RandomHelper.Next(Motives.Full);
            Villager.Social = RandomHelper.Next(Motives.Full);
            Villager.Comfort = RandomHelper.Next(Motives.Full);
            Villager.Bladder = RandomHelper.Next(Motives.Full);
            Villager.Fun = RandomHelper.Next(Motives.Full);
            double HoursAwake = (WorkSchedule.GetHour(Villager) - WakingHour + 24d) % 24d;
            Villager.Sleep = Math.Min(Motives.Full, Convert.ToInt32(HoursAwake * TirednessPerHour) + RandomHelper.Next(TirednessSpread));
        }

        static void Settle(PlayerCharacter Who, MapInfo Info, TownPerson Person)
        {
            if (Who == null || Info == null || Person == null)
            {
                return;
            }

            float LocalX = Person.X - OffsetX(Info);
            float LocalY = Person.Z - OffsetY(Info);
            float Height = Feet(Info, Person, LocalX, LocalY);
            ChunkCross.Settle(Who, Person.X, Person.Z, Height);
            Who.Movement.SetPosition(Who.Position);
        }

        static float Feet(MapInfo Info, TownPerson Person, float LocalX, float LocalY)
        {
            if (Person.Template.Length > 0 && !Person.Traveling && float.IsFinite(Person.StandingHeight))
            {
                return Person.StandingHeight;
            }
            if (Info != null && Info.Heights != null)
            {
                return HeightField.Stand(Info, LocalX, LocalY);
            }

            if (Person.Town >= 0 && Book != null && Person.Town < Book.Towns.Count)
            {
                return Book.Towns[Person.Town].Ground;
            }

            return 8f;
        }

        static void Sync(string Id)
        {
            PlayerCharacter Who;
            if (!Bodies.TryGetValue(Id, out Who) && !Parked.TryGetValue(Id, out Who))
            {
                return;
            }

            TownPerson Person = Book.Find(Id);
            if (Person == null || Who == null)
            {
                return;
            }

            if (Person.Traveling)
            {
                Who.CityId = -1;
            }
            else
            {
                Who.CityId = Person.Town;
            }
        }

        static void Remember(PlayerCharacter Who)
        {
            TownPerson Person;
            if (Book == null)
            {
                Person = null;
            }
            else
            {
                Person = Book.Find(Who.TownPersonId);
            }
            if (Person == null || Person.Traveling)
            {
                return;
            }

            float X;
            float Z;
            if (WorldOf(Who, out X, out Z))
            {
                Person.X = X;
                Person.Z = Z;
                if (Person.Template.Length > 0)
                {
                    Person.StandingHeight = Who.Position.Z;
                }
                if (Person.Template.Length > 0 || Person.SavedInventory != null)
                {
                    using MemoryStream Stream = new MemoryStream();
                    using BinaryWriter Writer = new BinaryWriter(Stream);
                    CharacterSave.WriteInventory(Writer, Who);
                    Person.SavedInventory = Stream.ToArray();
                }
            }
        }

        static bool WorldOf(PlayerCharacter Who, out float X, out float Z)
        {
            X = 0f;
            Z = 0f;
            if (Who == null || Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null)
            {
                return false;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            X = Who.Position.X + OffsetX(Here);
            Z = Who.Position.Y + OffsetY(Here);
            return true;
        }

        static float OffsetX(MapInfo Info)
        {
            if (Info == null || Info.MapMapContainer == null)
            {
                return 0f;
            }

            return Info.MapMapContainer.OffsetX;
        }

        static float OffsetY(MapInfo Info)
        {
            if (Info == null || Info.MapMapContainer == null)
            {
                return 0f;
            }

            return Info.MapMapContainer.OffsetY;
        }

        static bool InChunk(TownPerson Person, MapInfo Map)
        {
            if (Slot == null || Person == null || Map == null)
            {
                return false;
            }

            float Size;
            if (Slot.ChunkSize > 1f)
            {
                Size = Slot.ChunkSize;
            }
            else
            {
                Size = WorldSlot.DefaultChunkSize;
            }
            int ChunkX = (int)Math.Floor(Person.X / Size);
            int ChunkZ = (int)Math.Floor(Person.Z / Size);
            return Map.ChunkX == ChunkX && Map.ChunkZ == ChunkZ;
        }

        static bool Held(NavMapGameManager Manager, PlayerCharacter Who)
        {
            if (Who.SceneHold != null)
            {
                return true;
            }

            if (Manager == null || Manager.ListLocalPlayer == null)
            {
                return false;
            }

            for (int L = 0; L < Manager.ListLocalPlayer.Count; L++)
            {
                PlayerOverseer Player = Manager.ListLocalPlayer[L];
                if (Player == null)
                {
                    continue;
                }

                if (Player.ActiveControlledCharacter == Who)
                {
                    return true;
                }

                if (Player.Session != null && Player.Session.Controlled == Who)
                {
                    return true;
                }
            }

            return false;
        }

        static Dictionary<string, int> Pantry()
        {
            if (Game == null || Game.Home == null)
            {
                return null;
            }

            return Game.Home.Pantry;
        }
    }
}
