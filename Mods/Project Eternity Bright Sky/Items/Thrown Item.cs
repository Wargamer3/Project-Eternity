using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item in flight after Toan threw it (CMainItemModel, ITEM_MODEL_THROWN). Each tick it moves along its arc (ItemThrowStep): it falls 0.12
    /// faster, bounces off the map, and lands 45 ticks after it was thrown, or at once when it reaches a monster's body.
    /// </summary>
    public class ThrownItem
    {
        public const int FlightTicks = 45;

        private const float Gravity = 0.12f;
        private const float AimTicks = 20f;
        private const float LaunchScale = 0.8f;
        private const float MonsterReach = 1.5f;
        private const float BounceLift = 1.3f;
        private const float BounceKeep = 0.4f;

        public readonly Item Definition;
        public Vector3 Position;
        public Vector3 Velocity;

        private int Ticks;

        public ThrownItem(Item Definition, Vector3 Position, Vector3 Velocity)
        {
            this.Definition = Definition;
            this.Position = Position;
            this.Velocity = Velocity;
            Ticks = 0;
        }

        /// <summary>
        /// The speed BattleActionThlow throws at (ParabolicInitialVector over 20 ticks, then scaled by 0.8). The game negates the rise it works
        /// out, so the arc peaks higher than the aimed point and the item comes down further on.
        /// </summary>
        public static Vector3 GetLaunchVelocity(Vector3 From, Vector3 Target)
        {
            Vector3 Velocity = new Vector3((Target.X - From.X) / AimTicks, 0f, (Target.Z - From.Z) / AimTicks);
            Velocity.Y = -(2f * (Target.Y - From.Y) - AimTicks * (Gravity * AimTicks)) / (2f * AimTicks);
            return Velocity * LaunchScale;
        }

        /// <summary>
        /// One tick of flight. Returns true when the item lands this tick.
        /// </summary>
        public bool Update(DungeonCollision Collision, List<DungeonMonster> ListMonster)
        {
            if (Step(Collision, ListMonster))
            {
                Ticks = FlightTicks;
            }

            ++Ticks;
            return Ticks >= FlightTicks;
        }

        /// <summary>
        /// ItemThrowStep: true when the item, where it stands before moving, is within 1.5 of a monster's body sphere. Otherwise it moves; a move
        /// meeting the map reflects off it, keeps 0.4 of the reflected move as its speed and stands 1.3 out from the surface.
        /// </summary>
        private bool Step(DungeonCollision Collision, List<DungeonMonster> ListMonster)
        {
            Vector3 NextPosition = Position + Velocity;
            Velocity.Y -= Gravity;

            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                Vector3 SphereCenter;
                if (ActiveMonster.IsAlive && ActiveMonster.GetTouchedBodySphereCenter(Position, MonsterReach, out SphereCenter))
                {
                    return true;
                }
            }

            Vector3 HitPosition;
            Vector3 HitNormal;
            int PieceNumber;
            if (Collision.GetSurfaceHit(Position, NextPosition - Position, DungeonCollision.ShotMode, out HitPosition, out PieceNumber, out HitNormal))
            {
                float Distance = 2f * Vector3.Dot(HitNormal, Position - HitPosition);
                Velocity = (HitPosition - Position) + HitNormal * Distance;
                Velocity *= BounceKeep;
                Position = HitPosition + HitNormal * BounceLift;
                return false;
            }

            Position = NextPosition;
            return false;
        }
    }
}
