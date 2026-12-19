using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DroppedWeapon : ILifeInteractable
    {
        public readonly Weapon Weapon;
        public readonly Vector3 Position;
        public string InteractionName => Weapon.Name;
        public float InteractionWidth => 0f;
        public float InteractionLength => 0f;
        public int InteractionFloor => BuildFloor.Index(Position.Z);

        internal DroppedWeapon(Weapon Weapon, Vector3 Position)
        {
            this.Weapon = Weapon;
            this.Position = Position;
        }

        public bool TryGetInteractionPosition(MapInfo Area, out Vector3 Position)
        {
            Position = this.Position;
            return Area != null && Area.ListDroppedWeapon.Contains(this);
        }
    }

    public sealed class EncounterWeaponTarget
    {
        public readonly PlayerCharacter Holder;
        public readonly Weapon Weapon;
        public readonly DroppedWeapon Drop;
        // The chunk the dropped weapon lies in, whose frame its position is in.
        public readonly MapInfo DropChunk;

        internal EncounterWeaponTarget(PlayerCharacter Holder, Weapon Weapon, DroppedWeapon Drop, MapInfo DropChunk)
        {
            this.Holder = Holder;
            this.Weapon = Weapon;
            this.Drop = Drop;
            this.DropChunk = DropChunk;
        }

        public override string ToString()
        {
            if (Holder != null)
            {
                return Holder.Name + " • " + Weapon.Name;
            }
            return Weapon.Name + " (on ground)";
        }
    }

    public abstract class ReturningThrowStance : CombatStance
    {
        protected ReturningThrowStance()
            : base(null, false, 0, null)
        {
        }

        public abstract float GetRangeFeet(Weapon Weapon);
    }

    public sealed class EncounterWeaponFlight
    {
        internal readonly PlayerCharacter Thrower;
        internal readonly Weapon Weapon;
        internal readonly float RangeFeet;
        internal Vector3 Origin;
        // The chunk whose frame Origin is in.
        internal MapInfo OriginFrame;
        internal PlayerCharacter OriginCreature;

        public EncounterWeaponFlight(PlayerCharacter Thrower, Weapon Weapon, float RangeFeet)
        {
            this.Thrower = Thrower;
            this.Weapon = Weapon;
            this.RangeFeet = RangeFeet;
            Origin = Thrower.Position;
            OriginFrame = CombatFrame.FrameOf(Thrower);
            OriginCreature = Thrower;
        }

        // The weapon flies back from where it struck to its thrower, who catches it; a solid on the way drops it there, in the chunk under the drop.
        internal void Finish()
        {
            MapInfo ThrowerFrame = CombatFrame.FrameOf(Thrower);
            Vector3 Height = Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            Vector3 From = ChunkOrigin.ModelWorld(Origin, ChunkOrigin.Shift(OriginFrame)) + Height;
            Vector3 To = ChunkOrigin.ModelWorld(Thrower.Position, ChunkOrigin.Shift(ThrowerFrame)) + Height;
            Vector3 Direction = To - From;
            float Distance = Direction.Length();
            MapInfo[] ArrayChunk = new MapInfo[] { OriginFrame };
            if (ThrowerFrame != OriginFrame)
            {
                ArrayChunk = new MapInfo[] { OriginFrame, ThrowerFrame };
            }

            if (Distance > .1f)
            {
                Ray ReturnPath = new Ray(From, Direction / Distance);
                if (TraversalSurfaces.Pick(ArrayChunk, ReturnPath, Distance - .1f, false, out ChunkSurfaceHit Barrier))
                {
                    Vector3 DropPoint = ReturnPath.Position + ReturnPath.Direction * Math.Max(0f, Barrier.Distance - 1f);
                    MapInfo DropFrame = ChunkCross.At(DropPoint.X, DropPoint.Z);
                    if (DropFrame == null)
                    {
                        DropFrame = OriginFrame;
                    }

                    Vector3 Shift = ChunkOrigin.Shift(DropFrame);
                    float DropHeight = Math.Max(0f, DropPoint.Y - Shift.Y - Height.Y);
                    if (TraversalSurfaces.Pick(ArrayChunk, new Ray(DropPoint, Vector3.Down), 4096f, false, out ChunkSurfaceHit Ground))
                    {
                        DropHeight = Ground.WorldPosition.Y - Shift.Y;
                    }

                    Drop(DropFrame, new Vector3(DropPoint.X - Shift.X, DropPoint.Z - Shift.Z, DropHeight));
                    return;
                }
            }

            if (Thrower.Combat.CatchThrownWeapon(Weapon))
            {
                return;
            }

            Drop(ThrowerFrame, Thrower.Position);
        }

        private void Drop(MapInfo Area, Vector3 Position)
        {
            Thrower.Combat.ListWeapon.Remove(Weapon);
            Area.AddDroppedWeapon(Weapon, Position);
            Thrower.Logs.AddLog(Weapon.Name + " falls to the ground.");
        }
    }

    public abstract class EncounterWeaponAction
    {
        public enum Targets { Held, Own, Ground }
        public readonly Targets Target;

        protected EncounterWeaponAction(Targets Target)
        {
            this.Target = Target;
        }

        public abstract bool CanUse(Skirmish Fight, PlayerCharacter Character);
        public abstract bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection);
        public abstract void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection);
    }
}
