using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class TownRecord
    {
        public string Name = string.Empty;
        public float X;
        public float Z;
        public float Ground;
        public int ChunkX;
        public int ChunkZ;
        public float Radius = TownBook.DefaultRadius;
        public List<int> Roads;
        public Dictionary<string, int> Stock;
        // What its residents think of the household.
        public readonly ReputationScore Reputation;
        public readonly TownLaw Law;

        public TownRecord()
        {
            Roads = new List<int>();
            Stock = new Dictionary<string, int>();
            Reputation = new ReputationScore();
            Law = new TownLaw();
        }

    }

    public class TownPerson
    {
        public enum Jobs { None, Innkeeper, Cook, Merchant, Smith, Farmer, Guard, Laborer }

        public static readonly List<Jobs> ListJobOrder;

        public string Id = string.Empty;
        public string Name = string.Empty;
        public int Town = -1;
        public float X;
        public float Z;
        public bool Traveling;
        public bool Playable = true;
        public string Template = string.Empty;
        // Where its feet were when it was last seen. Unknown before that: it stands on the ground of its place.
        public float StandingHeight = float.NaN;
        internal byte[] SavedInventory;
        public int HomeLotId;
        public Vector3 HomeBedPosition;
        public int Destination = -1;
        public int Way;
        public List<float> WayX;
        public List<float> WayZ;
        public Dictionary<string, int> Bag;
        // The work this person does, the lot they do it at and the hours of their shift, in the clock's hours of the day. A shift
        // that ends before it starts runs past midnight.
        public Jobs Job;
        public int WorkLotId;
        public float ShiftStart;
        public float ShiftEnd;
        // Someone who died stays in the book, for those who remember them, but not in the world.
        public bool IsDead;

        static TownPerson()
        {
            ListJobOrder = new List<Jobs>();
            ListJobOrder.Add(Jobs.None);
            ListJobOrder.Add(Jobs.Innkeeper);
            ListJobOrder.Add(Jobs.Cook);
            ListJobOrder.Add(Jobs.Merchant);
            ListJobOrder.Add(Jobs.Smith);
            ListJobOrder.Add(Jobs.Farmer);
            ListJobOrder.Add(Jobs.Guard);
            ListJobOrder.Add(Jobs.Laborer);
        }

        public TownPerson()
        {
            WayX = new List<float>();
            WayZ = new List<float>();
            Bag = new Dictionary<string, int>();
        }

        public FurnitureItem GetHomeBed(LotWorld Lots)
        {
            if (HomeLotId == 0 || Lots == null)
            {
                return null;
            }
            BuildingZone Home = Lots.Find(HomeLotId);
            if (Home == null || Home.Structure == null || !Home.Structure.PiecesLoaded)
            {
                return null;
            }
            foreach (FurnitureItem Fixture in Home.Structure.Furniture)
            {
                if (Fixture.Position == HomeBedPosition && FurnitureUse.IsBed(Fixture))
                {
                    return Fixture;
                }
            }
            return null;
        }

        public bool HasJob()
        {
            return Job != Jobs.None && WorkLotId != 0;
        }

        public bool IsOnShift(double HourOfDay)
        {
            if (!HasJob())
            {
                return false;
            }
            if (ShiftStart <= ShiftEnd)
            {
                return HourOfDay >= ShiftStart && HourOfDay < ShiftEnd;
            }
            return HourOfDay >= ShiftStart || HourOfDay < ShiftEnd;
        }

        public static string GetJobName(Jobs Job)
        {
            switch (Job)
            {
                case Jobs.Innkeeper:
                    return "Innkeeper";

                case Jobs.Cook:
                    return "Cook";

                case Jobs.Merchant:
                    return "Merchant";

                case Jobs.Smith:
                    return "Smith";

                case Jobs.Farmer:
                    return "Farmer";

                case Jobs.Guard:
                    return "Guard";

                case Jobs.Laborer:
                    return "Laborer";

                default:
                    return "No job";
            }
        }

        public static string GetHourLabel(float Hour)
        {
            int Minutes = Convert.ToInt32(MathF.Round(Hour * 60f));
            return (Minutes / 60).ToString("00") + ":" + (Minutes % 60).ToString("00");
        }

        public string GetShiftLabel()
        {
            return GetHourLabel(ShiftStart) + "-" + GetHourLabel(ShiftEnd);
        }
    }

    public class TownMail
    {
        public string Item = string.Empty;
        public int Count;
        public int Destination;
        public double HoursLeft;
    }

    [FirstUpdateMethods(nameof(Step), nameof(Deliver))]
    public class TownBook
    {
        // Format 6 adds each person's job, work lot and shift. Format 7 saves the spell each item of a resident's inventory holds,
        // format 8 its daily uses and whether it is broken, format 9 the charges of a staff and whether its carrier prepares it,
        // format 10 whether its light is lit, the hours it still burns and the light a spell gave it, format 11 the damage type its weapons are set to,
        // format 12 what the towns and the other groups think of the household, and the friendships between the people of the world, format 13 the crimes
        // the witnesses still have to tell, what each town holds against the household, who died, what the residents ask for and who goes along for a pay.
        public const int Format = 13;
        public const float MetersPerHour = 80f;
        public const float DefaultRadius = 220f;

        public int WorldIndex;
        public List<TownRecord> Towns;
        public List<TownPerson> People;
        public List<TownMail> Mail;
        public readonly ReputationBook Reputations;
        public readonly TownBonds Bonds;
        public readonly CrimeBook Crimes;
        public readonly List<TownRequest> ListRequest;
        public readonly List<CompanionHire> ListHire;
        public int NextId = 1;

        static readonly string[] TownNames;

        static readonly string[] StarterNames;

        static readonly string[] NeighborNames;

        static TownBook()
        {
            TownNames = new string[]
            {
                "Millford", "Ashwell", "Rookbridge", "Highbarn",
                "Larkspur", "Dunwick", "Bramble", "Ostler",
                "Fernhold", "Graymere", "Saltwick", "Pebbleford",
            };
            StarterNames = new string[]
            {
                "Wren", "Ada", "Bea", "Cora", "Nell", "Ida", "Mae", "Ruth", "Lark", "Fern", "Joy", "Tess",
            };
            NeighborNames = new string[]
            {
                "Alma", "Britta", "Clara", "Elsie", "Pia", "Sybil", "Edith", "Freya", "Marta", "Gwen",
                "Agnes", "Hazel", "Vera", "Ingrid", "Hilda", "Ivy", "Nessa", "Ellis", "Greta", "Lena",
                "Dora", "Mabel", "Kit", "Rowan", "Nora", "Maud", "Olive", "Iris", "Petra", "Willa",
            };
        }


        public TownBook()
        {
            Towns = new List<TownRecord>();
            People = new List<TownPerson>();
            Mail = new List<TownMail>();
            Reputations = new ReputationBook(Towns);
            Bonds = new TownBonds();
            Crimes = new CrimeBook(Towns, People);
            ListRequest = new List<TownRequest>();
            ListHire = new List<CompanionHire>();
        }


        public static string NeighborName(int Index)
        {
            if (Index < 0)
            {
                Index = -Index;
            }

            return NeighborNames[Index % NeighborNames.Length];
        }

        // The neighbor's name at the index, or the first one after it that nobody in the town has.
        public string GetUnusedNeighborName(int Town, int Index)
        {
            int FirstName = Index % NeighborNames.Length;
            for (int N = 0; N < NeighborNames.Length; N++)
            {
                string UnusedName = NeighborName(FirstName + N);
                if (!HasResidentNamed(Town, UnusedName))
                {
                    return UnusedName;
                }
            }

            return NeighborName(Index);
        }

        private bool HasResidentNamed(int Town, string Name)
        {
            foreach (TownPerson Resident in People)
            {
                if (Resident.Town == Town && Resident.Name == Name)
                {
                    return true;
                }
            }

            return false;
        }

        public static string TownName(int Index)
        {
            if (Index < 0)
            {
                return string.Empty;
            }

            if (Index < TownNames.Length)
            {
                return TownNames[Index];
            }

            return TownNames[Index % TownNames.Length] + " " + ((Index / TownNames.Length) + 1).ToString();
        }

        public int AddTown(string Name, float X, float Z, float Ground, int ChunkX, int ChunkZ)
        {
            TownRecord Town = new TownRecord();
            if (string.IsNullOrEmpty(Name))
            {
                Town.Name = TownName(Towns.Count);
            }
            else
            {
                Town.Name = Name;
            }
            Town.X = X;
            Town.Z = Z;
            Town.Ground = Ground;
            Town.ChunkX = ChunkX;
            Town.ChunkZ = ChunkZ;
            Towns.Add(Town);
            return Towns.Count - 1;
        }

        public void Link(int A, int B)
        {
            if (A == B || A < 0 || B < 0 || A >= Towns.Count || B >= Towns.Count)
            {
                return;
            }

            if (!Towns[A].Roads.Contains(B))
            {
                Towns[A].Roads.Add(B);
            }

            if (!Towns[B].Roads.Contains(A))
            {
                Towns[B].Roads.Add(A);
            }
        }

        public void SeedStarters()
        {
            if (People.Count > 0 || Towns.Count == 0)
            {
                return;
            }

            for (int T = 0; T < Towns.Count; T++)
            {
                string Name = StarterNames[T % StarterNames.Length];
                if (T >= StarterNames.Length)
                {
                    Name = Name + " " + ((T / StarterNames.Length) + 1).ToString();
                }

                Admit(Name, T);
            }
        }

        public TownPerson Admit(string Name, int Town)
        {
            if (Town < 0 || Town >= Towns.Count)
            {
                return null;
            }

            return Admit(Name, Town, Towns[Town].X, Towns[Town].Z);
        }

        public TownPerson Admit(string Name, int Town, float X, float Z)
        {
            return Admit(Name, Town, X, Z, true);
        }

        public TownPerson Admit(string Name, int Town, float X, float Z, bool Playable)
        {
            if (Town < 0 || Town >= Towns.Count)
            {
                return null;
            }

            return AdmitAt(Name, Town, X, Z, Playable);
        }

        internal TownPerson AdmitAt(string Name, int Town, float X, float Z, bool Playable)
        {
            TownPerson Person = new TownPerson();
            Person.Id = WorldIndex.ToString() + ":" + NextId.ToString();
            NextId++;
            if (string.IsNullOrEmpty(Name))
            {
                Person.Name = "Wanderer";
            }
            else
            {
                Person.Name = Name;
            }
            Person.Town = Town;
            Person.X = X;
            Person.Z = Z;
            Person.Playable = Playable;
            People.Add(Person);
            return Person;
        }

        public bool MoveTo(string Id, int Town, float X, float Z)
        {
            TownPerson Person = Find(Id);
            if (Person == null || Person.Traveling || Town < 0 || Town >= Towns.Count)
            {
                return false;
            }

            Person.Town = Town;
            Person.X = X;
            Person.Z = Z;
            return true;
        }

        public TownPerson Find(string Id)
        {
            if (string.IsNullOrEmpty(Id))
            {
                return null;
            }

            for (int P = 0; P < People.Count; P++)
            {
                if (People[P].Id == Id)
                {
                    return People[P];
                }
            }

            return null;
        }

        /// <summary>
        /// The town whose zone holds the point, the closest center winning where zones overlap. -1 outside every town.
        /// </summary>
        public int At(float X, float Z)
        {
            int Best = -1;
            float BestDistance = float.MaxValue;
            for (int T = 0; T < Towns.Count; T++)
            {
                float DX = Towns[T].X - X;
                float DZ = Towns[T].Z - Z;
                float Distance = DX * DX + DZ * DZ;
                if (Distance <= Towns[T].Radius * Towns[T].Radius && Distance < BestDistance)
                {
                    BestDistance = Distance;
                    Best = T;
                }
            }

            return Best;
        }

        public int Nearest(float X, float Z, float Reach)
        {
            int Best = -1;
            float BestDistance = Reach * Reach;
            for (int T = 0; T < Towns.Count; T++)
            {
                float DX = Towns[T].X - X;
                float DZ = Towns[T].Z - Z;
                float Distance = DX * DX + DZ * DZ;
                if (Distance <= BestDistance)
                {
                    BestDistance = Distance;
                    Best = T;
                }
            }

            return Best;
        }

        public List<TownPerson> Group(int Town)
        {
            List<TownPerson> ListFound = new List<TownPerson>();
            for (int P = 0; P < People.Count; P++)
            {
                if (People[P].Town == Town && !People[P].Traveling && !People[P].IsDead)
                {
                    ListFound.Add(People[P]);
                }
            }

            return ListFound;
        }

        public List<TownPerson> GetPlayableResidents(int Town)
        {
            List<TownPerson> ListResident = new List<TownPerson>();
            foreach (TownPerson Resident in Group(Town))
            {
                if (Resident.Playable)
                {
                    ListResident.Add(Resident);
                }
            }

            return ListResident;
        }

        public List<TownPerson> OnTheRoad()
        {
            List<TownPerson> ListFound = new List<TownPerson>();
            for (int P = 0; P < People.Count; P++)
            {
                if (People[P].Traveling)
                {
                    ListFound.Add(People[P]);
                }
            }

            return ListFound;
        }

        public List<string> Lines()
        {
            List<string> ListResult = new List<string>();
            for (int T = 0; T < Towns.Count; T++)
            {
                List<TownPerson> ListHere = Group(T);
                for (int H = 0; H < ListHere.Count; H++)
                {
                    ListResult.Add(Towns[T].Name + ": " + ListHere[H].Name);
                }
            }

            List<TownPerson> ListRoad = OnTheRoad();
            for (int R = 0; R < ListRoad.Count; R++)
            {
                ListResult.Add("Traveling: " + ListRoad[R].Name);
            }

            return ListResult;
        }

        public Dictionary<string, int> Pile(int Town, Dictionary<string, int> Home)
        {
            if (Town < 0 || Town >= Towns.Count)
            {
                return Home;
            }

            if (Town == 0 && Home != null)
            {
                return Home;
            }

            if (Towns[Town].Stock == null)
            {
                Towns[Town].Stock = new Dictionary<string, int>();
            }

            return Towns[Town].Stock;
        }

        public int CountOf(int Town, string Item, Dictionary<string, int> Home)
        {
            Dictionary<string, int> DicPile = this.Pile(Town, Home);
            int Have;
            if (DicPile == null || string.IsNullOrEmpty(Item) || !DicPile.TryGetValue(Item, out Have))
            {
                return 0;
            }

            return Have;
        }

        public void Gather(int Town, LifeSheet Sheet, Dictionary<string, int> Home)
        {
            if (Sheet == null || Town < 0 || Town >= Towns.Count)
            {
                return;
            }

            Dictionary<string, int> DicPile = this.Pile(Town, Home);
            Work.Tend(Sheet, LifeSkill.Gardening, DicPile);
            Work.Tend(Sheet, LifeSkill.Fishing, DicPile);
            DepositAway(Sheet, LifeSkill.Hunting, DicPile);
        }

        public static void DepositAway(LifeSheet Sheet, LifeSkill Skill, Dictionary<string, int> Pile)
        {
            if (Sheet == null || (Skill != LifeSkill.Hunting && Skill != LifeSkill.Foraging))
            {
                return;
            }

            int Amount = 1 + Sheet.Rank(Skill) / 2 + Sheet.CraftNow(0);
            string SelectedItem;

            if (Skill == LifeSkill.Hunting)
            {
                SelectedItem = "Meat";
            }
            else
            {
                SelectedItem = "Herb";
            }

            Work.Add(Pile, SelectedItem, Amount);
            Sheet.AddRank(Skill);
        }

        public bool Carry(string Id, int Destination, string Item, int Count, Dictionary<string, int> Home)
        {
            TownPerson Person = Find(Id);
            if (Person == null || !Person.Playable || Person.Traveling || Count <= 0 || string.IsNullOrEmpty(Item))
            {
                return false;
            }

            int From = Person.Town;
            if (From < 0 || Destination < 0 || Destination >= Towns.Count || Destination == From)
            {
                return false;
            }

            List<int> ListRoute = Path(From, Destination);
            if (ListRoute == null)
            {
                return false;
            }

            Dictionary<string, int> DicSource = Pile(From, Home);
            if (!Take(DicSource, Item, Count))
            {
                return false;
            }

            int Held;
            Person.Bag.TryGetValue(Item, out Held);
            Person.Bag[Item] = Held + Count;
            Person.Traveling = true;
            Person.Town = -1;
            Person.Destination = Destination;
            Person.Way = 0;
            Person.WayX.Clear();
            Person.WayZ.Clear();
            for (int R = 0; R < ListRoute.Count; R++)
            {
                TownRecord Stop = Towns[ListRoute[R]];
                Person.WayX.Add(Stop.X);
                Person.WayZ.Add(Stop.Z);
            }

            return true;
        }

        public bool SendParcel(int From, int Destination, string Item, int Count, Dictionary<string, int> Home)
        {
            if (From < 0 || Destination < 0 || From >= Towns.Count || Destination >= Towns.Count || From == Destination || Count <= 0)
            {
                return false;
            }

            double Hours = TripHours(From, Destination);
            if (Hours < 0)
            {
                return false;
            }

            if (!Take(Pile(From, Home), Item, Count))
            {
                return false;
            }

            TownMail Parcel = new TownMail();
            Parcel.Item = Item;
            Parcel.Count = Count;
            Parcel.Destination = Destination;
            Parcel.HoursLeft = Hours;
            Mail.Add(Parcel);
            return true;
        }

        public bool Step(double Hours, Dictionary<string, int> Home)
        {
            if (Hours <= 0)
            {
                return false;
            }

            float LeftBudget = (float)(Hours * MetersPerHour);
            bool Arrived = false;
            for (int P = 0; P < People.Count; P++)
            {
                TownPerson Person = People[P];
                if (!Person.Traveling)
                {
                    continue;
                }

                float Left = LeftBudget;
                while (Left > 0f && Person.Way < Person.WayX.Count)
                {
                    float DX = Person.WayX[Person.Way] - Person.X;
                    float DZ = Person.WayZ[Person.Way] - Person.Z;
                    float Distance = (float)Math.Sqrt(DX * DX + DZ * DZ);
                    if (Distance <= Left || Distance < 0.05f)
                    {
                        Person.X = Person.WayX[Person.Way];
                        Person.Z = Person.WayZ[Person.Way];
                        Left -= Distance;
                        Person.Way++;
                    }
                    else
                    {
                        Person.X += DX / Distance * Left;
                        Person.Z += DZ / Distance * Left;
                        Left = 0f;
                    }
                }

                if (Person.Way >= Person.WayX.Count)
                {
                    Arrive(Person, Home);
                    Arrived = true;
                }
            }

            return Arrived;
        }

        // The parcels travel for some hours of the world, and those that arrive join the pile of their town. True when one arrived.
        public bool Deliver(double Hours, Dictionary<string, int> Home)
        {
            bool Any = false;
            for (int M = Mail.Count - 1; M >= 0; M--)
            {
                TownMail Parcel = Mail[M];
                Parcel.HoursLeft -= Hours;
                if (Parcel.HoursLeft > 0d)
                {
                    continue;
                }

                Work.Add(Pile(Parcel.Destination, Home), Parcel.Item, Parcel.Count);
                Mail.RemoveAt(M);
                Any = true;
            }

            return Any;
        }

        public double TripHours(int From, int Destination)
        {
            float Length = RouteLength(From, Destination);
            if (Length < 0f)
            {
                return -1;
            }

            double Hours = Length / MetersPerHour;
            if (Hours < 1)
            {
                return 1;
            }

            return Hours;
        }

        public float RouteLength(int From, int Destination)
        {
            List<int> ListRoute = Path(From, Destination);
            if (ListRoute == null || From < 0 || From >= Towns.Count)
            {
                return -1f;
            }

            float Length = 0f;
            float X = Towns[From].X;
            float Z = Towns[From].Z;
            for (int R = 0; R < ListRoute.Count; R++)
            {
                TownRecord Stop = Towns[ListRoute[R]];
                float DX = Stop.X - X;
                float DZ = Stop.Z - Z;
                Length += (float)Math.Sqrt(DX * DX + DZ * DZ);
                X = Stop.X;
                Z = Stop.Z;
            }

            return Length;
        }

        public void Save(string Path)
        {
            string Folder = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(Folder))
            {
                Directory.CreateDirectory(Folder);
            }

            string Temporary = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream Stream = new FileStream(Temporary, FileMode.CreateNew, FileAccess.Write))
                {
                    Save(Stream);
                    Stream.Flush(true);
                }
                File.Move(Temporary, Path, true);
            }
            finally
            {
                File.Delete(Temporary);
            }
        }

        public void Save(Stream Stream)
        {
            BinaryWriter BW = new BinaryWriter(Stream);
            BW.Write((byte)'T');
            BW.Write((byte)'W');
            BW.Write((byte)'N');
            BW.Write((byte)'1');
            BW.Write(Format);
            BW.Write(WorldIndex);
            BW.Write(NextId);
            BW.Write(Towns.Count);
            for (int T = 0; T < Towns.Count; T++)
            {
                TownRecord Town = Towns[T];
                string Name2 = Town.Name;

                string NameOrDefault;

                if (Name2 != null)
                {
                    NameOrDefault = Name2;
                }
                else
                {
                    NameOrDefault = string.Empty;
                }

                BW.Write(NameOrDefault);
                BW.Write(Town.X);
                BW.Write(Town.Z);
                BW.Write(Town.Ground);
                BW.Write(Town.ChunkX);
                BW.Write(Town.ChunkZ);
                BW.Write(Town.Radius);
                BW.Write(Town.Roads.Count);
                for (int R = 0; R < Town.Roads.Count; R++)
                {
                    BW.Write(Town.Roads[R]);
                }

                Dictionary<string, int> DicSelectedPile;

                if (T == 0)
                {
                    DicSelectedPile = null;
                }
                else
                {
                    DicSelectedPile = Town.Stock;
                }

                WritePile(BW, DicSelectedPile);
            }

            BW.Write(People.Count);
            for (int P = 0; P < People.Count; P++)
            {
                TownPerson Person = People[P];
                string Id2 = Person.Id;

                string IdOrDefault;

                if (Id2 != null)
                {
                    IdOrDefault = Id2;
                }
                else
                {
                    IdOrDefault = string.Empty;
                }

                BW.Write(IdOrDefault);
                string Name3 = Person.Name;

                string NameOrDefault2;

                if (Name3 != null)
                {
                    NameOrDefault2 = Name3;
                }
                else
                {
                    NameOrDefault2 = string.Empty;
                }

                BW.Write(NameOrDefault2);
                BW.Write(Person.Town);
                BW.Write(Person.X);
                BW.Write(Person.Z);
                BW.Write(Person.Traveling);
                BW.Write(Person.Destination);
                BW.Write(Person.Way);
                BW.Write(Person.WayX.Count);
                for (int W = 0; W < Person.WayX.Count; W++)
                {
                    BW.Write(Person.WayX[W]);
                    BW.Write(Person.WayZ[W]);
                }

                WritePile(BW, Person.Bag);
                BW.Write(Person.Playable);
                BW.Write(Person.HomeLotId);
                if (Person.HomeLotId != 0)
                {
                    BW.Write(Person.HomeBedPosition.X);
                    BW.Write(Person.HomeBedPosition.Y);
                    BW.Write(Person.HomeBedPosition.Z);
                }
                BW.Write(Person.Template);
                if (Person.Template.Length > 0)
                {
                    BW.Write(Person.StandingHeight);
                }
                int Bytes = 0;
                if (Person.SavedInventory != null)
                {
                    Bytes = Person.SavedInventory.Length;
                }
                BW.Write(Bytes);
                if (Bytes > 0)
                {
                    BW.Write(Person.SavedInventory);
                }
                BW.Write(TownPerson.ListJobOrder.IndexOf(Person.Job));
                BW.Write(Person.WorkLotId);
                BW.Write(Person.ShiftStart);
                BW.Write(Person.ShiftEnd);
            }

            BW.Write(Mail.Count);
            for (int M = 0; M < Mail.Count; M++)
            {
                string Item2 = Mail[M].Item;

                string ItemOrDefault;

                if (Item2 != null)
                {
                    ItemOrDefault = Item2;
                }
                else
                {
                    ItemOrDefault = string.Empty;
                }

                BW.Write(ItemOrDefault);
                BW.Write(Mail[M].Count);
                BW.Write(Mail[M].Destination);
                BW.Write(Mail[M].HoursLeft);
            }

            Reputations.Write(BW);
            Bonds.Write(BW);
            Crimes.Write(BW);
            BW.Write(ListRequest.Count);
            foreach (TownRequest ActiveRequest in ListRequest)
            {
                ActiveRequest.Write(BW);
            }

            BW.Write(ListHire.Count);
            foreach (CompanionHire ActiveHire in ListHire)
            {
                ActiveHire.Write(BW);
            }
            BW.Flush();
        }

        public static TownBook Load(string Path)
        {
            if (string.IsNullOrEmpty(Path) || !File.Exists(Path))
            {
                return new TownBook();
            }

            using (FileStream Stream = new FileStream(Path, FileMode.Open, FileAccess.Read))
            {
                return Load(Stream);
            }
        }

        public static TownBook Load(Stream Stream)
        {
            TownBook Book = new TownBook();
            BinaryReader BR = new BinaryReader(Stream);
            byte[] ArrayMagic = BR.ReadBytes(4);
            if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'T' || ArrayMagic[1] != (byte)'W' || ArrayMagic[2] != (byte)'N' || ArrayMagic[3] != (byte)'1')
            {
                return Book;
            }

            int Version = BR.ReadInt32();
            if (Version != Format)
            {
                return new TownBook();
            }

            Book.WorldIndex = BR.ReadInt32();
            Book.NextId = BR.ReadInt32();
            int TownCount = BR.ReadInt32();
            for (int I = 0; I < TownCount; I++)
            {
                TownRecord Town = new TownRecord();
                Town.Name = BR.ReadString();
                Town.X = BR.ReadSingle();
                Town.Z = BR.ReadSingle();
                Town.Ground = BR.ReadSingle();
                Town.ChunkX = BR.ReadInt32();
                Town.ChunkZ = BR.ReadInt32();
                Town.Radius = BR.ReadSingle();

                int Roads = BR.ReadInt32();
                for (int R = 0; R < Roads; R++)
                {
                    Town.Roads.Add(BR.ReadInt32());
                }

                Town.Stock = ReadPile(BR);
                Book.Towns.Add(Town);
            }

            int People = BR.ReadInt32();
            for (int I = 0; I < People; I++)
            {
                TownPerson Person = new TownPerson();
                Person.Id = BR.ReadString();
                Person.Name = BR.ReadString();
                Person.Town = BR.ReadInt32();
                Person.X = BR.ReadSingle();
                Person.Z = BR.ReadSingle();
                Person.Traveling = BR.ReadBoolean();
                Person.Destination = BR.ReadInt32();
                Person.Way = BR.ReadInt32();
                int Stops = BR.ReadInt32();
                for (int W = 0; W < Stops; W++)
                {
                    Person.WayX.Add(BR.ReadSingle());
                    Person.WayZ.Add(BR.ReadSingle());
                }

                Person.Bag = ReadPile(BR);
                Person.Playable = BR.ReadBoolean();
                Person.HomeLotId = BR.ReadInt32();
                if (Person.HomeLotId != 0)
                {
                    Person.HomeBedPosition = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                }
                Person.Template = BR.ReadString();
                if (Person.Template.Length > 0)
                {
                    Person.StandingHeight = BR.ReadSingle();
                }
                int Bytes = BR.ReadInt32();
                if (Bytes > 0)
                {
                    Person.SavedInventory = BR.ReadBytes(Bytes);
                }
                Person.Job = TownPerson.ListJobOrder[BR.ReadInt32()];
                Person.WorkLotId = BR.ReadInt32();
                Person.ShiftStart = BR.ReadSingle();
                Person.ShiftEnd = BR.ReadSingle();
                Book.People.Add(Person);
            }

            int Parcels = BR.ReadInt32();
            for (int I = 0; I < Parcels; I++)
            {
                TownMail Parcel = new TownMail();
                Parcel.Item = BR.ReadString();
                Parcel.Count = BR.ReadInt32();
                Parcel.Destination = BR.ReadInt32();
                Parcel.HoursLeft = BR.ReadDouble();
                Book.Mail.Add(Parcel);
            }

            Book.Reputations.Read(BR);
            Book.Bonds.Read(BR);
            Book.Crimes.Read(BR);
            int RequestCount = BR.ReadInt32();
            for (int R = 0; R < RequestCount; R++)
            {
                Book.ListRequest.Add(new TownRequest(BR));
            }

            int HireCount = BR.ReadInt32();
            for (int H = 0; H < HireCount; H++)
            {
                Book.ListHire.Add(new CompanionHire(BR));
            }
            return Book;
        }

        void Arrive(TownPerson Person, Dictionary<string, int> Home)
        {
            int Destination = Person.Destination;
            if (Destination >= 0 && Destination < Towns.Count)
            {
                Dictionary<string, int> DicPile = this.Pile(Destination, Home);
                foreach (KeyValuePair<string, int> BagStack in Person.Bag)
                {
                    Work.Add(DicPile, BagStack.Key, BagStack.Value);
                }

                Person.X = Towns[Destination].X;
                Person.Z = Towns[Destination].Z;
                Person.Town = Destination;
            }

            Person.Bag.Clear();
            Person.Traveling = false;
            Person.Destination = -1;
            Person.Way = 0;
            Person.WayX.Clear();
            Person.WayZ.Clear();
        }

        /// <summary>
        /// World points for a long walk: the start, each town along the road, then the goal. Same-town trips are just the two ends.
        /// </summary>
        public bool Ride(float FromX, float FromZ, float ToX, float ToZ, List<Vector2> Points)
        {
            if (Points == null || Towns.Count == 0)
            {
                return false;
            }

            int From = At(FromX, FromZ);
            if (From < 0)
            {
                From = Nearest(FromX, FromZ, float.MaxValue);
            }

            int To = At(ToX, ToZ);
            if (To < 0)
            {
                To = Nearest(ToX, ToZ, float.MaxValue);
            }

            if (From < 0 || To < 0)
            {
                return false;
            }

            Points.Add(new Vector2(FromX, FromZ));
            if (From != To)
            {
                List<int> ListRoads = Path(From, To);
                if (ListRoads == null)
                {
                    Points.Clear();
                    return false;
                }

                AddTown(Points, From);
                for (int R = 0; R < ListRoads.Count; R++)
                {
                    AddTown(Points, ListRoads[R]);
                }
            }

            Vector2 Goal = new Vector2(ToX, ToZ);
            if (Points[Points.Count - 1] != Goal)
            {
                Points.Add(Goal);
            }

            return Points.Count >= 2;
        }

        void AddTown(List<Vector2> Points, int Index)
        {
            Vector2 At = new Vector2(Towns[Index].X, Towns[Index].Z);
            if (Points.Count > 0 && Points[Points.Count - 1] == At)
            {
                return;
            }

            Points.Add(At);
        }

        List<int> Path(int From, int Destination)
        {
            if (From < 0 || Destination < 0 || From >= Towns.Count || Destination >= Towns.Count || From == Destination)
            {
                return null;
            }

            int[] ArrayParent = new int[Towns.Count];
            for (int P = 0; P < ArrayParent.Length; P++)
            {
                ArrayParent[P] = -2;
            }

            List<int> ListOpen = new List<int>();
            ArrayParent[From] = -1;
            ListOpen.Add(From);
            int Head = 0;
            while (Head < ListOpen.Count)
            {
                int Current = ListOpen[Head++];
                if (Current == Destination)
                {
                    break;
                }

                List<int> ListRoads = Towns[Current].Roads;
                for (int R = 0; R < ListRoads.Count; R++)
                {
                    int Next = ListRoads[R];
                    if (Next < 0 || Next >= Towns.Count || ArrayParent[Next] != -2)
                    {
                        continue;
                    }

                    ArrayParent[Next] = Current;
                    ListOpen.Add(Next);
                }
            }

            if (ArrayParent[Destination] == -2)
            {
                return null;
            }

            List<int> ListRoute = new List<int>();
            int Step = Destination;
            while (Step != From && Step >= 0)
            {
                ListRoute.Add(Step);
                Step = ArrayParent[Step];
            }

            ListRoute.Reverse();
            return ListRoute;
        }

        static bool Take(Dictionary<string, int> Pile, string Item, int Count)
        {
            int Have;
            if (Pile == null || Count <= 0 || string.IsNullOrEmpty(Item) || !Pile.TryGetValue(Item, out Have) || Have < Count)
            {
                return false;
            }

            if (Have == Count)
            {
                Pile.Remove(Item);
            }
            else
            {
                Pile[Item] = Have - Count;
            }

            return true;
        }

        static void WritePile(BinaryWriter BW, Dictionary<string, int> Pile)
        {
            if (Pile == null || Pile.Count == 0)
            {
                BW.Write(0);
                return;
            }

            BW.Write(Pile.Count);
            foreach (KeyValuePair<string, int> StockEntry in Pile)
            {
                string Key2 = StockEntry.Key;

                string KeyOrDefault;

                if (Key2 != null)
                {
                    KeyOrDefault = Key2;
                }
                else
                {
                    KeyOrDefault = string.Empty;
                }

                BW.Write(KeyOrDefault);
                BW.Write(StockEntry.Value);
            }
        }

        static Dictionary<string, int> ReadPile(BinaryReader BR)
        {
            Dictionary<string, int> DicPile = new Dictionary<string, int>();
            int Count = BR.ReadInt32();
            for (int I = 0; I < Count; I++)
            {
                string Key = BR.ReadString();
                int Amount = BR.ReadInt32();
                if (!string.IsNullOrEmpty(Key) && Amount > 0)
                {
                    DicPile[Key] = Amount;
                }
            }

            return DicPile;
        }
    }
}
