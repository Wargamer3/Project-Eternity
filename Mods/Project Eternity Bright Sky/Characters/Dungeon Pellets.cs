using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The characters' plain shots: 12 slots for Xiao's stones and 16 for Osmond's bullets, as the game keeps them. Each tick a shot tests
    /// checkCollision with a radius of 2: a monster's body sphere it overlaps where it is, then the map its move crosses. Meeting a monster
    /// it leaves a hit record where it is and ends; meeting the map it ends, leaving its record only when it does so (the stone does, the
    /// bullet does not), and a spark where it met the map when its step makes one (the bullet, OzumondShotEffect's 16 slots).
    /// </summary>
    public class DungeonPellets
    {
        public const int SlotCount = 28;
        public const int SparkCount = 16;
        public const float CollisionRadius = 2f;

        public readonly DungeonPellet[] ArrayPellet;
        public readonly DungeonSpark[] ArraySpark;

        public DungeonPellets()
        {
            ArrayPellet = new DungeonPellet[SlotCount];
            for (int P = 0; P < SlotCount; ++P)
            {
                ArrayPellet[P] = new DungeonPellet();
            }

            ArraySpark = new DungeonSpark[SparkCount];
            for (int S = 0; S < SparkCount; ++S)
            {
                ArraySpark[S] = new DungeonSpark();
            }
        }

        /// <summary>
        /// A free slot for a new shot, or null when every slot flies.
        /// </summary>
        public DungeonPellet GetFreePellet()
        {
            foreach (DungeonPellet ActivePellet in ArrayPellet)
            {
                if (!ActivePellet.IsActive)
                {
                    return ActivePellet;
                }
            }

            return null;
        }

        public void Clear()
        {
            foreach (DungeonPellet ActivePellet in ArrayPellet)
            {
                ActivePellet.IsActive = false;
            }

            foreach (DungeonSpark ActiveSpark in ArraySpark)
            {
                ActiveSpark.TicksLeft = DungeonSpark.Off;
            }
        }

        /// <summary>
        /// The pellets move (OzumondShot.Step), then every spark loses a tick (OzumondShotEffect.Step), one set this tick too.
        /// </summary>
        public void Update(DungeonCollision Collision, List<DungeonMonster> ListMonster, List<DungeonShotHit> ListShotHit)
        {
            foreach (DungeonPellet ActivePellet in ArrayPellet)
            {
                if (ActivePellet.IsActive)
                {
                    UpdatePellet(ActivePellet, Collision, ListMonster, ListShotHit);
                }
            }

            foreach (DungeonSpark ActiveSpark in ArraySpark)
            {
                if (ActiveSpark.TicksLeft >= 0)
                {
                    --ActiveSpark.TicksLeft;
                }
            }
        }

        /// <summary>
        /// CHIT_MACHINGUN_EFFECT::Set: the first spark off starts at the step's ticks; with all 16 shown, none.
        /// </summary>
        private void AddSpark(Vector3 Position, PlayerShotStep SparkStep)
        {
            foreach (DungeonSpark ActiveSpark in ArraySpark)
            {
                if (ActiveSpark.TicksLeft < 0)
                {
                    ActiveSpark.Position = Position;
                    ActiveSpark.TicksLeft = SparkStep.MapSparkTicks;
                    ActiveSpark.Look = SparkStep;
                    return;
                }
            }
        }

        private void UpdatePellet(DungeonPellet ActivePellet, DungeonCollision Collision, List<DungeonMonster> ListMonster,
            List<DungeonShotHit> ListShotHit)
        {
            --ActivePellet.TicksLeft;
            if (ActivePellet.TicksLeft <= 0)
            {
                ActivePellet.IsActive = false;
                return;
            }

            Vector3 SphereCenter;
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (ActiveMonster.IsAlive && ActiveMonster.GetTouchedBodySphereCenter(ActivePellet.Position, CollisionRadius, out SphereCenter))
                {
                    AddHit(ActivePellet, ListShotHit);
                    return;
                }
            }

            Vector3 HitPosition;
            int PieceNumber;
            Vector3 HitNormal;
            if (Collision.GetSurfaceHit(ActivePellet.Position, ActivePellet.Velocity, DungeonCollision.ShotMode, out HitPosition, out PieceNumber, out HitNormal))
            {
                Collision.StrikePiece(PieceNumber);
                if (ActivePellet.HitsOnMap)
                {
                    AddHit(ActivePellet, ListShotHit);
                }

                if (ActivePellet.SparkStep != null && ActivePellet.SparkStep.MapSparkTicks > 0)
                {
                    AddSpark(HitPosition, ActivePellet.SparkStep);
                }

                ActivePellet.IsActive = false;
                return;
            }

            ActivePellet.Position += ActivePellet.Velocity;
        }

        private static void AddHit(DungeonPellet ActivePellet, List<DungeonShotHit> ListShotHit)
        {
            DungeonShotHit NewHit = new DungeonShotHit(ActivePellet.Position, ActivePellet.HitRadius, ActivePellet.Damage, ActivePellet.Character,
                ActivePellet.HitId, ActivePellet.Flinches);
            NewHit.TicksLeft = ActivePellet.HitTicks;
            ListShotHit.Add(NewHit);
            ActivePellet.IsActive = false;
        }
    }
}
