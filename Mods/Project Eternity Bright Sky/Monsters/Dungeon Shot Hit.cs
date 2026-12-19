using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The hit a player's shot records (CCollisionData::Set with a life of 2): the monsters look for it on the next two ticks, and the first
    /// body sphere it reaches takes it, which ends it. A monster's shot that targets monsters too records one with its shooter, which no monster
    /// takes: it can only anger the others.
    /// </summary>
    public class DungeonShotHit
    {
        public const int LifeTicks = 2;

        /// <summary>
        /// The hit flag (0x1000) that angers a monster another monster's shot reaches.
        /// </summary>
        public const int AngerFlag = 0x1000;

        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly int Damage;

        /// <summary>
        /// The character whose shot left the hit, the hit id monster scripts read (owner x 10 + attack number), and whether the monster
        /// flinches: Xiao's stones and Osmond's bullets and flame hurt without it (MONSTER_DMG_NONE).
        /// </summary>
        public readonly int Character;
        public readonly int HitId;
        public readonly bool Flinches;

        /// <summary>
        /// The monster whose shot left the hit with its hit flags, or null for a player's shot.
        /// </summary>
        public readonly DungeonMonster Shooter;
        public readonly int HitFlags;
        public int TicksLeft;

        public DungeonShotHit(Vector3 Position, float Radius, int Damage, int Character, int HitId, bool Flinches)
        {
            this.Position = Position;
            this.Radius = Radius;
            this.Damage = Damage;
            this.Character = Character;
            this.HitId = HitId;
            this.Flinches = Flinches;
            Shooter = null;
            HitFlags = 0;
            TicksLeft = LifeTicks;
        }

        public DungeonShotHit(Vector3 Position, float Radius, int Damage, DungeonMonster Shooter, int HitFlags)
        {
            this.Position = Position;
            this.Radius = Radius;
            this.Damage = Damage;
            Character = 0;
            HitId = 0;
            Flinches = false;
            this.Shooter = Shooter;
            this.HitFlags = HitFlags;
            TicksLeft = LifeTicks;
        }
    }
}
