using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a floor its creatures and its treasures the first time a group comes to it, for the level and the number of its characters.
    // The generator says which rooms are guarded and where the chests stand.
    public sealed class DungeonPopulation
    {
        // How many cells apart two creatures wait: enough for a Large one, which takes four squares.
        const int Spacing = 2;
        // How many cells from the first creature of a group the others wait.
        const int Spread = 5;
        const int LargestPatrol = 4;
        // What a creature on patrol has on it on the first floor.
        const int PatrolPurse = 8;

        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonFloorPlan Plan;
        // Whether the whole floor is drawn by hand.
        readonly bool IsDrawn;
        readonly int CharacterLevel;
        readonly int CharacterCount;
        readonly Random Dice;
        readonly Dictionary<DungeonTheme, DungeonMonsters> DicMonstersByTheme;
        readonly DungeonTreasure Treasure;
        readonly DungeonSight Sight;
        // Where people get to while the gates are closed.
        readonly HashSet<DungeonCell> SetReachedCell;
        // The ground under what stands in the open: no creature waits there.
        readonly HashSet<DungeonCell> SetCenterpieceCell;

        public DungeonPopulation(DungeonRun Run, DungeonFloor Floor, int CharacterLevel, int CharacterCount)
        {
            this.Run = Run;
            this.Floor = Floor;
            this.CharacterLevel = CharacterLevel;
            this.CharacterCount = CharacterCount;
            Plan = new DungeonFloorPlan(Floor);
            IsDrawn = Run.Drawing != null;
            Dice = new Random(Floor.VisualSeed);
            DicMonstersByTheme = new Dictionary<DungeonTheme, DungeonMonsters>();
            Treasure = new DungeonTreasure(CharacterLevel, Dice);
            Sight = new DungeonSight(Plan);
            SetReachedCell = new DungeonGateFinder(Floor).GetReachedCells(Floor.At(Floor.EntryX, Floor.EntryY));
            SetCenterpieceCell = new DungeonCenterpieceLayout(Plan, new DungeonClearance(Plan, new DungeonFurnishing(Plan))).SetCell;
        }

        public static bool IsNeeded(DungeonFloor Floor)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (IsPlainGuard(WaitingSpawn))
                {
                    return true;
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (HoldsPlainGoods(FloorChest))
                {
                    return true;
                }
            }

            return false;
        }

        public void Populate()
        {
            List<int> ListGuardedRoom = GetGuardedRooms();
            int ChiefRoom = GetChiefRoom(ListGuardedRoom);
            foreach (int GuardedRoom in ListGuardedRoom)
            {
                ReplaceGuards(GuardedRoom, GuardedRoom == ChiefRoom);
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (HoldsPlainGoods(FloorChest))
                {
                    DungeonCell ChestCell = Floor.At(FloorChest.X, FloorChest.Y);
                    FloorChest.Item = Treasure.Choose(GetRoomKind(ChestCell), ChiefRoom >= 0 && ChestCell.RoomId == ChiefRoom);
                    FloorChest.Amount = 1;
                }
            }

            foreach (PatrolRoute Route in Floor.GetPatrolRoutes())
            {
                AddPatrol(Route);
            }
        }

        // A small group that goes a round on an open floor. It waits at the first stop.
        void AddPatrol(PatrolRoute Route)
        {
            List<DungeonCell> ListPost = GetPatrolPosts(Route);
            if (ListPost.Count == 0)
            {
                return;
            }

            DungeonTheme Theme = Plan.GetTheme(ListPost[0]);
            EncounterBudget.Threats Threat = EncounterBudget.Threats.Low;
            if (Run.Wing > 0)
            {
                Threat++;
            }

            List<BestiaryEntry> ListCreature = GetMonsters(Theme).ChooseGroup(Threat, Math.Min(LargestPatrol, ListPost.Count), Theme.GetPatrolKind(Route.Kind), false);
            for (int C = 0; C < ListCreature.Count; C++)
            {
                Floor.Spawns.Add(CreateSpawn(ListCreature[C], ListPost[C], PatrolPurse + Floor.Index));
            }
        }

        // The cells around the first stop, the nearest first.
        List<DungeonCell> GetPatrolPosts(PatrolRoute Route)
        {
            Point FirstStop = Route.GetFirstStop();
            List<DungeonCell> ListNearCell = new List<DungeonCell>();
            foreach (DungeonCell NearCell in Floor.Cells)
            {
                bool IsGround = NearCell.Role == DungeonRole.Floor && SetReachedCell.Contains(NearCell) && !SetCenterpieceCell.Contains(NearCell);
                if (IsGround && Route.StartsAt(NearCell) && IsFree(NearCell))
                {
                    ListNearCell.Add(NearCell);
                }
            }

            ListNearCell.Sort((First, Second) => GetDistance(First, FirstStop.X, FirstStop.Y).CompareTo(GetDistance(Second, FirstStop.X, FirstStop.Y)));
            List<DungeonCell> ListPost = new List<DungeonCell>();
            foreach (DungeonCell NearCell in ListNearCell)
            {
                if (IsApart(NearCell, ListPost))
                {
                    ListPost.Add(NearCell);
                }
            }

            return ListPost;
        }

        // A guard the generator put there, before it is any creature of the bestiary.
        static bool IsPlainGuard(DungeonSpawn WaitingSpawn)
        {
            return WaitingSpawn.Kind == DungeonPersonKind.Monster && WaitingSpawn.HP > 0 && DungeonMonsters.GetCreature(WaitingSpawn.Name) == null;
        }

        static bool HoldsPlainGoods(DungeonObject FloorChest)
        {
            return !FloorChest.Opened && !DungeonTreasure.IsTreasure(FloorChest.Item);
        }

        int GetRoom(DungeonSpawn WaitingSpawn)
        {
            return Floor.At(WaitingSpawn.X, WaitingSpawn.Y).RoomId;
        }

        // The rooms with plain guards left, the largest first.
        List<int> GetGuardedRooms()
        {
            List<int> ListRoom = new List<int>();
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (!IsPlainGuard(WaitingSpawn) || ListRoom.Contains(GetRoom(WaitingSpawn)))
                {
                    continue;
                }

                int GuardedRoom = GetRoom(WaitingSpawn);
                int Rank = 0;
                while (Rank < ListRoom.Count && GetArea(ListRoom[Rank]) >= GetArea(GuardedRoom))
                {
                    Rank++;
                }

                ListRoom.Insert(Rank, GuardedRoom);
            }

            return ListRoom;
        }

        // The room where the chief of the dungeon waits, on its last floor: the lair, or in a drawn dungeon the guarded room furthest from the stairs, one with a chest first.
        // -1 on the other floors.
        int GetChiefRoom(List<int> ListGuardedRoom)
        {
            int ChiefRoom = -1;
            if (Floor.Index != Run.FloorCount - 1)
            {
                return ChiefRoom;
            }

            int[] ArrayDistance = DungeonGenerator.Distances(Floor);
            int HighestScore = -1;
            foreach (int GuardedRoom in ListGuardedRoom)
            {
                // The halls between the rooms hold no chief.
                if (GuardedRoom < 0)
                {
                    continue;
                }

                Point Center = Floor.Rooms[GuardedRoom].Center;
                int Score = Math.Max(0, ArrayDistance[Center.Y * Floor.Width + Center.X]);
                if (HasChest(GuardedRoom))
                {
                    Score += ArrayDistance.Length;
                }

                if (Floor.RoomDetails[GuardedRoom].Purpose == DungeonPurpose.Lair)
                {
                    Score += ArrayDistance.Length * 2;
                }

                if (Score > HighestScore)
                {
                    HighestScore = Score;
                    ChiefRoom = GuardedRoom;
                }
            }

            return ChiefRoom;
        }

        bool HasChest(int Room)
        {
            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (Floor.At(FloorChest.X, FloorChest.Y).RoomId == Room)
                {
                    return true;
                }
            }

            return false;
        }

        // What the room of the cell is like. The halls are like no room.
        DungeonRoomKind GetRoomKind(DungeonCell Cell)
        {
            if (Cell.RoomId < 0)
            {
                return Plan.GetTheme(Cell).PlainRoom;
            }

            return Floor.GetRoomKind(Cell.RoomId);
        }

        int GetArea(int Room)
        {
            // The halls between the rooms.
            if (Room < 0)
            {
                return 0;
            }

            return Floor.Rooms[Room].Width * Floor.Rooms[Room].Height;
        }

        // Easy fights on the first floor, and the hardest one with the chief. The deeper wings are a step above.
        EncounterBudget.Threats GetThreat(bool HasChief)
        {
            EncounterBudget.Threats Threat = EncounterBudget.Threats.Moderate;
            if (HasChief && Run.FloorCount > 1)
            {
                Threat = EncounterBudget.Threats.Severe;
            }
            else if (Floor.Index == 0 && !HasChief)
            {
                Threat = EncounterBudget.Threats.Low;
            }

            if (Run.Wing > 0)
            {
                Threat++;
            }

            return Threat;
        }

        // Those that live in rooms of the theme.
        DungeonMonsters GetMonsters(DungeonTheme Theme)
        {
            if (!DicMonstersByTheme.ContainsKey(Theme))
            {
                DicMonstersByTheme.Add(Theme, new DungeonMonsters(Theme, CharacterLevel, CharacterCount, Dice));
            }

            return DicMonstersByTheme[Theme];
        }

        void ReplaceGuards(int GuardedRoom, bool HasChief)
        {
            DungeonSpawn FirstGuard = null;
            bool HoldsKey = false;
            for (int S = Floor.Spawns.Count - 1; S >= 0; S--)
            {
                if (IsPlainGuard(Floor.Spawns[S]) && GetRoom(Floor.Spawns[S]) == GuardedRoom)
                {
                    FirstGuard = Floor.Spawns[S];
                    HoldsKey = HoldsKey || FirstGuard.HoldsKey;
                    Floor.Spawns.RemoveAt(S);
                }
            }

            List<DungeonCell> ListPost = GetPosts(GetWaitingCell(Floor.At(FirstGuard.X, FirstGuard.Y)), HasChief);
            DungeonMonsters Monsters = GetMonsters(Plan.GetTheme(ListPost[0]));
            List<BestiaryEntry> ListCreature = Monsters.ChooseGroup(GetThreat(HasChief), ListPost.Count, GetRoomKind(ListPost[0]), HasChief);
            for (int C = 0; C < ListCreature.Count; C++)
            {
                Floor.Spawns.Add(CreateSpawn(ListCreature[C], ListPost[C], FirstGuard.Purse));
            }

            GiveKey(ListCreature, HoldsKey);
        }

        // The strongest of the group that just came keeps it.
        void GiveKey(List<BestiaryEntry> ListCreature, bool HoldsKey)
        {
            int StrongestIndex = 0;
            for (int C = 1; C < ListCreature.Count; C++)
            {
                if (ListCreature[C].Level > ListCreature[StrongestIndex].Level)
                {
                    StrongestIndex = C;
                }
            }

            Floor.Spawns[Floor.Spawns.Count - ListCreature.Count + StrongestIndex].HoldsKey = HoldsKey;
        }

        // Creatures drawn by hand wait where they were drawn, and the others out of sight of the stairs when they can. Whoever drew a single room did not know where the stairs would be.
        bool IsPlaced(DungeonCell GuardCell)
        {
            DungeonRoomDrawing RoomDrawing = GetRoomKind(GuardCell).Drawing;
            bool IsRoomDrawn = RoomDrawing != null && RoomDrawing.HasMark(DungeonDrawnMark.Kinds.Creatures);
            return IsDrawn || (IsRoomDrawn && !Sight.IsSeenFromStairs(GuardCell));
        }

        // The guard stays in its room, unless the stairs show all of it: its group then waits in the nearest room without creatures.
        DungeonCell GetWaitingCell(DungeonCell GuardCell)
        {
            if (IsPlaced(GuardCell) || GetHiddenCells(GetFreeCells(GuardCell)).Count > 0)
            {
                return GuardCell;
            }

            DungeonCell NearestCell = GuardCell;
            int NearestDistance = int.MaxValue;
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                int Distance = GetDistance(FloorCell, GuardCell.X, GuardCell.Y);
                bool IsHidden = FloorCell.RoomId >= 0 && IsPost(FloorCell) && SetReachedCell.Contains(FloorCell) && !Sight.IsSeenFromStairs(FloorCell);
                if (Distance < NearestDistance && IsHidden && !HasCreatures(FloorCell.RoomId))
                {
                    NearestCell = FloorCell;
                    NearestDistance = Distance;
                }
            }

            return NearestCell;
        }

        bool HasCreatures(int Room)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster && GetRoom(WaitingSpawn) == Room)
                {
                    return true;
                }
            }

            return false;
        }

        // The cells for the largest group the room of the guard holds, the others around the first. Out of sight of the stairs when there are such cells,
        // unless the drawing itself puts the guard in sight of them.
        List<DungeonCell> GetPosts(DungeonCell GuardCell, bool HasChief)
        {
            bool IsGuardPlaced = IsPlaced(GuardCell);
            bool IsDrawnInSight = IsGuardPlaced && Sight.IsSeenFromStairs(GuardCell);
            List<DungeonCell> ListChoice = GetHiddenCells(GetFreeCells(GuardCell));
            if (IsDrawnInSight || ListChoice.Count == 0)
            {
                ListChoice = GetFreeCells(GuardCell);
            }

            List<DungeonCell> ListPost = new List<DungeonCell>();
            if (HasChief && !IsGuardPlaced && ListChoice.Count > 0)
            {
                ListPost.Add(GetChiefPost(ListChoice));
            }
            else if (IsGuardPlaced || ListChoice.Count == 0 || ListChoice.Contains(GuardCell))
            {
                ListPost.Add(GuardCell);
            }
            else
            {
                ListPost.Add(ListChoice[Dice.Next(ListChoice.Count)]);
            }

            while (ListPost.Count < DungeonMonsters.LargestGroup && ListChoice.Count > 0)
            {
                DungeonCell Choice = ListChoice[Dice.Next(ListChoice.Count)];
                ListChoice.Remove(Choice);
                if (GetDistance(Choice, ListPost[0].X, ListPost[0].Y) <= Spread && IsApart(Choice, ListPost))
                {
                    ListPost.Add(Choice);
                }
            }

            return ListPost;
        }

        // The cell with the most room around it, the nearest to the middle of its room among them.
        DungeonCell GetChiefPost(List<DungeonCell> ListChoice)
        {
            Point Middle = Floor.Rooms[ListChoice[0].RoomId].Center;
            DungeonCell ChiefPost = ListChoice[0];
            int MostOpenCells = -1;
            int NearestDistance = int.MaxValue;
            foreach (DungeonCell FreeCell in ListChoice)
            {
                int OpenCellCount = CountOpenCells(FreeCell);
                int Distance = GetDistance(FreeCell, Middle.X, Middle.Y);
                if (OpenCellCount > MostOpenCells || (OpenCellCount == MostOpenCells && Distance < NearestDistance))
                {
                    ChiefPost = FreeCell;
                    MostOpenCells = OpenCellCount;
                    NearestDistance = Distance;
                }
            }

            return ChiefPost;
        }

        // How many of the cells around this one have neither a wall nor furniture.
        int CountOpenCells(DungeonCell Cell)
        {
            int OpenCellCount = 0;
            for (int Y = Cell.Y - 1; Y <= Cell.Y + 1; Y++)
            {
                for (int X = Cell.X - 1; X <= Cell.X + 1; X++)
                {
                    if (!Floor.IsSolid(X, Y) && !SetCenterpieceCell.Contains(Floor.At(X, Y)))
                    {
                        OpenCellCount++;
                    }
                }
            }

            return OpenCellCount;
        }

        // Where creatures can wait in the room of the guard.
        List<DungeonCell> GetFreeCells(DungeonCell GuardCell)
        {
            List<DungeonCell> ListFree = new List<DungeonCell>();
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId == GuardCell.RoomId && RoomCell.Height == GuardCell.Height && IsPost(RoomCell))
                {
                    ListFree.Add(RoomCell);
                }
            }

            return ListFree;
        }

        // Those out of sight of who arrives by the stairs.
        List<DungeonCell> GetHiddenCells(List<DungeonCell> ListCell)
        {
            List<DungeonCell> ListHidden = new List<DungeonCell>();
            foreach (DungeonCell FreeCell in ListCell)
            {
                if (!Sight.IsSeenFromStairs(FreeCell))
                {
                    ListHidden.Add(FreeCell);
                }
            }

            return ListHidden;
        }

        // Whether a creature can wait on the cell.
        bool IsPost(DungeonCell Cell)
        {
            return Cell.Role == DungeonRole.Floor && !Cell.Reserved && !SetCenterpieceCell.Contains(Cell) && IsFree(Cell);
        }

        bool IsFree(DungeonCell Cell)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (GetDistance(Cell, WaitingSpawn.X, WaitingSpawn.Y) < Spacing)
                {
                    return false;
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (GetDistance(Cell, FloorChest.X, FloorChest.Y) < Spacing)
                {
                    return false;
                }
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                if (GetDistance(Cell, FloorFountain.X, FloorFountain.Y) < Spacing)
                {
                    return false;
                }
            }

            return true;
        }

        static bool IsApart(DungeonCell Cell, List<DungeonCell> ListPost)
        {
            foreach (DungeonCell Post in ListPost)
            {
                if (GetDistance(Cell, Post.X, Post.Y) < Spacing)
                {
                    return false;
                }
            }

            return true;
        }

        // In cells, a diagonal one counting as one.
        static int GetDistance(DungeonCell Cell, int X, int Y)
        {
            return Math.Max(Math.Abs(Cell.X - X), Math.Abs(Cell.Y - Y));
        }

        static DungeonSpawn CreateSpawn(BestiaryEntry Creature, DungeonCell Post, int Purse)
        {
            DungeonSpawn CreatedSpawn = new DungeonSpawn();
            CreatedSpawn.X = Post.X;
            CreatedSpawn.Y = Post.Y;
            CreatedSpawn.Kind = DungeonPersonKind.Monster;
            CreatedSpawn.Name = Creature.Name;
            CreatedSpawn.HP = Creature.HitPoints;
            CreatedSpawn.Purse = Purse;
            CreatedSpawn.Body = Spellcast.Unlisted(Creature.Name);
            CreatedSpawn.Body.MaxHP = Creature.HitPoints;
            CreatedSpawn.Body.CurrentHP = Creature.HitPoints;
            return CreatedSpawn;
        }
    }
}
