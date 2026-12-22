using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One badge of the monster box (MOS_CHANGE_PARAM): whether Monica may take its forms, its level and class, the row of
    /// monster_progress_tbl its forms come from, the form it gives now, its life (the form's WHP, 64 at first) and its ABS toward the next
    /// level (100 at first).
    /// </summary>
    public class MonsterBadge
    {
        /// <summary>
        /// monster_progress_tbl (menuchr.cpp, SCUS_972.13 at file offset 0x2546C0): each row is a badge (its number less 1) then its forms of
        /// class 0 to 3; a badge's later classes may branch, one row for each branch.
        /// </summary>
        private static readonly short[,] ArrayProgress = new short[,]
        {
            { 0, 0, 1, 2, 3 }, { 0, 0, 1, 22, 23 }, { 0, 0, 136, 137, 139 }, { 1, 220, 221, 222, 223 }, { 3, 52, 53, 54, 55 },
            { 3, 52, 53, 102, 103 }, { 2, 8, 9, 10, 11 }, { 2, 8, 9, 150, 151 }, { 7, 44, 45, 46, 47 }, { 9, 224, 236, 228, 232 },
            { 8, 176, 177, 180, 183 }, { 8, 176, 177, 186, 187 }, { 5, 72, 73, 74, 75 }, { 5, 72, 73, 154, 155 }, { 4, 24, 25, 26, 27 },
            { 4, 24, 25, 166, 167 }, { 6, 124, 116, 120, 112 }, { 6, 124, 116, 120, 128 }, { 9, 224, 236, 228, 240 },
        };

        public const int ClassCount = 4;
        public const int MaximumClass = ClassCount - 1;
        public const float StartingHP = 64f;
        public const float StartingABS = 100f;
        public const int MaximumLevel = 98;
        public const int MaximumVolume = 999;

        /// <summary>
        /// CheckClassChange: a class for each 25 levels.
        /// </summary>
        private const int LevelsPerClass = 25;

        /// <summary>
        /// GetDegreeLevel: a degree for each 6 levels, at most 15, each adding 2 to the defence.
        /// </summary>
        private const int LevelsPerDegree = 6;
        private const int MaximumDegree = 15;

        public readonly int Number;
        public bool IsEnabled;
        public int Level;
        public int ClassLevel;
        public int Progress;
        public int MonsterNumber;
        public float HP;
        public float MaximumHP;
        public float ABS;
        public float MaximumABS;

        /// <summary>
        /// CheckClassChange.
        /// </summary>
        public bool CanChangeClass
        {
            get
            {
                return ClassLevel < MaximumClass && ClassLevel < Level / LevelsPerClass;
            }
        }

        public MonsterBadge(int Number)
        {
            this.Number = Number;
            Reset();
        }

        /// <summary>
        /// CMonsterBox::Initialize for one badge.
        /// </summary>
        public void Reset()
        {
            IsEnabled = false;
            Level = 0;
            ClassLevel = 0;
            Progress = 0;
            MonsterNumber = 0;
            HP = StartingHP;
            MaximumHP = StartingHP;
            ABS = 0f;
            MaximumABS = StartingABS;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(IsEnabled);
            BW.Write(Level);
            BW.Write(ClassLevel);
            BW.Write(Progress);
            BW.Write(MonsterNumber);
            BW.Write(HP);
            BW.Write(MaximumHP);
            BW.Write(ABS);
            BW.Write(MaximumABS);
        }

        public void Load(BinaryReader BR)
        {
            IsEnabled = BR.ReadBoolean();
            Level = BR.ReadInt32();
            ClassLevel = BR.ReadInt32();
            Progress = BR.ReadInt32();
            MonsterNumber = BR.ReadInt32();
            HP = BR.ReadSingle();
            MaximumHP = BR.ReadSingle();
            ABS = BR.ReadSingle();
            MaximumABS = BR.ReadSingle();
        }

        /// <summary>
        /// CMonsterBox::EnableChange: the badge's first row and that row's first form.
        /// </summary>
        public void Enable()
        {
            IsEnabled = true;
            Progress = GetDefaultProgress(Number - 1);
            MonsterNumber = ArrayProgress[Progress, 1];
        }

        /// <summary>
        /// GetAttackVol: the form's attack raised by up to three times over the levels, at most 999.
        /// </summary>
        public int GetAttack(int FormAttack)
        {
            float Scale = 1f + 2f * (Level / 98f);
            return Math.Min(MaximumVolume, (int)(FormAttack * Scale));
        }

        /// <summary>
        /// GetDefenceVol: the form's defence and 2 for each degree, at most 999.
        /// </summary>
        public int GetDefense(int FormDefense)
        {
            int Degree = Math.Min(MaximumDegree, Level / LevelsPerDegree);
            return Math.Min(MaximumVolume, FormDefense + Degree * 2);
        }

        /// <summary>
        /// AddAbs for the monster form (the gauge's AddPoint stops at its top), then LevelUp: a full gauge below level 98 empties and grows to
        /// level x 100 + 100, plus 25 for each level past 49. True when the badge rose a level.
        /// </summary>
        public bool AddABS(float Amount)
        {
            ABS = Math.Max(0f, Math.Min(MaximumABS, ABS + Amount));
            if (ABS < MaximumABS || Level >= MaximumLevel)
            {
                return false;
            }

            ABS = 0f;
            int Bonus = 0;
            if (Level > 49)
            {
                Bonus = (Level - 49) * 25;
            }

            MaximumABS = Level * 100 + 100 + Bonus;
            ++Level;
            return true;
        }

        /// <summary>
        /// GetDegreeLevel: the badge's title among its 16 (menumos.mes), one for each 6 levels.
        /// </summary>
        public int GetDegreeLevel()
        {
            return Math.Min(Level / LevelsPerDegree, MaximumDegree);
        }

        /// <summary>
        /// The form of the class the badge has in its row (monster_progress_tbl[progress][1 + class_level]), the one its next class grows from.
        /// </summary>
        public int GetClassForm()
        {
            return ArrayProgress[Progress, 1 + ClassLevel];
        }

        /// <summary>
        /// The forms the badge gives now, by class (the menu's form list: row's forms 0 to the class).
        /// </summary>
        public List<int> GetForms()
        {
            List<int> ListForm = new List<int>();
            for (int C = 0; C <= ClassLevel && C < ClassCount; ++C)
            {
                ListForm.Add(ArrayProgress[Progress, 1 + C]);
            }

            return ListForm;
        }

        /// <summary>
        /// get_monster_tbl_bajjilevel for MOS_SELECT_ACTION_CLASS_CHANGE: the forms of the next class in the rows of this badge whose form of
        /// the class it has is the row's top form now, each once.
        /// </summary>
        public List<int> GetClassChoices()
        {
            List<int> ListChoice = new List<int>();
            if (ClassLevel >= MaximumClass)
            {
                return ListChoice;
            }

            int TopForm = ArrayProgress[Progress, 1 + ClassLevel];
            for (int R = 0; R < ArrayProgress.GetLength(0); ++R)
            {
                int Choice = ArrayProgress[R, 2 + ClassLevel];
                if (ArrayProgress[R, 0] == Number - 1 && ArrayProgress[R, 1 + ClassLevel] == TopForm && !ListChoice.Contains(Choice))
                {
                    ListChoice.Add(Choice);
                }
            }

            return ListChoice;
        }

        /// <summary>
        /// The class change once played: the next class, its form, and the row it is found in at that class (GetMonsterProgressTableNo).
        /// </summary>
        public void ChangeClass(int NewForm)
        {
            ++ClassLevel;
            MonsterNumber = NewForm;
            for (int R = 0; R < ArrayProgress.GetLength(0); ++R)
            {
                if (ArrayProgress[R, 1 + ClassLevel] == NewForm)
                {
                    Progress = R;
                    return;
                }
            }
        }

        /// <summary>
        /// get_default_monster_progresstbl: the first row of a badge (its number less 1).
        /// </summary>
        private static int GetDefaultProgress(int BadgeIndex)
        {
            for (int R = 0; R < ArrayProgress.GetLength(0); ++R)
            {
                if (ArrayProgress[R, 0] == BadgeIndex)
                {
                    return R;
                }
            }

            return 0;
        }

        /// <summary>
        /// get_gajji_id_from_monster_progress_table: the badge number (index + 1) a form belongs to, or 0.
        /// </summary>
        public static int GetBadgeOfForm(int MonsterNumber)
        {
            for (int R = 0; R < ArrayProgress.GetLength(0); ++R)
            {
                for (int C = 1; C <= ClassCount; ++C)
                {
                    if (ArrayProgress[R, C] == MonsterNumber)
                    {
                        return ArrayProgress[R, 0] + 1;
                    }
                }
            }

            return 0;
        }
    }
}
