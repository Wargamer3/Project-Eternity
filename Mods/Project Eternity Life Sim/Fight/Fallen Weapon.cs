using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon a spell made fall, which the spell can move on its own as long as it lies on the ground, as one that sprouted legs.
    public sealed class FallenWeapon
    {
        private const int DirectionCount = 8;

        public readonly Weapon Weapon;
        // The chunk it lies in.
        private MapInfo Area;

        private FallenWeapon(Weapon Weapon, MapInfo Area)
        {
            this.Weapon = Weapon;
            this.Area = Area;
        }

        // The weapon the creature was about to draw or to pick up falls in its space.
        public static FallenWeapon DropFrom(PlayerCharacter Creature, EncounterWeaponTarget WeaponTarget)
        {
            MapInfo Area = CombatFrame.FrameOf(Creature);
            PlayerCharacter LastHolder = Creature;
            if (WeaponTarget.Drop == null)
            {
                Creature.Combat.LoseCarriedWeapon(WeaponTarget.Weapon);
            }
            else
            {
                LastHolder = WeaponTarget.Drop.LastHolder;
                WeaponTarget.DropChunk.RemoveDroppedWeapon(WeaponTarget.Weapon);
            }

            Area.AddDroppedWeapon(WeaponTarget.Weapon, Creature.Position, LastHolder);
            return new FallenWeapon(WeaponTarget.Weapon, Area);
        }

        // False once a creature picked it up.
        public bool IsOnGround()
        {
            return Area.GetDroppedWeapon(Weapon) != null;
        }

        // It moves in a random direction, up to what stands in its way, and falls to what is under it there.
        public void MoveAtRandom(float Feet)
        {
            DroppedWeapon Drop = Area.GetDroppedWeapon(Weapon);
            float Angle = RandomHelper.Next(DirectionCount) * MathHelper.TwoPi / DirectionCount;
            Vector3 Direction = new Vector3((float)Math.Cos(Angle), 0f, (float)Math.Sin(Angle));
            Vector3 Start = ChunkOrigin.ModelWorld(Drop.Position, ChunkOrigin.Shift(Area)) + Vector3.Up * (PhysicsManager.CharacterLength * .25f);
            float Distance = PracticeMath.ToUnits(Feet);
            if (TraversalSurfaces.Pick(ChunkCross.ChunksNear(Area, Drop.Position, Distance), new Ray(Start, Direction), Distance, false, out ChunkSurfaceHit Barrier))
            {
                Distance = Math.Max(0f, Barrier.Distance - 1f);
            }

            Vector3 End = Start + Direction * Distance;
            MapInfo EndArea = ChunkCross.At(End.X, End.Z);
            if (EndArea == null)
            {
                EndArea = Area;
            }

            Vector3 Shift = ChunkOrigin.Shift(EndArea);
            Area.RemoveDroppedWeapon(Weapon);
            EndArea.AddDroppedWeapon(Weapon, new Vector3(End.X - Shift.X, End.Z - Shift.Z, End.Y - Shift.Y), Drop.LastHolder);
            Area = EndArea;
        }
    }
}
