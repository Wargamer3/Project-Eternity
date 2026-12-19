using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A bullet of a gun (ShotNormalGun and the effect script 銃弾): it leaves the grip frame along the barrel at 20 a tick for 60 ticks and
    /// stops at a wall. Each tick its hit (ユリス銃攻撃, hurting up to 300 from where it was fired) becomes the line of its last move, radius 1;
    /// it stops once the hit has touched something. It is drawn by its effect (銃弾), which goes when it stops, or as a streak of its last move
    /// when the effect is missing.
    /// </summary>
    public class ActionBullet
    {
        public const float Speed = 20f;
        public const int LifeTicks = 60;
        public const float HitRadius = 1f;

        public Vector3 Position;
        public Vector3 LastPosition;
        public readonly Vector3 Velocity;
        public readonly ActionCollisionPrimitive Primitive;
        public int Ticks;
        public bool IsAlive;

        /// <summary>
        /// The bullet's effect script (銃弾), or null.
        /// </summary>
        public ActionEffect Effect;

        public ActionBullet(Vector3 Position, Vector3 Direction, ActionCollisionPrimitive Primitive)
        {
            this.Position = Position;
            this.Primitive = Primitive;
            LastPosition = Position;
            Velocity = Direction * Speed;
            Ticks = 0;
            IsAlive = true;
            Effect = null;
        }

        public void Step(DungeonCollision Collision)
        {
            if (Ticks >= LifeTicks)
            {
                IsAlive = false;
                return;
            }

            LastPosition = Position;

            Vector3 HitPosition;
            int PieceNumber;
            Vector3 HitNormal;
            if (Collision.GetSurfaceHit(Position, Velocity, ActionCharacter.ShotCollisionMode, out HitPosition, out PieceNumber, out HitNormal))
            {
                Position = HitPosition;
                IsAlive = false;
                return;
            }

            Position += Velocity;
            if (Primitive != null)
            {
                Primitive.SetCoord(LastPosition, Position, HitRadius);
                if (Primitive.HitNumber > 0)
                {
                    IsAlive = false;
                    return;
                }
            }

            ++Ticks;
        }
    }
}
