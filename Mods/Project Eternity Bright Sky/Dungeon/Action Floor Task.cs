using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The two medals of a floor (CDngFloorManager): one for clearing it of its monsters fast enough, one for its task, which the actions done
    /// on the floor since it started (DNG_BATTLE_AREA::practice_actions) meet or fail.
    /// </summary>
    public class ActionFloorTask
    {
        public enum TimeResults { None, First, Record }

        public enum TaskResults { None, Failed, Cleared, ClearedAgain }

        /// <summary>
        /// DNG_PRACTICE_ACTION: the bit of a task's action is its parameter.
        /// </summary>
        public const int ActionItem = 0x01;
        public const int ActionMaxMelee = 0x02;
        public const int ActionMaxGun = 0x04;
        public const int ActionMonicaMelee = 0x08;
        public const int ActionMonicaMagic = 0x10;
        public const int ActionRidepod = 0x20;
        public const int ActionMonster = 0x40;
        public const int ActionHeal = 0x80;
        private const int AttackActions = 0x7F;

        /// <summary>
        /// floor_status: what the floor's seal forbids.
        /// </summary>
        private const int SealMax = 0x1;
        private const int SealMonica = 0x2;
        private const int SealHealing = 0x4;

        /// <summary>
        /// The DamageKind values (monster_react's practice_actions) that are not Max's melee.
        /// </summary>
        private const int KindMaxLaser = 2;
        private const int KindMaxGrenade = 3;
        private const int KindMonicaMagic = 5;
        private const int KindLastRidepod = 14;
        private const int KindMonsterOther = 21;
        private const int KindItem = 25;

        private const double TimeUnitsPerSecond = 60.0;

        /// <summary>
        /// _IS_CLEAR_PRACTICE's third value: the task's type, or 5 more than the weapon for a weapon's task.
        /// </summary>
        private const int WeaponMessageOffset = 5;

        /// <summary>
        /// The floors of each dungeon, whose best times and tasks done stay when the party goes from one to another.
        /// </summary>
        private readonly Dictionary<int, List<ActionFloorRecord>> DicListRecordByDungeon;

        /// <summary>
        /// The floors of the dungeon the party is in.
        /// </summary>
        private List<ActionFloorRecord> ListRecord;
        public ActionFloorRecord Record;
        public int Actions;
        public int Ticks;

        /// <summary>
        /// save->play_time since the floor started, menus included.
        /// </summary>
        public double PlaySeconds;
        public bool IsBattleClear;

        /// <summary>
        /// DNG_BATTLE_AREA::floor_status: the seal of the floor while it holds.
        /// </summary>
        public int Seals;

        public ActionFloorTask()
        {
            DicListRecordByDungeon = new Dictionary<int, List<ActionFloorRecord>>();
            ListRecord = new List<ActionFloorRecord>();
            Record = new ActionFloorRecord(0);
            Actions = 0;
            Ticks = 0;
            PlaySeconds = 0;
            IsBattleClear = true;
            Seals = 0;
        }

        /// <summary>
        /// The dungeon the party comes to: what its floors ask, beside what the party did there.
        /// </summary>
        public void SetFloors(int DungeonNumber, GridDungeonDefinition Definition)
        {
            DescribeFloors(DungeonNumber, Definition);
            ListRecord = GetDungeonRecords(DungeonNumber);
        }

        /// <summary>
        /// What the floors of a dungeon ask, for its map as well as for the party.
        /// </summary>
        public void DescribeFloors(int DungeonNumber, GridDungeonDefinition Definition)
        {
            foreach (GridFloorDefinition ActiveFloor in Definition.ListFloor)
            {
                ActionFloorRecord FloorRecord = GetRecord(DungeonNumber, ActiveFloor.Number);
                FloorRecord.Title = ActiveFloor.Title;
                FloorRecord.HasGeostone = ActiveFloor.HasGeostone;
                FloorRecord.ClearTime = ActiveFloor.ClearTime;
                FloorRecord.SealType = ActiveFloor.SealType;
                FloorRecord.TaskType = ActiveFloor.TaskType;
                FloorRecord.TaskParameter = ActiveFloor.TaskParameter;
                FloorRecord.FishingRecord = 0;
                if (ActiveFloor.HasFishing)
                {
                    FloorRecord.FishingRecord = ActiveFloor.FishingRecord;
                }
            }
        }

        private List<ActionFloorRecord> GetDungeonRecords(int DungeonNumber)
        {
            List<ActionFloorRecord> ListDungeonRecord;
            if (!DicListRecordByDungeon.TryGetValue(DungeonNumber, out ListDungeonRecord))
            {
                ListDungeonRecord = new List<ActionFloorRecord>();
                DicListRecordByDungeon.Add(DungeonNumber, ListDungeonRecord);
            }

            return ListDungeonRecord;
        }

        /// <summary>
        /// What the party did on each floor of each dungeon.
        /// </summary>
        public void Save(BinaryWriter BW)
        {
            BW.Write(DicListRecordByDungeon.Count);
            foreach (KeyValuePair<int, List<ActionFloorRecord>> ActiveDungeon in DicListRecordByDungeon)
            {
                BW.Write(ActiveDungeon.Key);
                BW.Write(ActiveDungeon.Value.Count);
                foreach (ActionFloorRecord ActiveRecord in ActiveDungeon.Value)
                {
                    BW.Write(ActiveRecord.FloorNumber);
                    BW.Write(ActiveRecord.BestTime);
                    BW.Write(ActiveRecord.IsTaskDone);
                    BW.Write(ActiveRecord.IsFishingDone);
                    BW.Write(ActiveRecord.SphedaClearCount);
                    BW.Write(ActiveRecord.IsOpen);
                    BW.Write(ActiveRecord.IsCleared);
                    BW.Write(ActiveRecord.IsSealBroken);
                    BW.Write(ActiveRecord.VisitCount);
                    BW.Write(ActiveRecord.KillCount);
                }
            }
        }

        /// <summary>
        /// The dungeon the party is in is to be read after it.
        /// </summary>
        public void Load(BinaryReader BR)
        {
            int DungeonCount = BR.ReadInt32();
            for (int D = 0; D < DungeonCount; ++D)
            {
                int DungeonNumber = BR.ReadInt32();
                int FloorCount = BR.ReadInt32();
                for (int F = 0; F < FloorCount; ++F)
                {
                    ActionFloorRecord LoadedRecord = GetRecord(DungeonNumber, BR.ReadInt32());
                    LoadedRecord.BestTime = BR.ReadInt32();
                    LoadedRecord.IsTaskDone = BR.ReadBoolean();
                    LoadedRecord.IsFishingDone = BR.ReadBoolean();
                    LoadedRecord.SphedaClearCount = BR.ReadInt32();
                    LoadedRecord.IsOpen = BR.ReadBoolean();
                    LoadedRecord.IsCleared = BR.ReadBoolean();
                    LoadedRecord.IsSealBroken = BR.ReadBoolean();
                    LoadedRecord.VisitCount = BR.ReadInt32();
                    LoadedRecord.KillCount = BR.ReadInt32();
                }
            }
        }

        /// <summary>
        /// The floors of all the dungeons whose Spheda was won.
        /// </summary>
        public int GetSphedaStageCount()
        {
            int StageCount = 0;
            foreach (List<ActionFloorRecord> ActiveDungeon in DicListRecordByDungeon.Values)
            {
                foreach (ActionFloorRecord ActiveRecord in ActiveDungeon)
                {
                    if (ActiveRecord.SphedaClearCount > 0)
                    {
                        ++StageCount;
                    }
                }
            }

            return StageCount;
        }

        /// <summary>
        /// Whether the party has been to a floor of any dungeon.
        /// </summary>
        public bool HasVisitedFloor()
        {
            foreach (List<ActionFloorRecord> ActiveDungeon in DicListRecordByDungeon.Values)
            {
                foreach (ActionFloorRecord ActiveRecord in ActiveDungeon)
                {
                    if (ActiveRecord.FloorNumber != 0 && ActiveRecord.VisitCount > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public ActionFloorRecord GetRecord(int FloorNumber)
        {
            return GetRecord(ListRecord, FloorNumber);
        }

        public ActionFloorRecord GetRecord(int DungeonNumber, int FloorNumber)
        {
            return GetRecord(GetDungeonRecords(DungeonNumber), FloorNumber);
        }

        private static ActionFloorRecord GetRecord(List<ActionFloorRecord> ListDungeonRecord, int FloorNumber)
        {
            foreach (ActionFloorRecord ActiveRecord in ListDungeonRecord)
            {
                if (ActiveRecord.FloorNumber == FloorNumber)
                {
                    return ActiveRecord;
                }
            }

            ActionFloorRecord NewRecord = new ActionFloorRecord(FloorNumber);
            ListDungeonRecord.Add(NewRecord);
            return NewRecord;
        }

        /// <summary>
        /// A floor starts: nothing done yet. A floor without monsters counts as cleared, so it is never cleared again. Its blue seal
        /// waits for Monica to be in the party.
        /// </summary>
        public void Start(int FloorNumber, bool HasMonsters, bool HasMonica)
        {
            Record = GetRecord(FloorNumber);
            Actions = 0;
            Ticks = 0;
            PlaySeconds = 0;
            IsBattleClear = !HasMonsters;
            Seals = 0;
            if (Record.SealType != GridFloorDefinition.SealTypes.None && !Record.IsSealBroken && (HasMonica || Record.SealType != GridFloorDefinition.SealTypes.Blue))
            {
                Seals = 1 << ((int)Record.SealType - 1);
            }
        }

        /// <summary>
        /// GetEnableCharaChangeFlag: whether the floor's seal keeps the character out.
        /// </summary>
        public bool IsSealedFor(int CharacterNumber)
        {
            if (CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterRidepod)
            {
                return (Seals & SealMax) != 0;
            }

            return (Seals & SealMonica) != 0;
        }

        public void BreakSeal()
        {
            Record.IsSealBroken = true;
            Seals = 0;
        }

        public bool IsSealed()
        {
            return Seals != 0;
        }

        public bool IsHealingSealed()
        {
            return (Seals & SealHealing) != 0;
        }

        /// <summary>
        /// A hit on a monster, by its DamageKind.
        /// </summary>
        public void AddHit(int HitKind)
        {
            switch (HitKind)
            {
                case ActionHit.KindMaxGun:
                case KindMaxLaser:
                case KindMaxGrenade:
                    Actions |= ActionMaxGun;
                    break;

                case ActionHit.KindMonicaMelee:
                    Actions |= ActionMonicaMelee;
                    break;

                case KindMonicaMagic:
                    Actions |= ActionMonicaMagic;
                    break;

                case ActionHit.KindMonster:
                case KindMonsterOther:
                    Actions |= ActionMonster;
                    break;

                case KindItem:
                    Actions |= ActionItem;
                    break;

                default:
                    if (HitKind >= ActionHit.KindRidepodPunch && HitKind <= KindLastRidepod)
                    {
                        Actions |= ActionRidepod;
                    }
                    else
                    {
                        Actions |= ActionMaxMelee;
                    }

                    break;
            }
        }

        /// <summary>
        /// IsClearMostFastDestroy: the first time under the floor's gives a medal, a shorter one after that is a record.
        /// </summary>
        public TimeResults CheckTime(PartyBag Bag)
        {
            int Elapsed = (int)(PlaySeconds * TimeUnitsPerSecond);
            if (Record.BestTime == 0)
            {
                if (Elapsed >= Record.ClearTime)
                {
                    return TimeResults.None;
                }

                Record.BestTime = Elapsed;
                Bag.AddMedal(1);
                return TimeResults.First;
            }

            if (Elapsed >= Record.BestTime)
            {
                return TimeResults.None;
            }

            Record.BestTime = Elapsed;
            return TimeResults.Record;
        }

        /// <summary>
        /// IsClearPractice: the tasks about the battle are looked at once the floor is cleared, the one without healing (IsLeaving) when the
        /// party goes to the next floor. The first success gives a medal.
        /// </summary>
        public TaskResults CheckTask(bool IsLeaving, PartyBag Bag)
        {
            if (Record.TaskType == ActionFloorRecord.TaskTypes.None || IsLeaving != (Record.TaskType == ActionFloorRecord.TaskTypes.NoHeal))
            {
                return TaskResults.None;
            }

            bool IsDone = false;
            switch (Record.TaskType)
            {
                case ActionFloorRecord.TaskTypes.NoHeal:
                    if ((Actions & ActionHeal) != 0)
                    {
                        return TaskResults.Failed;
                    }

                    IsDone = true;
                    break;

                case ActionFloorRecord.TaskTypes.Time:
                    IsDone = IsBattleClear && Ticks < Record.TaskParameter;
                    break;

                default:
                    IsDone = IsBattleClear && (Actions & AttackActions) == 1 << Record.TaskParameter;
                    break;
            }

            if (!IsDone)
            {
                return TaskResults.None;
            }

            if (Record.IsTaskDone)
            {
                return TaskResults.ClearedAgain;
            }

            Record.IsTaskDone = true;
            Bag.AddMedal(1);
            return TaskResults.Cleared;
        }

        /// <summary>
        /// CheckFishingRecord: the first fish of the floor as long as it asks gives a medal.
        /// </summary>
        public bool CheckFishingRecord(int FishSize, PartyBag Bag)
        {
            if (Record.FishingRecord <= 0 || Record.IsFishingDone || FishSize < Record.FishingRecord)
            {
                return false;
            }

            Record.IsFishingDone = true;
            Bag.AddMedal(1);
            return true;
        }

        /// <summary>
        /// The task's number among its messages.
        /// </summary>
        public int GetTaskMessage()
        {
            if (Record.TaskType == ActionFloorRecord.TaskTypes.WeaponOnly)
            {
                return Record.TaskParameter + WeaponMessageOffset;
            }

            return (int)Record.TaskType;
        }
    }
}
