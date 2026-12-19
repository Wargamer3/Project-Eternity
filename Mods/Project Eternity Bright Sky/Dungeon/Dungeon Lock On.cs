using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monster Toan targets (lockOnTargetNo, lockOnTargetFlag). While he is not locked on, the nearest monster in front of him within its
    /// lock-on range is the target he would lock on to. Once locked, the target stays until it dies, cannot be locked on any more or walks out of
    /// reach: the cursor then opens back up and the lock ends when it is fully open. A blow that knocks Toan down ends the lock too.
    /// </summary>
    public class DungeonLockOn
    {
        public const float CursorOpen = 8f;

        private const float FrontCosine = 0.25f;
        private const float CursorShrink = 0.5f;
        private const float CursorGrow = 0.25f;
        private const float AboveReach = 8f;
        private const float AboveHeight = 10f;
        private const float HeightRange = 80f;

        public DungeonMonster Target;
        public bool IsLocked;

        /// <summary>
        /// How open the cursor is (targetCursorCnt): 8 on a new target, shrinking to 0 once locked.
        /// </summary>
        public float CursorCount;

        /// <summary>
        /// True for the tick a lock let go of a target it could no longer keep, once the cursor had opened again (the game then plays the refusal).
        /// </summary>
        public bool IsLost;

        private int ShiftNumber;
        private int CandidateCount;

        public DungeonLockOn()
        {
            CursorCount = CursorOpen;
            IsLost = false;
            LockOff();
        }

        /// <summary>
        /// LockOffTargte: no target, no lock.
        /// </summary>
        public void LockOff()
        {
            Target = null;
            IsLocked = false;
            ShiftNumber = -1;
            CandidateCount = 0;
        }

        /// <summary>
        /// The lock button (PadInput_NO): it locks on to the target, or lets go of it. Returns true when there is no target,
        /// in which case the game turns the camera behind Toan instead.
        /// </summary>
        public bool Toggle()
        {
            if (Target == null)
            {
                return true;
            }

            IsLocked = !IsLocked;
            return false;
        }

        /// <summary>
        /// L1 while locked: the next monster in reach, nearest first, wrapping round to the nearest.
        /// </summary>
        public void Shift(DungeonPlayer Player, List<DungeonMonster> ListMonster)
        {
            if (!IsLocked)
            {
                return;
            }

            if (ShiftNumber >= CandidateCount - 1)
            {
                ShiftNumber = 0;
            }
            else
            {
                ++ShiftNumber;
            }

            CandidateCount = ChooseTarget(Player, ListMonster, ShiftNumber, false);
        }

        /// <summary>
        /// setTargetCursor, once a tick: a lock keeps or loses its target, otherwise the nearest monster in front becomes the target.
        /// </summary>
        public void Update(DungeonPlayer Player, List<DungeonMonster> ListMonster)
        {
            IsLost = false;
            if (Player.State == DungeonPlayer.PlayerStates.Down || Player.State == DungeonPlayer.PlayerStates.Dead)
            {
                IsLocked = false;
            }

            if (IsLocked)
            {
                KeepTarget(Player);
            }
            else
            {
                CandidateCount = ChooseTarget(Player, ListMonster, 0, true);
            }
        }

        /// <summary>
        /// SetNearLockOnTarget: the monsters alive, open to lock-on, within their lock-on range times Toan's reach (1.2) and less than about
        /// 75 degrees off his facing, put in order by the game's own sort. The nearest is taken, or the one at From when shifting (skipping the
        /// current target). A new target opens the cursor. Returns how many monsters were in reach.
        /// </summary>
        public int ChooseTarget(DungeonPlayer Player, List<DungeonMonster> ListMonster, int From, bool IsNearestOnly)
        {
            List<DungeonMonster> ListFound = new List<DungeonMonster>();
            List<float> ListDistance = new List<float>();
            Vector3 Forward = Player.Forward;

            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (!ActiveMonster.IsAlive || ActiveMonster.IsDead || !ActiveMonster.CanBeLockedOn)
                {
                    continue;
                }

                float Away = Vector3.Distance(Player.Position, ActiveMonster.Position);
                if (!(Away < ActiveMonster.LockOnRange * Player.Character.LockOnReach))
                {
                    continue;
                }

                Vector3 Towards = ActiveMonster.Position - Player.Position;
                Towards.Y = 0f;
                if (Towards.LengthSquared() > 0f)
                {
                    Towards.Normalize();
                }

                if (Vector3.Dot(Forward, Towards) < FrontCosine)
                {
                    continue;
                }

                ListFound.Add(ActiveMonster);
                ListDistance.Add(Away);
            }

            int Count = ListFound.Count;
            if (Count == 0)
            {
                LockOff();
                return 0;
            }

            List<DungeonMonster> ListOrder = SortCandidates(ListFound, ListDistance);
            DungeonMonster NewTarget = ListOrder[0];

            if (!IsNearestOnly && Count > 1)
            {
                if (From >= Count)
                {
                    From = 0;
                }

                if (Target == ListOrder[From])
                {
                    ++From;
                }

                if (From >= Count)
                {
                    From = 0;
                }

                NewTarget = ListOrder[From];
            }

            if (Target == NewTarget && !IsNearestOnly)
            {
                return Count;
            }

            CursorCount = CursorOpen;
            Target = NewTarget;
            return Count;
        }

        /// <summary>
        /// The game's sort: each place takes the nearest monster still free, but its search skips the monster whose index matches the place,
        /// so the order is not always by distance.
        /// </summary>
        private static List<DungeonMonster> SortCandidates(List<DungeonMonster> ListFound, List<float> ListDistance)
        {
            List<DungeonMonster> ListFree = new List<DungeonMonster>(ListFound);
            List<DungeonMonster> ListOrder = new List<DungeonMonster>();

            for (int P = 0; P < ListFound.Count; ++P)
            {
                int Nearest = 0;
                while (ListFree[Nearest] == null)
                {
                    ++Nearest;
                }

                float Best = ListDistance[Nearest];

                for (int O = 0; O < ListFound.Count; ++O)
                {
                    if (O == P || ListFree[O] == null)
                    {
                        continue;
                    }

                    if (ListDistance[O] < Best)
                    {
                        Best = ListDistance[O];
                        Nearest = O;
                    }
                }

                ListOrder.Add(ListFree[Nearest]);
                ListFree[Nearest] = null;
            }

            return ListOrder;
        }

        /// <summary>
        /// A locked target is lost when it dies, is closed to lock-on or leaves Toan's reach, and, unless it is a monster that cannot be locked
        /// on by kind, when Toan stands more than 10 above it within 8 plus its body radius, or when one stands 80 or more above the other.
        /// The cursor closes 0.5 a tick while the target holds, and opens 0.25 a tick while it is lost; fully open, the lock ends.
        /// </summary>
        private void KeepTarget(DungeonPlayer Player)
        {
            if (Target == null)
            {
                LockOff();
                return;
            }

            bool IsKept = Target.IsAwake && Target.IsAlive && !Target.IsDead && Target.CanBeLockedOn;
            Vector3 Stood = Player.Position;
            Vector3 Below = Target.Position;

            if (!(Vector3.Distance(Stood, Below) < Target.LockOnRange * Player.Character.LockOnReach))
            {
                IsKept = false;
            }

            if (Target.Definition.Kind != Monster.MonsterKinds.NoLockOn)
            {
                float FlatDistance = new Vector2(Stood.X - Below.X, Stood.Z - Below.Z).Length();
                if (FlatDistance <= AboveReach + Target.BodyRadius && !(Stood.Y <= AboveHeight + Below.Y))
                {
                    IsKept = false;
                }

                if (!(Math.Abs(Stood.Y - Below.Y) < HeightRange))
                {
                    IsKept = false;
                }
            }

            if (IsKept)
            {
                if (CursorCount > 0f)
                {
                    CursorCount -= CursorShrink;
                }
                else
                {
                    CursorCount = 0f;
                }
            }
            else if (CursorCount < CursorOpen)
            {
                CursorCount += CursorGrow;
            }
            else
            {
                LockOff();
                IsLost = true;
            }
        }
    }
}
