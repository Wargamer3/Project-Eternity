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

        readonly DungeonRun Run;
        readonly DungeonFloor Floor;
        readonly DungeonFloorPlan Plan;
        // Creatures drawn by hand wait where they were drawn, and the others out of sight of the stairs when they can.
        readonly bool IsDrawn;
        readonly int CharacterLevel;
        readonly int CharacterCount;
        readonly Random Dice;
        readonly Dictionary<DungeonTheme, DungeonMonsters> DicMonstersByTheme;
        readonly DungeonTreasure Treasure;
        readonly DungeonSight Sight;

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
            foreach (int GuardedRoom in ListGuardedRoom)
            {
                ReplaceGuards(GuardedRoom, GetThreat(GuardedRoom == ListGuardedRoom[0]));
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (HoldsPlainGoods(FloorChest))
                {
                    FloorChest.Item = Treasure.Choose();
                    FloorChest.Amount = 1;
                }
            }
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

        int GetArea(int Room)
        {
            // The halls between the rooms.
            if (Room < 0)
            {
                return 0;
            }

            return Floor.Rooms[Room].Width * Floor.Rooms[Room].Height;
        }

        // Easy fights on the first floor, and the hardest one in the largest room of the last. The deeper wings are a step above.
        EncounterBudget.Threats GetThreat(bool IsLargestRoom)
        {
            EncounterBudget.Threats Threat = EncounterBudget.Threats.Moderate;
            if (Floor.Index == 0)
            {
                Threat = EncounterBudget.Threats.Low;
            }
            else if (Floor.Index == Run.FloorCount - 1 && IsLargestRoom)
            {
                Threat = EncounterBudget.Threats.Severe;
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

        void ReplaceGuards(int GuardedRoom, EncounterBudget.Threats Threat)
        {
            DungeonSpawn FirstGuard = null;
            for (int S = Floor.Spawns.Count - 1; S >= 0; S--)
            {
                if (IsPlainGuard(Floor.Spawns[S]) && GetRoom(Floor.Spawns[S]) == GuardedRoom)
                {
                    FirstGuard = Floor.Spawns[S];
                    Floor.Spawns.RemoveAt(S);
                }
            }

            List<DungeonCell> ListPost = GetPosts(GetWaitingCell(Floor.At(FirstGuard.X, FirstGuard.Y)));
            List<BestiaryEntry> ListCreature = GetMonsters(Plan.GetTheme(ListPost[0])).ChooseGroup(Threat, ListPost.Count);
            for (int C = 0; C < ListCreature.Count; C++)
            {
                Floor.Spawns.Add(CreateSpawn(ListCreature[C], ListPost[C], FirstGuard.Purse));
            }
        }

        // The guard stays in its room, unless the stairs show all of it: its group then waits in the nearest room without creatures.
        DungeonCell GetWaitingCell(DungeonCell GuardCell)
        {
            if (IsDrawn || GetHiddenCells(GetFreeCells(GuardCell)).Count > 0)
            {
                return GuardCell;
            }

            DungeonCell NearestCell = GuardCell;
            int NearestDistance = int.MaxValue;
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                int Distance = GetDistance(FloorCell, GuardCell.X, GuardCell.Y);
                if (Distance < NearestDistance && FloorCell.RoomId >= 0 && IsPost(FloorCell) && !HasCreatures(FloorCell.RoomId) && !Sight.IsSeenFromStairs(FloorCell))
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
        List<DungeonCell> GetPosts(DungeonCell GuardCell)
        {
            bool IsDrawnInSight = IsDrawn && Sight.IsSeenFromStairs(GuardCell);
            List<DungeonCell> ListChoice = GetHiddenCells(GetFreeCells(GuardCell));
            if (IsDrawnInSight || ListChoice.Count == 0)
            {
                ListChoice = GetFreeCells(GuardCell);
            }

            List<DungeonCell> ListPost = new List<DungeonCell>();
            if (IsDrawn || ListChoice.Count == 0 || ListChoice.Contains(GuardCell))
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
            return Cell.Role == DungeonRole.Floor && !Cell.Reserved && IsFree(Cell);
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
            CreatedSpawn.Body.Position = new Vector3((Post.X + 0.5f) * DungeonView.Cell, (Post.Y + 0.5f) * DungeonView.Cell, Post.Height * DungeonView.Rise);
            return CreatedSpawn;
        }
    }
}
