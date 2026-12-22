using System.Collections.Generic;
using System.IO;
using System.Text;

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
        /// The DamageKind values (monster_react's practice_actions) that are not Max's melee.
        /// </summary>
        private const int KindMaxLaser = 2;
        private const int KindMaxGrenade = 3;
        private const int KindMonicaMagic = 5;
        private const int KindLastRidepod = 14;
        private const int KindMonsterOther = 21;
        private const int KindItem = 25;

        private const string InfoTag = "RF_INFO";
        private const string TaskTag = "RF_INFO2";
        private const string TitleTag = "RI_TITLE";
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

        public ActionFloorTask()
        {
            DicListRecordByDungeon = new Dictionary<int, List<ActionFloorRecord>>();
            ListRecord = new List<ActionFloorRecord>();
            Record = new ActionFloorRecord(0);
            Actions = 0;
            Ticks = 0;
            PlaySeconds = 0;
            IsBattleClear = true;
        }

        /// <summary>
        /// The dungeon's floors from their two files.
        /// </summary>
        public void Read(int DungeonNumber, string TaskPath, string TitlePath, List<string> ListLoadError)
        {
            SetDungeon(DungeonNumber);
            ReadFile(TaskPath, ListLoadError);
            ReadFile(TitlePath, ListLoadError);
        }

        private void SetDungeon(int DungeonNumber)
        {
            if (!DicListRecordByDungeon.TryGetValue(DungeonNumber, out ListRecord))
            {
                ListRecord = new List<ActionFloorRecord>();
                DicListRecordByDungeon.Add(DungeonNumber, ListRecord);
            }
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
                SetDungeon(BR.ReadInt32());
                int FloorCount = BR.ReadInt32();
                for (int F = 0; F < FloorCount; ++F)
                {
                    ActionFloorRecord LoadedRecord = GetRecord(BR.ReadInt32());
                    LoadedRecord.BestTime = BR.ReadInt32();
                    LoadedRecord.IsTaskDone = BR.ReadBoolean();
                }
            }
        }

        private void ReadFile(string FilePath, List<string> ListLoadError)
        {
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Encoding.Latin1.GetString(File.ReadAllBytes(FilePath))))
            {
                if (ActiveStatement.Tag == InfoTag)
                {
                    ActionFloorRecord InfoRecord = GetRecord(ActiveStatement.GetInteger(0));
                    InfoRecord.HasGeostone = ActiveStatement.GetInteger(1) != 0;
                    InfoRecord.ClearTime = ActiveStatement.GetInteger(2);
                }
                else if (ActiveStatement.Tag == TaskTag)
                {
                    ActionFloorRecord TaskRecord = GetRecord(ActiveStatement.GetInteger(0));
                    TaskRecord.TaskType = (ActionFloorRecord.TaskTypes)ActiveStatement.GetInteger(1);
                    TaskRecord.TaskParameter = ActiveStatement.GetInteger(2);
                }
                else if (ActiveStatement.Tag == TitleTag)
                {
                    GetRecord(ActiveStatement.GetInteger(0)).Title = ActiveStatement.GetText(1);
                }
            }
        }

        public ActionFloorRecord GetRecord(int FloorNumber)
        {
            foreach (ActionFloorRecord ActiveRecord in ListRecord)
            {
                if (ActiveRecord.FloorNumber == FloorNumber)
                {
                    return ActiveRecord;
                }
            }

            ActionFloorRecord NewRecord = new ActionFloorRecord(FloorNumber);
            ListRecord.Add(NewRecord);
            return NewRecord;
        }

        /// <summary>
        /// A floor starts: nothing done yet. A floor without monsters counts as cleared, so it is never cleared again.
        /// </summary>
        public void Start(int FloorNumber, bool HasMonsters)
        {
            Record = GetRecord(FloorNumber);
            Actions = 0;
            Ticks = 0;
            PlaySeconds = 0;
            IsBattleClear = !HasMonsters;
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
