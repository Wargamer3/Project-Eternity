using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's villagers (editloop3's villager control). As the town opens, each of the four hours gets its own shuffle of PEOPLE_LIST
    /// (EdCreateVillagerTable, a hundred swaps each); a map without one keeps its cfg's TIME_TABLE. The scripts' appear commands force a villager out (ON, OUT),
    /// keep it in its house (IN) or away (OFF). EdSelectVillager then takes at most six out: the forced ones, then the hour's list in order.
    /// EdInitVilagerPosition stands half of them at their house's stand point (a villager record of its part, linked to its number) and sends
    /// the others to walk from a free or road cell of the grids at least 200 from the others and within 200 to 600 of their house.
    /// Each tick (EdMoveVillager) a walker that has nothing left to play picks a hop of 100 along the grid: ahead 40, either side 20, back 5 or
    /// a wait of 61 ticks 15, open ground a fifth of a road, no way toward a walker within 210 ahead, nor into a house or off the grids' part box.
    /// A walker holds still while the player is within 20 of it. Only the two nearest within 150 in front of the camera fade in (GetNearVill);
    /// the others fade out. A villager is out only with its house placed, the part held and its own element set, and not while its house is
    /// whole before the house's event ran (hide_when_complete); one not out is in its house (EdCheckVillagerIn), where the interior's script
    /// loads it (_LOAD_IN_VILLAGER).
    /// </summary>
    public class GeoramaVillagers
    {
        public enum AppearActions { Default, On, Off, Out, In }

        public const int SlotCount = 10;
        public const int OutsideCount = 6;
        public const int NoSlot = -1;

        /// <summary>
        /// The player's BODY_SIZE height (c01d): a villager is talked to within it up or down.
        /// </summary>
        public const float PlayerBodyHeight = 17f;

        /// <summary>
        /// Muska Racka's Gron, whom EdDrawSysCursor never marks from afar (he waits in his cage).
        /// </summary>
        private const int UnmarkedMuskaVillager = 8;

        /// <summary>
        /// MonsterNameMake(MapNo * 100 - 2000 + number) names a villager by editsys's message 1000 + town * 100 + number (1300 to 1311 in Muska
        /// Racka).
        /// </summary>
        private const int FirstNameMessage = 1000;
        private const int TownNameMessageCount = 100;

        private const int PeriodCount = 4;
        private const int ShuffleSwaps = 100;
        private const float AvoidRadius = 200f;
        private const float HomeRadius = 200f;
        private const float HomeRadiusStep = 100f;
        private const float HomeRadiusLimit = 500f;
        private const float Unbounded = -1f;
        private const int EdgeCells = 2;
        private const float HopLength = 100f;
        private const float NeighbourReach = 210f;
        private const float BoxMargin = 200f;
        private const int WaitWeight = 15;
        private const int OpenGroundShare = 5;
        private const int Percent = 100;
        private const int IdleTicks = 60;
        private const float FreezeDistance = 20f;
        private const int NearCount = 2;
        private const float NearDistance = 150f;
        private const float TalkReach = 5f;
        private const float TalkReachPerWidth = 1.2f;
        private const float FootRise = 30f;
        private const float FootDepth = 1000f;
        private const float QuarterTurn = MathHelper.PiOver4;
        private const float ThreeQuarterTurn = 2.356194f;

        /// <summary>
        /// The hops on the grid (EdSetVillagerNextPos's directions): +Z, +X, -Z, -X; the weights ahead, to the next side, back and to the other.
        /// </summary>
        private static readonly Vector3[] ArrayHop = { new Vector3(0f, 0f, HopLength), new Vector3(HopLength, 0f, 0f), new Vector3(0f, 0f, -HopLength),
            new Vector3(-HopLength, 0f, 0f) };
        private static readonly int[] ArrayHopWeight = { 40, 20, 5, 20 };

        public readonly GeoramaMapInfo MapInfo;
        public readonly GeoramaTown Town;
        public readonly GeoramaVillager[] ArraySlot;
        private readonly AppearActions[] ArrayAppear;
        private readonly int[] ArrayAppearDestination;
        private readonly int[][] ArrayTimeTable;
        private readonly int[] ArraySelect;
        private readonly Random Randomizer;
        private readonly List<int> ListCandidate;
        private readonly List<Vector3> ListAvoid;
        private readonly List<int> ListNearSlot;
        private readonly List<float> ListNearDistance;
        private readonly List<int> ListTalkingSlot;

        /// <summary>
        /// The second player in the town: the villagers stop for either, and show for either's camera.
        /// </summary>
        public bool HasSecondPlayer;
        public Vector3 SecondPlayerPosition;
        public Vector3 SecondCameraPosition;
        public Vector3 SecondCameraDirection;

        /// <summary>
        /// The georama's system messages (gedit/system/editsys, the language's), which hold the villagers' names.
        /// </summary>
        public static string NameMessagePath
        {
            get
            {
                return "gedit/system/editsys_" + DungeonSceneMap.TalkLanguage + ".mes";
            }
        }

        public GeoramaVillagers(GeoramaMapInfo MapInfo, GeoramaTown Town, Random Randomizer)
        {
            this.MapInfo = MapInfo;
            this.Town = Town;
            this.Randomizer = Randomizer;
            ArraySlot = new GeoramaVillager[SlotCount];
            for (int S = 0; S < SlotCount; ++S)
            {
                ArraySlot[S] = new GeoramaVillager();
            }

            ArrayAppear = new AppearActions[GeoramaTown.VillagerCount];
            ArrayAppearDestination = new int[GeoramaTown.VillagerCount];
            ArrayTimeTable = new int[PeriodCount][];
            for (int P = 0; P < PeriodCount; ++P)
            {
                ArrayTimeTable[P] = new int[SlotCount];
            }

            ArraySelect = new int[SlotCount];
            ListCandidate = new List<int>();
            ListAvoid = new List<Vector3>();
            ListNearSlot = new List<int>();
            ListNearDistance = new List<float>();
            ListTalkingSlot = new List<int>();
            HasSecondPlayer = false;
            SecondPlayerPosition = Vector3.Zero;
            SecondCameraPosition = Vector3.Zero;
            SecondCameraDirection = Vector3.Forward;
            ResetAppear();
            CreateTables();
        }

        /// <summary>
        /// The villagers of a house, in slots of their own, while the town keeps its own outside: who appears where is the same for both.
        /// </summary>
        public GeoramaVillagers(GeoramaVillagers TownVillagers)
        {
            MapInfo = TownVillagers.MapInfo;
            Town = TownVillagers.Town;
            Randomizer = TownVillagers.Randomizer;
            ArraySlot = new GeoramaVillager[SlotCount];
            for (int S = 0; S < SlotCount; ++S)
            {
                ArraySlot[S] = new GeoramaVillager();
            }

            ArrayAppear = TownVillagers.ArrayAppear;
            ArrayAppearDestination = TownVillagers.ArrayAppearDestination;
            ArrayTimeTable = TownVillagers.ArrayTimeTable;
            ArraySelect = new int[SlotCount];
            ListCandidate = new List<int>();
            ListAvoid = new List<Vector3>();
            ListNearSlot = new List<int>();
            ListNearDistance = new List<float>();
            ListTalkingSlot = new List<int>();
            HasSecondPlayer = false;
            SecondPlayerPosition = Vector3.Zero;
            SecondCameraPosition = Vector3.Zero;
            SecondCameraDirection = Vector3.Forward;
        }

        /// <summary>
        /// EdCreateVillagerTable: the PEOPLE_LIST villagers shuffled a hundred times for each hour in turn, each hour's list going on from the
        /// last's. Without a PEOPLE_LIST the cfg's TIME_TABLE rows stay.
        /// </summary>
        public void CreateTables()
        {
            List<int> ListPeople = new List<int>(MapInfo.ListPeople);
            for (int P = 0; P < PeriodCount; ++P)
            {
                if (MapInfo.ListPeople.Count == 0)
                {
                    ListPeople = MapInfo.ArrayTimeTable[P];
                }
                else
                {
                    for (int W = 0; W < ShuffleSwaps; ++W)
                    {
                        int First = Randomizer.Next(ListPeople.Count);
                        int Second = Randomizer.Next(ListPeople.Count);
                        int Swapped = ListPeople[First];
                        ListPeople[First] = ListPeople[Second];
                        ListPeople[Second] = Swapped;
                    }
                }

                for (int S = 0; S < SlotCount; ++S)
                {
                    ArrayTimeTable[P][S] = GeoramaVillager.NoVillager;
                    if (S < ListPeople.Count)
                    {
                        ArrayTimeTable[P][S] = ListPeople[S];
                    }
                }
            }
        }

        public int GetTimeTable(int Period, int Index)
        {
            return ArrayTimeTable[Period][Index];
        }

        /// <summary>
        /// EdInitVillagerControl: every villager's appearance back to its default.
        /// </summary>
        public void ResetAppear()
        {
            for (int V = 0; V < GeoramaTown.VillagerCount; ++V)
            {
                ArrayAppear[V] = AppearActions.Default;
                ArrayAppearDestination[V] = -1;
            }
        }

        /// <summary>
        /// _APPEAR_VILLAGER_ON, OFF, OUT and IN.
        /// </summary>
        public void SetAppear(int Villager, AppearActions Action)
        {
            if (Villager >= 0 && Villager < GeoramaTown.VillagerCount)
            {
                ArrayAppear[Villager] = Action;
            }
        }

        public AppearActions GetAppear(int Villager)
        {
            if (Villager < 0 || Villager >= GeoramaTown.VillagerCount)
            {
                return AppearActions.Default;
            }

            return ArrayAppear[Villager];
        }

        /// <summary>
        /// _APPEAR_VILLAGER_MOVE: whether the villager walks (1) or stands (0) once chosen, if its appearance is not the default.
        /// </summary>
        public void SetDestination(int Villager, int Destination)
        {
            if (Villager >= 0 && Villager < GeoramaTown.VillagerCount)
            {
                ArrayAppearDestination[Villager] = Destination;
            }
        }

        public GeoramaVillagerInfo GetInfo(int Villager)
        {
            if (Villager < 0 || Villager >= MapInfo.ListVillager.Count)
            {
                return null;
            }

            return MapInfo.ListVillager[Villager];
        }

        /// <summary>
        /// _CLEAR_VILLAGER_BUFF and EdInitVilager's release: every slot emptied.
        /// </summary>
        public void ClearSlots()
        {
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                ActiveSlot.Clear();
            }
        }

        /// <summary>
        /// EdSelectVillager for an hour: the villagers forced out first, then those of the hour's list that are not kept in or away, six at most,
        /// each in its slot with its cfg's walking unless an appear command moved it.
        /// </summary>
        public void Select(int Period)
        {
            int Count = 0;
            for (int S = 0; S < SlotCount; ++S)
            {
                ArraySelect[S] = GeoramaVillager.NoVillager;
            }

            for (int V = 0; V < GeoramaTown.VillagerCount && Count < OutsideCount; ++V)
            {
                if (ArrayAppear[V] == AppearActions.On || ArrayAppear[V] == AppearActions.Out)
                {
                    ArraySelect[Count++] = V;
                }
            }

            int[] ArrayHour = ArrayTimeTable[MathHelper.Clamp(Period, 0, PeriodCount - 1)];
            for (int T = 0; T < SlotCount && Count < OutsideCount; ++T)
            {
                int Villager = ArrayHour[T];
                if (Villager < 0)
                {
                    break;
                }

                if (ArrayAppear[Villager] == AppearActions.Off || ArrayAppear[Villager] == AppearActions.In || IsSelected(Villager))
                {
                    continue;
                }

                ArraySelect[Count++] = Villager;
            }

            ClearSlots();
            for (int S = 0; S < SlotCount; ++S)
            {
                GeoramaVillagerInfo Info = GetInfo(ArraySelect[S]);
                if (Info == null)
                {
                    continue;
                }

                GeoramaVillager ActiveSlot = ArraySlot[S];
                ActiveSlot.Villager = ArraySelect[S];
                ActiveSlot.IsTalkable = true;
                ActiveSlot.IsTalkFromAnySide = Info.IsTalkFromAnySide;
                ActiveSlot.Walks = Info.Walks;
                ActiveSlot.MoveSpeed = Info.MoveSpeed;
                if (ArrayAppear[ActiveSlot.Villager] != AppearActions.Default && ArrayAppearDestination[ActiveSlot.Villager] >= 0)
                {
                    ActiveSlot.Walks = ArrayAppearDestination[ActiveSlot.Villager] != 0;
                }
            }
        }

        private bool IsSelected(int Villager)
        {
            for (int S = 0; S < SlotCount; ++S)
            {
                if (ArraySelect[S] == Villager)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// EdCheckVillager (_CHECK_VILLAGER): a villager of no house always; otherwise its house is placed and its element set.
        /// </summary>
        public bool CheckVillager(int Villager, GeoramaGround Ground)
        {
            GeoramaVillagerHome Home = GetVillagerHome(Villager);
            if (Home.Plot < 0)
            {
                return true;
            }

            return Ground.GetFirstPart(Home.Plot) != null && IsElementSet(Home, Ground);
        }

        /// <summary>
        /// EdCheckVillagerIn (_CHECK_IN_VILLAGER): kept in (IN), or by default not out this hour, with its element set (always without a house).
        /// </summary>
        public bool IsInside(int Villager, GeoramaGround Ground)
        {
            AppearActions Action = GetAppear(Villager);
            if (Action == AppearActions.Off || Action == AppearActions.Out || Action == AppearActions.On)
            {
                return false;
            }

            if (Action == AppearActions.Default && IsSelected(Villager))
            {
                return false;
            }

            GeoramaVillagerHome Home = GetVillagerHome(Villager);
            if (Home.Plot < 0)
            {
                return true;
            }

            return IsElementSet(Home, Ground);
        }

        /// <summary>
        /// EdInitVillagerOnOff's test: a villager of no house is always shown; otherwise its house stands, the part is held, its element set,
        /// and the house is not whole with its event still to run when it hides then.
        /// </summary>
        public bool IsDrawEnabled(int Villager, GeoramaGround Ground)
        {
            GeoramaVillagerHome Home = GetVillagerHome(Villager);
            if (Home.Plot < 0)
            {
                return true;
            }

            if (Ground.GetFirstPart(Home.Plot) == null || !Ground.ArrayPartState[Home.Plot].IsObtained || !IsElementSet(Home, Ground))
            {
                return false;
            }

            return !(Home.IsHiddenWhenComplete && Ground.CheckComplete(Home.Plot) && !Ground.GetCompletionEvent(Home.Plot));
        }

        private static bool IsElementSet(GeoramaVillagerHome Home, GeoramaGround Ground)
        {
            if (Home.ElementSlot < 0 || Home.ElementSlot >= GeoramaPartData.ElementCount)
            {
                return false;
            }

            return Ground.ArrayPartState[Home.Plot].ArrayElementEnabled[Home.ElementSlot];
        }

        /// <summary>
        /// GetPeoplePos: the villager record linked to the villager on its house's first placed part, placed and turned with it. False without
        /// the house or the record.
        /// </summary>
        public bool GetStandPoint(int Villager, GeoramaGround Ground, List<DungeonSceneFunction> ListFunction, out Vector3 Position, out float Turn)
        {
            Position = Vector3.Zero;
            Turn = 0f;
            GeoramaVillagerHome Home = GetVillagerHome(Villager);
            GeoramaPlacedPart House = Ground.GetFirstPart(Home.Plot);
            if (House == null || House.DrawnPart == null)
            {
                return false;
            }

            foreach (DungeonSceneFunction ActiveFunction in ListFunction)
            {
                if (ActiveFunction.Kind == DungeonSceneFunction.VillagerKind && ActiveFunction.LinkNumber == Villager
                    && ActiveFunction.PartName == House.DrawnPart.Name)
                {
                    Position = Vector3.Transform(ActiveFunction.Position, House.GetWorld());
                    Turn = MathHelper.WrapAngle(GeoramaPlacedPart.GetTurnAngle(House.Turn) + ActiveFunction.Rotation.Y);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// EdInitVilagerPosition in a town: half of the chosen stand (those of the cfg that stand first, then at random), the others walk from a
        /// random cell (GetRandomPlanePos) away from the others (and from Avoid when given), near their house, widening by 100 from 200 and at
        /// last anywhere; whoever finds no cell stands. Each is then put where it is, shown or not.
        /// </summary>
        public void Place(GeoramaGround Ground, List<DungeonSceneFunction> ListFunction, bool HasAvoid, Vector3 Avoid)
        {
            int Count = 0;
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                ActiveSlot.IsPlaced = false;
                ActiveSlot.Position = Vector3.Zero;
                ActiveSlot.Turn = 0f;
                if (ActiveSlot.IsUsed)
                {
                    ++Count;
                }
            }

            int StandingTarget = Count >> 1;
            int WalkingTarget = Count - StandingTarget;
            int Standing = 0;
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                if (ActiveSlot.IsUsed && !ActiveSlot.Walks)
                {
                    ActiveSlot.IsPlaced = true;
                    ++Standing;
                    if (Standing >= StandingTarget)
                    {
                        break;
                    }
                }
            }

            while (Standing < StandingTarget)
            {
                GeoramaVillager Picked = PickUnplaced(false);
                if (Picked == null)
                {
                    break;
                }

                Picked.IsPlaced = true;
                Picked.Walks = false;
                ++Standing;
            }

            for (int Walking = 0; Walking < WalkingTarget; ++Walking)
            {
                GeoramaVillager Picked = PickUnplaced(true);
                if (Picked == null)
                {
                    break;
                }

                Picked.IsPlaced = true;
                Picked.Walks = true;
                ListAvoid.Clear();
                if (HasAvoid)
                {
                    ListAvoid.Add(Avoid);
                }

                foreach (GeoramaVillager ActiveSlot in ArraySlot)
                {
                    ListAvoid.Add(ActiveSlot.Position);
                }

                GeoramaPlacedPart House = Ground.GetFirstPart(GetVillagerHome(Picked.Villager).Plot);
                Vector3 Center = Vector3.Zero;
                float Radius = Unbounded;
                if (House != null)
                {
                    Center = House.Position;
                    Radius = HomeRadius;
                }

                Vector3 Found;
                while (!GetRandomPlanePos(Ground, Center, Radius, out Found))
                {
                    if (Radius > HomeRadiusLimit)
                    {
                        if (!GetRandomPlanePos(Ground, Center, Unbounded, out Found))
                        {
                            Picked.IsPlaced = false;
                        }

                        break;
                    }

                    Radius += HomeRadiusStep;
                }

                if (Picked.IsPlaced)
                {
                    Picked.Position = Found;
                }
            }

            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                if (ActiveSlot.IsUsed && !ActiveSlot.IsPlaced)
                {
                    ActiveSlot.IsPlaced = true;
                    ActiveSlot.Walks = false;
                }
            }

            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                if (!ActiveSlot.IsPlaced)
                {
                    continue;
                }

                bool IsShown = IsDrawEnabled(ActiveSlot.Villager, Ground);
                if (!ActiveSlot.Walks)
                {
                    Vector3 StandPosition;
                    float StandTurn;
                    if (GetStandPoint(ActiveSlot.Villager, Ground, ListFunction, out StandPosition, out StandTurn))
                    {
                        ActiveSlot.Position = StandPosition;
                        ActiveSlot.Turn = StandTurn;
                    }
                    else
                    {
                        IsShown = false;
                    }
                }

                ActiveSlot.HomePosition = ActiveSlot.Position;
                ActiveSlot.HomeTurn = ActiveSlot.Turn;
                ActiveSlot.ClearSteps();
                ActiveSlot.IsSequenceEnabled = true;
                ActiveSlot.IsDrawEnabled = IsShown;
                ActiveSlot.Motion = GeoramaVillager.StandMotion;
            }
        }

        /// <summary>
        /// The villager's house in its town; none on a map with no georama, where every villager is one of no house.
        /// </summary>
        private GeoramaVillagerHome GetVillagerHome(int Villager)
        {
            if (Town == null)
            {
                return new GeoramaVillagerHome(GeoramaVillagerHome.NoHouse, GeoramaVillagerHome.NoHouse, false);
            }

            return Town.GetVillagerHome(Villager);
        }

        /// <summary>
        /// EdInitVilagerPosition past map 10, on a town map with no georama (Dark Heaven Castle's hall, Yellow Drops): each chosen villager stands
        /// at its VILLAGER record (GetPeoplePos: the record linked to its number) on a GROUND part, placed and turned with the part; one with no
        /// record is not drawn.
        /// </summary>
        public void PlaceOnFixedMap(List<DungeonSceneFunction> ListFunction, List<DungeonGroundPlace> ListGround)
        {
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                ActiveSlot.IsPlaced = false;
                if (!ActiveSlot.IsUsed)
                {
                    continue;
                }

                bool IsShown = false;
                foreach (DungeonSceneFunction ActiveFunction in ListFunction)
                {
                    if (IsShown || ActiveFunction.Kind != DungeonSceneFunction.VillagerKind || ActiveFunction.LinkNumber != ActiveSlot.Villager)
                    {
                        continue;
                    }

                    foreach (DungeonGroundPlace ActivePlace in ListGround)
                    {
                        if (ActivePlace.Name == ActiveFunction.PartName)
                        {
                            ActiveSlot.Position = Vector3.Transform(ActiveFunction.Position, ActivePlace.GetWorld());
                            ActiveSlot.Turn = MathHelper.WrapAngle(ActivePlace.Rotation.Y + ActiveFunction.Rotation.Y);
                            IsShown = true;
                            break;
                        }
                    }
                }

                ActiveSlot.IsPlaced = true;
                ActiveSlot.Walks = false;
                ActiveSlot.HomePosition = ActiveSlot.Position;
                ActiveSlot.HomeTurn = ActiveSlot.Turn;
                ActiveSlot.ClearSteps();
                ActiveSlot.IsSequenceEnabled = true;
                ActiveSlot.IsDrawEnabled = IsShown;
                ActiveSlot.Motion = GeoramaVillager.StandMotion;
            }
        }

        /// <summary>
        /// GetRandomVillager and GetRandomMoveVillager: one of the chosen not yet placed, at random, a walker only when asked.
        /// </summary>
        private GeoramaVillager PickUnplaced(bool IsWalkerOnly)
        {
            ListCandidate.Clear();
            for (int S = 0; S < SlotCount; ++S)
            {
                if (ArraySlot[S].IsUsed && !ArraySlot[S].IsPlaced && (!IsWalkerOnly || ArraySlot[S].Walks))
                {
                    ListCandidate.Add(S);
                }
            }

            if (ListCandidate.Count == 0)
            {
                return null;
            }

            return ArraySlot[ListCandidate[Randomizer.Next(ListCandidate.Count)]];
        }

        /// <summary>
        /// CEditGround::GetRandomPlanePos: a cell at random among those of every grid, two cells in from its edges, free or a road's, not
        /// raised, within Radius of Center (any distance when Radius is not above 0) and out of 200 of every place of ListAvoid, measured
        /// from the cell's corner; the result is its centre, at the first grid's height of that cell.
        /// </summary>
        private bool GetRandomPlanePos(GeoramaGround Ground, Vector3 Center, float Radius, out Vector3 Found)
        {
            Found = Vector3.Zero;
            ListCandidate.Clear();
            for (int A = 0; A < Ground.ListArea.Count; ++A)
            {
                GeoramaArea ActiveArea = Ground.ListArea[A];
                for (int X = EdgeCells; X < ActiveArea.Columns - EdgeCells; ++X)
                {
                    for (int Y = EdgeCells; Y < ActiveArea.Rows - EdgeCells; ++Y)
                    {
                        if (ActiveArea.GetPlacedIndex(X, Y) >= 0 && ActiveArea.GetExtra(X, Y) != (int)GeoramaMapInfo.PartSubtypes.Road)
                        {
                            continue;
                        }

                        Vector3 Corner = new Vector3(ActiveArea.Origin.X + X * ActiveArea.UnitSize, ActiveArea.GetAltitude(X, Y),
                            ActiveArea.Origin.Z + Y * ActiveArea.UnitSize);
                        if (Radius > 0f && !(Vector3.Distance(Center, Corner) <= Radius))
                        {
                            continue;
                        }

                        bool IsAvoided = false;
                        foreach (Vector3 ActiveAvoid in ListAvoid)
                        {
                            if (Vector3.Distance(ActiveAvoid, Corner) < AvoidRadius)
                            {
                                IsAvoided = true;
                                break;
                            }
                        }

                        if (IsAvoided || ActiveArea.GetAltitudeUnits(X, Y) > 0)
                        {
                            continue;
                        }

                        ListCandidate.Add((A << 16) | X | (Y << 8));
                    }
                }
            }

            if (ListCandidate.Count == 0)
            {
                return false;
            }

            int Cell = ListCandidate[Randomizer.Next(ListCandidate.Count)];
            int Column = Cell & 0xFF;
            int Row = (Cell >> 8) & 0xFF;
            GeoramaArea ChosenArea = Ground.ListArea[(Cell >> 16) & 0xFF];
            Found = new Vector3(ChosenArea.Origin.X + (Column + 0.5f) * ChosenArea.UnitSize, Ground.ListArea[0].GetAltitude(Column, Row),
                ChosenArea.Origin.Z + (Row + 0.5f) * ChosenArea.UnitSize);
            return true;
        }

        /// <summary>
        /// EdMoveVillager, a town tick: standing villagers are put back at their place, walkers hold near the player or pick their next hop;
        /// the two nearest in front of the camera within 150 fade in, the rest out; every slot plays its step and fades, and walkers keep to
        /// the ground (GetAlt, then the collision under them while drawn).
        /// </summary>
        public void Update(Vector3 PlayerPosition, Vector3 CameraPosition, Vector3 CameraDirection, GeoramaGround Ground, DungeonCollision Collision)
        {
            ListNearSlot.Clear();
            ListNearDistance.Clear();
            ListTalkingSlot.Clear();
            for (int S = 0; S < SlotCount; ++S)
            {
                GeoramaVillager ActiveSlot = ArraySlot[S];
                ActiveSlot.IsNearCamera = false;
                if (!ActiveSlot.IsPlaced)
                {
                    continue;
                }

                GeoramaVillagerHome Home = GetVillagerHome(ActiveSlot.Villager);
                if (Home.Plot >= 0 && !ActiveSlot.IsDrawEnabled)
                {
                    continue;
                }

                if (!ActiveSlot.Walks && Home.Plot >= 0 && (!Ground.ArrayPartState[Home.Plot].IsObtained || !IsElementSet(Home, Ground)))
                {
                    continue;
                }

                if (ActiveSlot.IsTalking)
                {
                    ActiveSlot.IsSequenceEnabled = false;
                    ListTalkingSlot.Add(S);
                    continue;
                }

                if (!ActiveSlot.Walks)
                {
                    ActiveSlot.Position = ActiveSlot.HomePosition;
                    ActiveSlot.Turn = ActiveSlot.HomeTurn;
                }
                else
                {
                    ActiveSlot.IsSequenceEnabled = true;
                    if (Vector3.Distance(PlayerPosition, ActiveSlot.Position) < FreezeDistance
                        || (HasSecondPlayer && Vector3.Distance(SecondPlayerPosition, ActiveSlot.Position) < FreezeDistance))
                    {
                        ActiveSlot.IsSequenceEnabled = false;
                        ActiveSlot.Motion = GeoramaVillager.StandMotion;
                    }

                    SetNextStep(ActiveSlot, Ground);
                }

                bool IsBeforeCamera = Vector3.Dot(ActiveSlot.Position - CameraPosition, CameraDirection) > 0f;
                float NearestDistance = Vector3.Distance(PlayerPosition, ActiveSlot.Position);
                if (HasSecondPlayer && Vector3.Dot(ActiveSlot.Position - SecondCameraPosition, SecondCameraDirection) > 0f)
                {
                    float SecondDistance = Vector3.Distance(SecondPlayerPosition, ActiveSlot.Position);
                    if (!IsBeforeCamera || SecondDistance < NearestDistance)
                    {
                        NearestDistance = SecondDistance;
                    }

                    IsBeforeCamera = true;
                }

                if (IsBeforeCamera)
                {
                    AddNear(S, NearestDistance);
                }
            }

            int ShownCount = NearCount;
            if (HasSecondPlayer)
            {
                ShownCount *= 2;
            }

            foreach (int TalkingSlot in ListTalkingSlot)
            {
                ArraySlot[TalkingSlot].IsNearCamera = true;
            }

            for (int N = 0; N < ListNearSlot.Count && N < ShownCount; ++N)
            {
                if (ListNearDistance[N] < NearDistance)
                {
                    ArraySlot[ListNearSlot[N]].IsNearCamera = true;
                }
            }

            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                ActiveSlot.PlayStep();
                ActiveSlot.StepAlpha();
                ActiveSlot.AreStepsHeard = false;
                if (!ActiveSlot.IsPlaced || !ActiveSlot.Walks)
                {
                    continue;
                }

                ActiveSlot.Position.Y = Ground.GetAltitude(ActiveSlot.Position);
                Vector3 HitPoint;
                int FootSound;
                int GroundKind;
                if (ActiveSlot.IsDrawn && Collision.GetFootHit(ActiveSlot.Position + new Vector3(0f, FootRise, 0f), FootDepth, DungeonCollision.TownMode,
                    out HitPoint, out FootSound, out GroundKind))
                {
                    ActiveSlot.Position.Y = HitPoint.Y;
                    ActiveSlot.AreStepsHeard = ActiveSlot.IsNearCamera;
                    if (ActiveSlot.Character != null)
                    {
                        ActiveSlot.Character.FootSound = FootSound;
                    }
                }
            }
        }

        /// <summary>
        /// An interior tick (EditInLoop's walk): its villagers stand in their motion, always shown.
        /// </summary>
        public void UpdateInterior()
        {
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                ActiveSlot.IsNearCamera = ActiveSlot.IsPlaced;
                ActiveSlot.AreStepsHeard = false;
                ActiveSlot.StepAlpha();
            }
        }

        /// <summary>
        /// Keeps ListNearSlot sorted by distance, nearest first.
        /// </summary>
        private void AddNear(int Slot, float Distance)
        {
            int Place = ListNearSlot.Count;
            while (Place > 0 && ListNearDistance[Place - 1] > Distance)
            {
                --Place;
            }

            ListNearSlot.Insert(Place, Slot);
            ListNearDistance.Insert(Place, Distance);
        }

        /// <summary>
        /// EdSetVillagerNextPos: once its queue is empty, the walker's next hop or wait.
        /// </summary>
        private void SetNextStep(GeoramaVillager Walker, GeoramaGround Ground)
        {
            if (Walker.HasStep)
            {
                return;
            }

            ListAvoid.Clear();
            foreach (GeoramaVillager ActiveSlot in ArraySlot)
            {
                if (ActiveSlot != Walker && ActiveSlot.IsUsed && ActiveSlot.IsDrawEnabled && ActiveSlot.Walks
                    && Vector3.Distance(ActiveSlot.Position, Walker.Position) <= NeighbourReach)
                {
                    ListAvoid.Add(ActiveSlot.Position - Walker.Position);
                }
            }

            int Facing = GetFacingQuarter(Walker.Turn);
            int[] ArrayWeight = new int[ArrayHopWeight.Length + 1];
            ArrayWeight[ArrayHopWeight.Length] = WaitWeight;
            int Total = WaitWeight;
            GeoramaPlacedPart CurrentPart = Ground.GetPartAt(Walker.Position);
            for (int K = 0; K < ArrayHop.Length; ++K)
            {
                Vector3 Hop = ArrayHop[(K + Facing) & 3];
                Vector3 Destination = Walker.Position + Hop;
                bool IsBlocked = false;
                foreach (Vector3 ActiveNeighbour in ListAvoid)
                {
                    if ((int)Vector3.Dot(ActiveNeighbour, Hop) > 0)
                    {
                        IsBlocked = true;
                        break;
                    }
                }

                if (IsBlocked || !IsInPartsBox(Ground, Destination))
                {
                    continue;
                }

                GeoramaPlacedPart NextPart = Ground.GetPartAt(Destination);
                int Weight = ArrayHopWeight[K];
                if (NextPart == null && Ground.GetAreaIndex(Destination) >= 0)
                {
                    Weight = Math.Max(1, Weight / OpenGroundShare);
                    Total += Weight;
                    ArrayWeight[K] = Weight;
                }

                if (NextPart != null && (NextPart.Subtype == GeoramaMapInfo.PartSubtypes.Road || (CurrentPart != null
                    && CurrentPart.Subtype != GeoramaMapInfo.PartSubtypes.Bridge && NextPart.Subtype == GeoramaMapInfo.PartSubtypes.Bridge)))
                {
                    Total += Weight;
                    ArrayWeight[K] = Weight;
                }
            }

            for (int W = 0; W < ArrayWeight.Length; ++W)
            {
                ArrayWeight[W] = ArrayWeight[W] * Percent / Total;
            }

            for (int W = 1; W < ArrayWeight.Length; ++W)
            {
                ArrayWeight[W] += ArrayWeight[W - 1];
            }

            for (int W = 0; W < ArrayWeight.Length; ++W)
            {
                if (ArrayWeight[W] == 0)
                {
                    ArrayWeight[W] = -1;
                }
            }

            int Drawn = Randomizer.Next(Percent);
            for (int K = 0; K < ArrayHop.Length; ++K)
            {
                if (Drawn < ArrayWeight[K])
                {
                    Walker.SetStep(Walker.Position + ArrayHop[(K + Facing) & 3], Walker.MoveSpeed);
                    return;
                }
            }

            Walker.SetWait(IdleTicks);
        }

        /// <summary>
        /// The editsys message of a villager's name.
        /// </summary>
        public static int GetNameMessage(int TownNumber, int Villager)
        {
            return FirstNameMessage + TownNumber * TownNameMessageCount + Villager;
        }

        /// <summary>
        /// Whether a villager not drawn gets the mark over where it stands (EdDrawSysCursor: all but Muska Racka's Gron).
        /// </summary>
        public static bool HasFarMark(int TownNumber, int Villager)
        {
            return TownNumber != GeoramaTown.MuskaRackaTown || Villager != UnmarkedMuskaVillager;
        }

        /// <summary>
        /// The quarter of the grid a turn faces: 0 toward +Z, 1 +X, 2 -Z, 3 -X.
        /// </summary>
        public static int GetFacingQuarter(float Turn)
        {
            if (Turn >= -QuarterTurn && Turn < QuarterTurn)
            {
                return 0;
            }

            if (Turn >= QuarterTurn && Turn < ThreeQuarterTurn)
            {
                return 1;
            }

            if (Turn >= ThreeQuarterTurn || Turn < -ThreeQuarterTurn)
            {
                return 2;
            }

            return 3;
        }

        /// <summary>
        /// CEditGround::GetPartsBox, widened by 200: from the origin of the grid under the place to the far side of its last cell holding a part.
        /// Off the grids the box is a point at the origin.
        /// </summary>
        public static bool IsInPartsBox(GeoramaGround Ground, Vector3 Destination)
        {
            int AreaIndex = Ground.GetAreaIndex(Destination);
            Vector3 Minimum = Vector3.Zero;
            Vector3 Maximum = Vector3.Zero;
            if (AreaIndex >= 0)
            {
                GeoramaArea ActiveArea = Ground.ListArea[AreaIndex];
                int MaximumX = 0;
                int MaximumY = 0;
                for (int X = 0; X < ActiveArea.Columns; ++X)
                {
                    for (int Y = 0; Y < ActiveArea.Rows; ++Y)
                    {
                        if (ActiveArea.GetPlacedIndex(X, Y) >= 0)
                        {
                            MaximumX = Math.Max(MaximumX, X);
                            MaximumY = Math.Max(MaximumY, Y);
                        }
                    }
                }

                Minimum = ActiveArea.Origin;
                Maximum = ActiveArea.Origin + new Vector3((MaximumX + 1) * ActiveArea.UnitSize, 0f, (MaximumY + 1) * ActiveArea.UnitSize);
            }

            return Destination.X <= Maximum.X + BoxMargin && Destination.X >= Minimum.X - BoxMargin && Destination.Z <= Maximum.Z + BoxMargin
                && Destination.Z >= Minimum.Z - BoxMargin;
        }

        /// <summary>
        /// EdSearchNearNPC: the slot of the nearest villager the player can talk to, or NoSlot: shown, within the player's height up or down,
        /// within 5 plus 1.2 times its width on the ground, and a standing one only from its front half.
        /// </summary>
        public int FindTalkTarget(Vector3 PlayerPosition)
        {
            int Found = NoSlot;
            float FoundDistance = 0f;
            for (int S = 0; S < SlotCount; ++S)
            {
                GeoramaVillager ActiveSlot = ArraySlot[S];
                ActiveSlot.IsTalkTarget = false;
                if (!ActiveSlot.IsUsed || !ActiveSlot.IsPlaced || !ActiveSlot.IsDrawEnabled || !ActiveSlot.IsTalkable)
                {
                    continue;
                }

                if (Math.Abs(PlayerPosition.Y - ActiveSlot.Position.Y) > PlayerBodyHeight)
                {
                    continue;
                }

                Vector3 Offset = PlayerPosition - ActiveSlot.Position;
                Offset.Y = 0f;
                float Distance = Offset.Length();
                if (Distance > TalkReach + TalkReachPerWidth * ActiveSlot.Width)
                {
                    continue;
                }

                if (!ActiveSlot.Walks && !ActiveSlot.IsTalkFromAnySide
                    && !GeoramaDoor.IsAngleWithin((float)Math.Atan2(Offset.X, Offset.Z), ActiveSlot.Turn, MathHelper.PiOver2))
                {
                    continue;
                }

                if (Found == NoSlot || Distance < FoundDistance)
                {
                    Found = S;
                    FoundDistance = Distance;
                }
            }

            if (Found != NoSlot)
            {
                ArraySlot[Found].IsTalkTarget = true;
            }

            return Found;
        }

        /// <summary>
        /// The slot holding the villager, or NoSlot.
        /// </summary>
        public int GetSlotOf(int Villager)
        {
            for (int S = 0; S < SlotCount; ++S)
            {
                if (ArraySlot[S].IsUsed && ArraySlot[S].Villager == Villager)
                {
                    return S;
                }
            }

            return NoSlot;
        }
    }
}
