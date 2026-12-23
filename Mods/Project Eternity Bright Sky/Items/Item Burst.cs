using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Atlamillia effect a gem or Holy Water starts where it lands (MasekiEffect, a CSHOT_EFFECT that does not move). It plays its item's
    /// ThrowMotion once and ends one key frame before the motion's end. Its life counts down first; while it is not 0, the effect records a hit
    /// of radius 10 lasting 2 ticks, then waits ThrowWait ticks before the next one. Holy Water has no life (life_time stays -1), so it hurts as
    /// long as it shows. The effect of each element has 3 slots, busy until the motion ends: a burst thrown while all 3 show is lost.
    /// Holy Water and the Sacred Gem share the holy one.
    /// </summary>
    public class ItemBurst
    {
        public const int SlotCount = 3;
        public const Item.ItemUses ElementMask = Item.ItemUses.Fire | Item.ItemUses.Ice | Item.ItemUses.Thunder | Item.ItemUses.Wind | Item.ItemUses.Holy;

        private const float HitRadius = 10f;
        private const int HitTicks = 2;
        private const float LastMotionFrame = 1f;

        public readonly Vector3 Position;
        public readonly Item Definition;
        public readonly int Damage;
        public readonly Item.ItemUses Element;

        /// <summary>
        /// CSHOT_EFFECT::Set aims the effect from where it lands toward the point (0, 1, 0) of the floor: the game passes its up vector as the target.
        /// </summary>
        public readonly Matrix Rotation;

        private int TicksLeft;
        private int WaitLeft;
        private bool IsMotionStarted;

        /// <summary>
        /// The key frame of the item's ThrowMotion the effect shows.
        /// </summary>
        public float MotionFrame;

        public bool IsActive;

        public ItemBurst(Vector3 Position, Item Definition, int Damage)
        {
            this.Position = Position;
            this.Definition = Definition;
            this.Damage = Damage;
            Element = Definition.Uses & ElementMask;
            TicksLeft = Definition.ThrowTicks;
            WaitLeft = 0;
            IsMotionStarted = false;
            MotionFrame = Definition.ThrowMotion.Start;
            IsActive = true;

            Vector3 Aim = Vector3.UnitY - Position;
            Rotation = Matrix.Identity;
            if (Aim.LengthSquared() > 0.000001f)
            {
                Aim.Normalize();
                Rotation = DungeonShot.GetFacingRotation(Aim);
            }
        }

        /// <summary>
        /// CSHOT_EFFECT::Step, then the model's step: the effect ends once its motion reaches its last key frame, before it hurts; otherwise
        /// the life counts down and the effect hurts while the life is not 0. The motion starts advancing on the tick after the throw.
        /// </summary>
        public void Update(List<ItemHit> ListItemHit)
        {
            if (!IsActive)
            {
                return;
            }

            if (MotionFrame >= Definition.ThrowMotion.End - LastMotionFrame)
            {
                IsActive = false;
                return;
            }

            if (TicksLeft > 0)
            {
                --TicksLeft;
            }

            if (TicksLeft != 0)
            {
                if (WaitLeft <= 0)
                {
                    ListItemHit.Add(new ItemHit(Position, HitRadius, Damage, HitTicks, Element, Definition.HurtsOnlyUndead));
                    WaitLeft = Definition.ThrowWait;
                }
                else
                {
                    --WaitLeft;
                }
            }

            if (IsMotionStarted)
            {
                MotionFrame += Definition.ThrowMotion.Speed;
            }

            IsMotionStarted = true;
        }

        /// <summary>
        /// True when one of the 3 slots of this element's effect is free.
        /// </summary>
        public static bool HasFreeSlot(List<ItemBurst> ListItemBurst, Item.ItemUses Element)
        {
            int RunningCount = 0;
            foreach (ItemBurst ActiveBurst in ListItemBurst)
            {
                if (ActiveBurst.IsActive && ActiveBurst.Element == Element)
                {
                    ++RunningCount;
                }
            }

            return RunningCount < SlotCount;
        }
    }
}
