using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the game keeps of one dungeon for its entrance board (CDngStatusData): the deepest floor entered, counted from 0 (floor_reached,
    /// raised by SetNowFloor, -1 before the first visit), the monsters killed on each floor (kills, raised by AddKills on every kill), and
    /// its Atla: eight slots per floor (atra_grid) and what is left of each line of the dungeon's Atla table (atra_registry).
    /// A slot is empty (-1), waits for an Atla of the floor's half (-2), holds a fixed line of the table, or was collected (-3).
    /// Bright Sky keeps them for the session; the Atla collected stand in for the town's (GetAtraTipNowHave).
    /// </summary>
    public class DungeonRecord
    {
        public const int NotEntered = -1;
        public const int AtlaSlotCount = 8;
        public const int EmptyAtlaSlot = -1;
        public const int DrawnAtlaSlot = -2;
        public const int CollectedAtlaSlot = -3;
        public const int RegistryCount = 100;
        public const int NoAtla = -1;

        public int FloorReached;
        public readonly int[] ArrayKills;

        /// <summary>
        /// atra_grid: the slots of each floor, counted from 0.
        /// </summary>
        public readonly int[][] ArrayAtlaSlot;

        /// <summary>
        /// atra_registry: per line of the Atla table, the Atla (NoAtla once all are collected), its floor as the table gives it, and how many
        /// are still to be found.
        /// </summary>
        public readonly int[] ArrayRegistryId;
        public readonly int[] ArrayRegistryFloor;
        public readonly int[] ArrayRegistryCount;

        /// <summary>
        /// The Atla collected, by their number in the town (CHK_ATRA_HAVE).
        /// </summary>
        public readonly HashSet<int> SetCollectedAtlaId;

        public DungeonRecord(int FloorCount)
        {
            FloorReached = NotEntered;
            ArrayKills = new int[FloorCount];
            ArrayAtlaSlot = new int[FloorCount][];
            for (int F = 0; F < FloorCount; ++F)
            {
                ArrayAtlaSlot[F] = new int[AtlaSlotCount];
                for (int S = 0; S < AtlaSlotCount; ++S)
                {
                    ArrayAtlaSlot[F][S] = EmptyAtlaSlot;
                }
            }

            ArrayRegistryId = new int[RegistryCount];
            ArrayRegistryFloor = new int[RegistryCount];
            ArrayRegistryCount = new int[RegistryCount];
            for (int R = 0; R < RegistryCount; ++R)
            {
                ArrayRegistryId[R] = NoAtla;
            }

            SetCollectedAtlaId = new HashSet<int>();
        }

        /// <summary>
        /// SetNowFloor: entering a floor, counted from 1, makes it the deepest reached when it lies deeper.
        /// </summary>
        public void EnterFloor(int FloorNumber)
        {
            if (FloorNumber - 1 > FloorReached)
            {
                FloorReached = FloorNumber - 1;
            }
        }

        /// <summary>
        /// AddKills: a monster killed on a floor counted from 1.
        /// </summary>
        public void AddKill(int FloorNumber)
        {
            if (FloorNumber >= 1 && FloorNumber <= ArrayKills.Length)
            {
                ++ArrayKills[FloorNumber - 1];
            }
        }

        /// <summary>
        /// BtAtraListMake, on the first visit: each fixed Atla takes a slot of its floor; each Atla of a half takes, as many times as its count,
        /// a slot waiting on a floor drawn in its half (the upper half from floor 0 to the centre floor less 2, the lower half from the centre
        /// floor to the last floor less 2) that has a free slot and may hold Atla. Then the table's lines are registered with their counts.
        /// A half with no floor left to take one leaves the rest out, where the game would draw forever.
        /// </summary>
        public void MakeAtlaList(DungeonDefinition Dungeon, Random AtlaRandom)
        {
            int UpperCount = 0;
            int LowerCount = 0;
            for (int A = 0; A < Dungeon.ListAtla.Count && A < RegistryCount; ++A)
            {
                DungeonAtla ActiveAtla = Dungeon.ListAtla[A];
                if (ActiveAtla.Floor == DungeonAtla.UpperFloors)
                {
                    UpperCount += ActiveAtla.Count;
                }
                else if (ActiveAtla.Floor == DungeonAtla.LowerFloors)
                {
                    LowerCount += ActiveAtla.Count;
                }
                else
                {
                    AddAtlaSlot(ActiveAtla.Floor - 1, A);
                }
            }

            int UpperRange = Dungeon.AtlaCenterFloor - 1;
            int LowerRange = Dungeon.AtlaLastFloor - Dungeon.AtlaCenterFloor - 1;
            for (int A = 0; A < UpperCount && HasDrawFloor(Dungeon, 0, UpperRange); ++A)
            {
                DrawAtlaFloor(Dungeon, AtlaRandom, 0, UpperRange);
            }

            for (int A = 0; A < LowerCount && HasDrawFloor(Dungeon, Dungeon.AtlaCenterFloor, LowerRange); ++A)
            {
                DrawAtlaFloor(Dungeon, AtlaRandom, Dungeon.AtlaCenterFloor, LowerRange);
            }

            for (int A = 0; A < Dungeon.ListAtla.Count && A < RegistryCount; ++A)
            {
                ArrayRegistryId[A] = Dungeon.ListAtla[A].Id;
                ArrayRegistryFloor[A] = Dungeon.ListAtla[A].Floor;
                ArrayRegistryCount[A] = Dungeon.ListAtla[A].Count;
            }
        }

        /// <summary>
        /// BtAtraFloorCyoice: the lines of the Atla lying on a floor counted from 0. The fixed ones stay; each waiting slot draws a line of the
        /// floor's half that still has Atla to find, a line given once per slot on this floor only. Collected slots give nothing.
        /// </summary>
        public List<int> ChooseFloorAtla(DungeonDefinition Dungeon, int FloorIndex, Random AtlaRandom)
        {
            List<int> ListAtlaNumber = new List<int>();
            if (FloorIndex < 0 || FloorIndex >= ArrayAtlaSlot.Length)
            {
                return ListAtlaNumber;
            }

            int[] ArrayCount = new int[RegistryCount];
            Array.Copy(ArrayRegistryCount, ArrayCount, RegistryCount);
            int Half = DungeonAtla.UpperFloors;
            if (FloorIndex > Dungeon.AtlaCenterFloor - 1)
            {
                Half = DungeonAtla.LowerFloors;
            }

            for (int S = 0; S < AtlaSlotCount; ++S)
            {
                int Slot = ArrayAtlaSlot[FloorIndex][S];
                if (Slot >= 0)
                {
                    ListAtlaNumber.Add(Slot);
                }
                else if (Slot == DrawnAtlaSlot && HasLineLeft(ArrayCount, Half))
                {
                    ListAtlaNumber.Add(DrawLine(ArrayCount, Half, AtlaRandom));
                }
            }

            return ListAtlaNumber;
        }

        /// <summary>
        /// GetAtraData, on taking an Atla of a floor counted from 0: its fixed slot, else the first waiting one, is collected and its line has
        /// one fewer to find (none left frees it). The Atla counts as the town's.
        /// </summary>
        public void CollectAtla(int FloorIndex, int AtlaNumber)
        {
            if (AtlaNumber < 0 || AtlaNumber >= RegistryCount)
            {
                return;
            }

            if (ArrayRegistryId[AtlaNumber] != NoAtla)
            {
                SetCollectedAtlaId.Add(ArrayRegistryId[AtlaNumber]);
            }

            if (FloorIndex < 0 || FloorIndex >= ArrayAtlaSlot.Length)
            {
                return;
            }

            int CollectedSlot = Array.IndexOf(ArrayAtlaSlot[FloorIndex], AtlaNumber);
            if (CollectedSlot < 0)
            {
                CollectedSlot = Array.IndexOf(ArrayAtlaSlot[FloorIndex], DrawnAtlaSlot);
            }

            if (CollectedSlot < 0)
            {
                return;
            }

            ArrayAtlaSlot[FloorIndex][CollectedSlot] = CollectedAtlaSlot;
            --ArrayRegistryCount[AtlaNumber];
            if (ArrayRegistryCount[AtlaNumber] == 0)
            {
                ArrayRegistryId[AtlaNumber] = NoAtla;
            }
        }

        /// <summary>
        /// The town's number of the Atla of a line, NoAtla once its line is used up.
        /// </summary>
        public int GetAtlaId(int AtlaNumber)
        {
            if (AtlaNumber < 0 || AtlaNumber >= RegistryCount)
            {
                return NoAtla;
            }

            return ArrayRegistryId[AtlaNumber];
        }

        /// <summary>
        /// GetMaxAtraNum: the slots of a floor counted from 0 that hold or held an Atla.
        /// </summary>
        public int GetMaximumAtla(int FloorIndex)
        {
            return CountSlots(FloorIndex, false);
        }

        /// <summary>
        /// GetAtraNum: the slots of a floor counted from 0 whose Atla was collected.
        /// </summary>
        public int GetCollectedAtla(int FloorIndex)
        {
            return CountSlots(FloorIndex, true);
        }

        private int CountSlots(int FloorIndex, bool IsCollectedOnly)
        {
            if (FloorIndex < 0 || FloorIndex >= ArrayAtlaSlot.Length)
            {
                return 0;
            }

            int Count = 0;
            foreach (int Slot in ArrayAtlaSlot[FloorIndex])
            {
                if ((IsCollectedOnly && Slot == CollectedAtlaSlot) || (!IsCollectedOnly && Slot != EmptyAtlaSlot))
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// SetGetAtra: the first empty slot of a floor counted from 0 takes the value.
        /// </summary>
        private void AddAtlaSlot(int FloorIndex, int Value)
        {
            if (FloorIndex < 0 || FloorIndex >= ArrayAtlaSlot.Length)
            {
                return;
            }

            int FreeSlot = Array.IndexOf(ArrayAtlaSlot[FloorIndex], EmptyAtlaSlot);
            if (FreeSlot >= 0)
            {
                ArrayAtlaSlot[FloorIndex][FreeSlot] = Value;
            }
        }

        private void DrawAtlaFloor(DungeonDefinition Dungeon, Random AtlaRandom, int FirstFloor, int Range)
        {
            while (true)
            {
                int FloorIndex = (int)(Range * AtlaRandom.NextDouble()) + FirstFloor;
                if (IsDrawFloor(Dungeon, FloorIndex))
                {
                    AddAtlaSlot(FloorIndex, DrawnAtlaSlot);
                    return;
                }
            }
        }

        /// <summary>
        /// A line drawn from 0 to 99 until one of the half still has Atla to find on this floor.
        /// </summary>
        private int DrawLine(int[] ArrayCount, int Half, Random AtlaRandom)
        {
            while (true)
            {
                int Pick = (int)(RegistryCount * AtlaRandom.NextDouble());
                if (ArrayRegistryId[Pick] != NoAtla && ArrayCount[Pick] > 0 && ArrayRegistryFloor[Pick] == Half)
                {
                    --ArrayCount[Pick];
                    return Pick;
                }
            }
        }

        private bool HasDrawFloor(DungeonDefinition Dungeon, int FirstFloor, int Range)
        {
            for (int F = FirstFloor; F < FirstFloor + Range; ++F)
            {
                if (IsDrawFloor(Dungeon, F))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A floor counted from 0 with a free slot that may hold Atla (chkAtraFloor counts from 1).
        /// </summary>
        private bool IsDrawFloor(DungeonDefinition Dungeon, int FloorIndex)
        {
            return FloorIndex >= 0 && FloorIndex < ArrayAtlaSlot.Length && GetMaximumAtla(FloorIndex) < AtlaSlotCount && Dungeon.IsAtlaFloor(FloorIndex + 1);
        }

        private bool HasLineLeft(int[] ArrayCount, int Half)
        {
            for (int R = 0; R < RegistryCount; ++R)
            {
                if (ArrayRegistryId[R] != NoAtla && ArrayCount[R] > 0 && ArrayRegistryFloor[R] == Half)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
