using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A hit a thrown item leaves where it lands, as CCollisionData::Set records it for monsters only: it lasts a few ticks and the first monster
    /// whose body it reaches takes it, which ends it. A guarding monster blocks it and leaves it for the others.
    /// </summary>
    public class ItemHit
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly int Damage;
        public readonly Item.ItemUses Flags;
        public readonly bool HurtsOnlyUndead;

        private int TicksLeft;

        public bool IsActive
        {
            get
            {
                return TicksLeft > 0;
            }
        }

        /// <summary>
        /// Flags carry the hit's element or ailment.
        /// </summary>
        public ItemHit(Vector3 Position, float Radius, int Damage, int Ticks, Item.ItemUses Flags, bool HurtsOnlyUndead)
        {
            this.Position = Position;
            this.Radius = Radius;
            this.Damage = Damage;
            this.Flags = Flags;
            this.HurtsOnlyUndead = HurtsOnlyUndead;
            TicksLeft = Ticks;
        }

        /// <summary>
        /// One tick: monsters test the hit in their order, then its life counts down.
        /// </summary>
        public void Update(List<DungeonMonster> ListMonster)
        {
            if (!IsActive)
            {
                return;
            }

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

                ActiveMonster.ReceiveItemHit(Damage, Flags, HurtsOnlyUndead);
                TicksLeft = 0;
                return;
            }

            --TicksLeft;
        }
    }
}
