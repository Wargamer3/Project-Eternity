using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the save keeps of one town's georama between visits (EditSave and EditLoad): each plot's SV_EDIT_PARTS_INFO, the ground's
    /// SV_GRD_PART records (kept in gdata0.edt's layout), the loose chips (elem_data), the villagers' SV_GRD_NPC, the wishes met as the town
    /// was left (request_complete, which _SGET_REQUEST reads from any map) and request_event_flag.
    /// A new game's town has found nothing and stands empty, every part's stock at its maximum; the Atla Toan takes in a dungeon go
    /// straight into its town (getAtraToSaveData: AtraPartsGet below 40, AtraChipGet from 40).
    /// </summary>
    public class GeoramaTownSave
    {
        /// <summary>
        /// The copies a stackable part (trees, roads) gives at each pickup.
        /// </summary>
        public const int StackedCopies = 5;

        /// <summary>
        /// EdDeleteE05RoboParts' plots: the Moon Factory's 14.
        /// </summary>
        public const int RobotPlotCount = 14;

        /// <summary>
        /// The town's number (0 Norune .. 5); Town is null for a town Bright Sky does not have yet, whose save only keeps the Atla given to it
        /// (the Moon Sea's Minotaur Joe gives the Moon Factory a chip) until it has one (Adopt).
        /// </summary>
        public readonly int TownNumber;
        public readonly GeoramaTown Town;
        public readonly GeoramaPartState[] ArrayPartState;
        public readonly int[] ArrayChip;
        public readonly int[] ArrayVillagerTalk;
        public readonly int[] ArrayVillagerFlags;
        public readonly bool[] ArrayRequestComplete;
        public bool IsRequestEventSeen;

        /// <summary>
        /// The parts standing, as CEditGround::Save writes them; null while none was ever placed.
        /// </summary>
        public byte[] ArrayLayout;

        public GeoramaTownSave(GeoramaTown Town)
            : this(Town.TownNumber, Town)
        {
        }

        public GeoramaTownSave(int TownNumber, GeoramaTown Town)
        {
            this.TownNumber = TownNumber;
            this.Town = Town;
            ArrayPartState = new GeoramaPartState[GeoramaMapInfo.PlotCount];
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                ArrayPartState[P] = new GeoramaPartState();
                ArrayPartState[P].Stock = GetPartData(Town, P).Maximum;
            }

            ArrayChip = new int[GeoramaGround.ChipCount];
            for (int C = 0; C < GeoramaGround.ChipCount; ++C)
            {
                ArrayChip[C] = GeoramaGround.NoChip;
            }

            ArrayVillagerTalk = new int[GeoramaGround.VillagerSaveCount];
            ArrayVillagerFlags = new int[GeoramaGround.VillagerSaveCount];
            ArrayRequestComplete = new bool[GeoramaMapInfo.PlotCount];
            IsRequestEventSeen = false;
            ArrayLayout = null;
        }

        /// <summary>
        /// getAtraToSaveData: an Atla below 40 is the plot's part (AtraPartsGet), from 40 the element Id - 40 (AtraChipGet).
        /// Returns whether the town took it.
        /// </summary>
        public bool GiveAtla(int AtlaId)
        {
            if (AtlaId < DungeonAtla.FirstElement)
            {
                return GivePart(Town, ArrayPartState, AtlaId);
            }

            return GiveChip(ArrayChip, AtlaId - DungeonAtla.FirstElement);
        }

        /// <summary>
        /// CSaveData::AtraPartsGet: a stackable part gives five copies, then five more each time up to its maximum; any other part is found once.
        /// Returns whether it changed anything.
        /// </summary>
        public static bool GivePart(GeoramaTown Town, GeoramaPartState[] ArrayState, int Plot)
        {
            if (Plot < 0 || Plot >= ArrayState.Length)
            {
                return false;
            }

            GeoramaPartData Data = GetPartData(Town, Plot);
            GeoramaPartState State = ArrayState[Plot];
            if (Data.Stackable > 0)
            {
                if (!State.IsObtained)
                {
                    State.Stock = StackedCopies;
                }
                else
                {
                    State.Stock = Math.Min(State.Stock + StackedCopies, Data.Maximum);
                }

                State.IsObtained = true;
                return true;
            }

            if (State.IsObtained)
            {
                return false;
            }

            State.IsObtained = true;
            return true;
        }

        /// <summary>
        /// CSaveData::AtraChipGet: the chip takes the first empty cell of the town's 128. Returns false when it is negative or all are taken.
        /// </summary>
        public static bool GiveChip(int[] ArrayChip, int ChipId)
        {
            if (ChipId < 0)
            {
                return false;
            }

            for (int C = 0; C < ArrayChip.Length; ++C)
            {
                if (ArrayChip[C] < 0)
                {
                    ArrayChip[C] = ChipId;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A save for Town made from one kept while the town was missing: the parts found and their elements, the chips, the villagers and the
        /// wish reward carry over; the stocks are the town's own (a stackable part found gets its first copies).
        /// </summary>
        public GeoramaTownSave Adopt(GeoramaTown NewTown)
        {
            GeoramaTownSave NewSave = new GeoramaTownSave(TownNumber, NewTown);
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                if (ArrayPartState[P].IsObtained)
                {
                    GivePart(NewTown, NewSave.ArrayPartState, P);
                }

                Array.Copy(ArrayPartState[P].ArrayElementEnabled, NewSave.ArrayPartState[P].ArrayElementEnabled, GeoramaPartData.ElementCount);
            }

            Array.Copy(ArrayChip, NewSave.ArrayChip, ArrayChip.Length);
            Array.Copy(ArrayVillagerTalk, NewSave.ArrayVillagerTalk, ArrayVillagerTalk.Length);
            Array.Copy(ArrayVillagerFlags, NewSave.ArrayVillagerFlags, ArrayVillagerFlags.Length);
            Array.Copy(ArrayRequestComplete, NewSave.ArrayRequestComplete, ArrayRequestComplete.Length);
            NewSave.IsRequestEventSeen = IsRequestEventSeen;
            NewSave.ArrayLayout = ArrayLayout;
            return NewSave;
        }

        /// <summary>
        /// _SGET_REQUEST away from the town: the wishes met as it was left, in hundredths of its own; 0 for a town Bright Sky does not have.
        /// </summary>
        public int GetRequestPercent()
        {
            if (Town == null)
            {
                return 0;
            }

            int Count = 0;
            foreach (bool IsComplete in ArrayRequestComplete)
            {
                if (IsComplete)
                {
                    ++Count;
                }
            }

            return GeoramaGround.GetRequestPercent(Count, Town.RequestCount);
        }

        /// <summary>
        /// EdDeleteE05RoboParts: the first RobotPlotCount plots are no longer found, placed nor in stock, the chips go and nothing stands; the
        /// completion events, elements, villagers, the wishes met (until the town is seen again) and the wish reward stay.
        /// </summary>
        public void DeleteRobotParts()
        {
            for (int P = 0; P < RobotPlotCount && P < ArrayPartState.Length; ++P)
            {
                ArrayPartState[P].IsObtained = false;
                ArrayPartState[P].Placed = 0;
                ArrayPartState[P].Stock = 0;
            }

            for (int C = 0; C < ArrayChip.Length; ++C)
            {
                ArrayChip[C] = GeoramaGround.NoChip;
            }

            ArrayLayout = null;
        }

        /// <summary>
        /// EditSave: the ground's parts, chips, villagers and wish reward go into the save.
        /// </summary>
        public void Keep(GeoramaGround Ground)
        {
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                CopyPartState(Ground.ArrayPartState[P], ArrayPartState[P]);
            }

            Array.Copy(Ground.ArrayChip, ArrayChip, ArrayChip.Length);
            Array.Copy(Ground.ArrayVillagerTalk, ArrayVillagerTalk, ArrayVillagerTalk.Length);
            Array.Copy(Ground.ArrayVillagerFlags, ArrayVillagerFlags, ArrayVillagerFlags.Length);
            for (int P = 0; P < ArrayRequestComplete.Length; ++P)
            {
                ArrayRequestComplete[P] = Ground.GetRequest(P);
            }

            IsRequestEventSeen = Ground.IsRequestEventSeen;
            ArrayLayout = Ground.SaveLayout();
        }

        /// <summary>
        /// EditLoad on a ground just made: the parts' states come back with nothing standing (CEditPartsInfo::Load leaves placed alone), then the
        /// layout puts the parts down again, which counts them.
        /// </summary>
        public void Restore(GeoramaGround Ground)
        {
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                CopyPartState(ArrayPartState[P], Ground.ArrayPartState[P]);
                Ground.ArrayPartState[P].Placed = 0;
            }

            Array.Copy(ArrayChip, Ground.ArrayChip, ArrayChip.Length);
            Array.Copy(ArrayVillagerTalk, Ground.ArrayVillagerTalk, ArrayVillagerTalk.Length);
            Array.Copy(ArrayVillagerFlags, Ground.ArrayVillagerFlags, ArrayVillagerFlags.Length);
            Ground.IsRequestEventSeen = IsRequestEventSeen;
            if (ArrayLayout != null)
            {
                Ground.LoadLayout(ArrayLayout);
            }

            ++Ground.Revision;
        }

        /// <summary>
        /// The Atla board away from the town (ATORA_OPEN_VIEW, the dungeon menu's): the parts found, their chips and the villagers, on a ground
        /// without its map; the copies the town has placed stay counted.
        /// </summary>
        public void RestoreBoard(GeoramaGround Board)
        {
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                CopyPartState(ArrayPartState[P], Board.ArrayPartState[P]);
            }

            Array.Copy(ArrayChip, Board.ArrayChip, ArrayChip.Length);
            Array.Copy(ArrayVillagerTalk, Board.ArrayVillagerTalk, ArrayVillagerTalk.Length);
            Array.Copy(ArrayVillagerFlags, Board.ArrayVillagerFlags, ArrayVillagerFlags.Length);
            Board.IsRequestEventSeen = IsRequestEventSeen;
        }

        /// <summary>
        /// ExitMenuAtora1 away from the town: the chips as the board left them, in the parts and loose.
        /// </summary>
        public void KeepBoard(GeoramaGround Board)
        {
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                Array.Copy(Board.ArrayPartState[P].ArrayElementEnabled, ArrayPartState[P].ArrayElementEnabled, GeoramaPartData.ElementCount);
            }

            Array.Copy(Board.ArrayChip, ArrayChip, ArrayChip.Length);
        }

        private static void CopyPartState(GeoramaPartState Source, GeoramaPartState Target)
        {
            Target.IsObtained = Source.IsObtained;
            Target.Placed = Source.Placed;
            Target.Stock = Source.Stock;
            Target.IsCompletionEventSeen = Source.IsCompletionEventSeen;
            Array.Copy(Source.ArrayElementEnabled, Target.ArrayElementEnabled, GeoramaPartData.ElementCount);
        }

        private static GeoramaPartData GetPartData(GeoramaTown Town, int Plot)
        {
            if (Town == null || Plot < 0 || Plot >= Town.ArrayPartData.Length || Town.ArrayPartData[Plot] == null)
            {
                return GeoramaPartData.CreateEmpty();
            }

            return Town.ArrayPartData[Plot];
        }

        /// <summary>
        /// _SGET_ATRA_PARTS_NUM: the plots of the 24 whose part was found.
        /// </summary>
        public int GetObtainedPlotCount()
        {
            int Count = 0;
            foreach (GeoramaPartState ActiveState in ArrayPartState)
            {
                if (ActiveState.IsObtained)
                {
                    ++Count;
                }
            }

            return Count;
        }
    }
}
