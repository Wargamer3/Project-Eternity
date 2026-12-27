using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The explosion a shot can end in, as SetBombEffect records it: a blow reaching 20 times its scale, lasting 45 times its scale in ticks.
    /// It only tests every 11 ticks, starting when it appears (its phase counts down from 10 and tests at 10), and unless it can also hit monsters it ends once it hits the player.
    /// A blast that can hit monsters hurts every one whose body it reaches at each test, as a hit no character dealt.
    /// </summary>
    public class DungeonBlast
    {
        public const int MaximumBlastCount = 3;
        public const int PlayerTarget = 1;
        public const int BothTargets = 3;

        private const float RadiusPerScale = 20f;
        private const float TicksPerScale = 45f;
        private const int TestPhase = 10;
        private const int MonsterTarget = 2;

        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly int Damage;
        public readonly int Target;

        /// <summary>
        /// Where the blow throws: along +X, as CCollisionData::Set gives every hit, unless its maker sets the hit's velocity.
        /// </summary>
        public Vector3 BlowDirection;

        private int TicksLeft;
        private int Phase;

        public bool IsActive
        {
            get
            {
                return TicksLeft > 0;
            }
        }

        public DungeonBlast(Vector3 Position, float Scale, int Damage, int Target)
        {
            this.Position = Position;
            this.Damage = Damage;
            this.Target = Target;
            Radius = RadiusPerScale * Scale;
            TicksLeft = (int)(TicksPerScale * Scale);
            Phase = TestPhase;
            BlowDirection = Vector3.UnitX;
        }

        /// <summary>
        /// SetBombEffect: the blast starts with the explosion's sound unless 3 already run, in which case it is lost and null is returned.
        /// </summary>
        public static DungeonBlast AddBlast(List<DungeonBlast> ListBlast, Vector3 Position, float Scale, int Damage, int Target, DungeonSounds Sounds)
        {
            int ActiveBlastCount = 0;
            foreach (DungeonBlast ActiveBlast in ListBlast)
            {
                if (ActiveBlast.IsActive)
                {
                    ++ActiveBlastCount;
                }
            }

            if (ActiveBlastCount >= MaximumBlastCount)
            {
                return null;
            }

            DungeonBlast NewBlast = new DungeonBlast(Position, Scale, Damage, Target);
            ListBlast.Add(NewBlast);
            Sounds.Play(DungeonSoundNumbers.Explosion);
            return NewBlast;
        }

        /// <summary>
        /// One tick: the blow tests when its phase is back at 10, then its phase and its life count down. A blast's blow throws along its blow direction, +X unless set,
        /// the direction CCollisionData::Set gives every hit until a shot sets its own. Monsters test it in their own step, before the player.
        /// </summary>
        public void Update(DungeonPlayer Player, List<DungeonMonster> ListMonster)
        {
            List<DungeonPlayer> ListPlayer = new List<DungeonPlayer>();
            ListPlayer.Add(Player);
            Update(ListPlayer, ListMonster);
        }

        public void Update(List<DungeonPlayer> ListPlayer, List<DungeonMonster> ListMonster)
        {
            if (!IsActive)
            {
                return;
            }

            if (Phase == TestPhase && (Target & MonsterTarget) != 0)
            {
                HitMonsters(ListMonster);
            }

            bool IsPlayerHit = false;
            foreach (DungeonPlayer FloorPlayer in ListPlayer)
            {
                if (Phase == TestPhase && (Target & PlayerTarget) != 0 && FloorPlayer.CanBeHit && DungeonMonster.IsTouchingPlayer(FloorPlayer, Position, Radius))
                {
                    FloorPlayer.ReceiveHit(Damage, DungeonPlayer.HitEffects.None, true, FloorPlayer.Position - BlowDirection, Position, null);
                    IsPlayerHit = true;
                }
            }

            if (IsPlayerHit && Target != BothTargets)
            {
                TicksLeft = 0;
                return;
            }

            if (Phase > 0)
            {
                --Phase;
            }
            else
            {
                Phase = TestPhase;
            }

            --TicksLeft;
        }

        private void HitMonsters(List<DungeonMonster> ListMonster)
        {
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (!ActiveMonster.CanBeHitByItem())
                {
                    continue;
                }

                ActiveMonster.PoseModel();
                if (ActiveMonster.GetHitBodySphere(Position, Radius) == null || ActiveMonster.IsGuarding())
                {
                    continue;
                }

                ActiveMonster.ReceiveItemHit(Damage, Item.ItemUses.None, false);
            }
        }
    }
}
