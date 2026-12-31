using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CMonstorUnit::CheckViewLevel, run every tick even while the world is held: which monsters are awake (state 2). A sleeping monster
    /// wakes when Toan comes nearer than its clip distance and sleeps again past it and 10 more; a monster with no HP left stays awake.
    /// Past four awake monsters, except on the last floor, the nearest four stay awake and the others with HP left, other than NO_LOCK_ON
    /// ones, are held asleep (view_held). A mimic still hidden in its box stays asleep.
    /// </summary>
    public class MonsterViewLevel
    {
        public const int MaximumAwakeMonsterCount = 4;
        public const float WakeMargin = 10f;

        /// <summary>
        /// The monsters left awake by the last update, in the floor's order: the only ones that act, are drawn, block Toan and can be hit
        /// or locked on to.
        /// </summary>
        public readonly List<DungeonMonster> ListAwakeMonster;

        /// <summary>
        /// The awake monsters, then with AreDistantMonstersShown (an addition: the game draws none but the awake) those asleep, which only play their motion.
        /// </summary>
        public readonly List<DungeonMonster> ListShownMonster;
        public bool AreDistantMonstersShown;

        /// <summary>
        /// The game's sorted list: the awake monsters nearest to Toan first, when more than four are awake.
        /// </summary>
        private readonly List<DungeonMonster> ListNearMonster;

        /// <summary>
        /// The second player on the floor: a monster wakes for the nearer of the two.
        /// </summary>
        public bool HasSecondPlayer;
        public Vector3 SecondPlayerPosition;

        public MonsterViewLevel()
        {
            HasSecondPlayer = false;
            SecondPlayerPosition = Vector3.Zero;
            ListAwakeMonster = new List<DungeonMonster>();
            ListShownMonster = new List<DungeonMonster>();
            AreDistantMonstersShown = false;
            ListNearMonster = new List<DungeonMonster>();
        }

        public void Clear()
        {
            ListAwakeMonster.Clear();
            ListShownMonster.Clear();
            ListNearMonster.Clear();
        }

        public void Update(Vector3 PlayerPosition, List<DungeonMonster> ListMonster, bool IsLastFloor)
        {
            WakeMonsters(PlayerPosition, ListMonster, IsLastFloor);
            ListShownMonster.Clear();
            ListShownMonster.AddRange(ListAwakeMonster);
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                ActiveMonster.IsDistant = AreDistantMonstersShown && !ActiveMonster.IsAwake && !ActiveMonster.IsHiddenInBox;
                if (ActiveMonster.IsDistant)
                {
                    ListShownMonster.Add(ActiveMonster);
                }
            }
        }

        private void WakeMonsters(Vector3 PlayerPosition, List<DungeonMonster> ListMonster, bool IsLastFloor)
        {
            ListAwakeMonster.Clear();
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                ActiveMonster.IsViewHeld = false;
                ActiveMonster.PlayerDistance = Vector3.Distance(PlayerPosition, ActiveMonster.Position);
                if (HasSecondPlayer)
                {
                    ActiveMonster.PlayerDistance = Math.Min(ActiveMonster.PlayerDistance, Vector3.Distance(SecondPlayerPosition, ActiveMonster.Position));
                }

                if (ActiveMonster.IsHiddenInBox)
                {
                    ActiveMonster.IsAwake = false;
                    continue;
                }

                if (!ActiveMonster.IsAwake && ActiveMonster.PlayerDistance < ActiveMonster.ClipDistance)
                {
                    ActiveMonster.IsAwake = true;
                }

                if (ActiveMonster.IsAwake && ActiveMonster.PlayerDistance > WakeMargin + ActiveMonster.ClipDistance)
                {
                    ActiveMonster.IsAwake = false;
                }

                if (ActiveMonster.HP <= 0)
                {
                    ActiveMonster.IsAwake = true;
                }

                if (ActiveMonster.IsAwake)
                {
                    ListAwakeMonster.Add(ActiveMonster);
                }
            }

            if (ListAwakeMonster.Count <= MaximumAwakeMonsterCount || IsLastFloor)
            {
                return;
            }

            ListNearMonster.Clear();
            foreach (DungeonMonster AwakeMonster in ListAwakeMonster)
            {
                AddByDistance(AwakeMonster);
            }

            for (int N = MaximumAwakeMonsterCount; N < ListNearMonster.Count; ++N)
            {
                DungeonMonster FarMonster = ListNearMonster[N];
                if (FarMonster.HP > 0 && FarMonster.Definition.Kind != Monster.MonsterKinds.NoLockOn)
                {
                    FarMonster.IsAwake = false;
                    FarMonster.IsViewHeld = true;
                    ListAwakeMonster.Remove(FarMonster);
                }
            }
        }

        /// <summary>
        /// A dead or finished monster leaves the floor.
        /// </summary>
        public void Remove(DungeonMonster RemovedMonster)
        {
            ListAwakeMonster.Remove(RemovedMonster);
            ListShownMonster.Remove(RemovedMonster);
        }

        /// <summary>
        /// Puts an awake monster in the sorted list after the ones nearer to Toan, or as near, as the game's sort keeps the first found.
        /// </summary>
        private void AddByDistance(DungeonMonster AwakeMonster)
        {
            int Index = ListNearMonster.Count;
            while (Index > 0 && ListNearMonster[Index - 1].PlayerDistance > AwakeMonster.PlayerDistance)
            {
                --Index;
            }

            ListNearMonster.Insert(Index, AwakeMonster);
        }
    }
}
