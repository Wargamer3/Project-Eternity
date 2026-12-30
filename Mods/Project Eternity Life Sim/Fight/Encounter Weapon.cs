using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DroppedWeapon : ILifeInteractable
    {
        public readonly Weapon Weapon;
        public readonly Vector3 Position;
        // The character that threw it or let go of it, which a tether still ties to it. Null for one that has lain there since the world was loaded.
        public readonly PlayerCharacter LastHolder;
        public string InteractionName => Weapon.Name;
        public float InteractionWidth => 0f;
        public float InteractionLength => 0f;
        public int InteractionFloor => BuildFloor.Index(Position.Z);

        internal DroppedWeapon(Weapon Weapon, Vector3 Position, PlayerCharacter LastHolder)
        {
            this.Weapon = Weapon;
            this.Position = Position;
            this.LastHolder = LastHolder;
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
                return Holder.Name + " - " + Weapon.Name;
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

        public abstract override float GetReturningThrowRangeFeet(Weapon ThrownWeapon);
    }

    // A thrown weapon out of the hand of its thrower. With a returning throw stance it waits where it struck and comes back at the end of the turn; otherwise it falls to the
    // ground there once its Strike is over.
    public sealed class EncounterWeaponFlight
    {
        internal readonly PlayerCharacter Thrower;
        internal readonly Weapon Weapon;
        internal readonly float RangeFeet;
        public readonly bool ReturnsAtTurnEnd;
        // It comes back to the hand once its Strike is over whatever the weapon, as one a spell hurls.
        public readonly bool ReturnsAfterStrike;
        // It flies back once its Strike is over, as far as its range increment.
        public bool Rebounds;
        internal Vector3 Origin;
        // The chunk whose frame Origin is in.
        internal MapInfo OriginFrame;
        internal PlayerCharacter OriginCreature;

        public EncounterWeaponFlight(PlayerCharacter Thrower, Weapon Weapon, float RangeFeet, bool ReturnsAtTurnEnd)
            : this(Thrower, Weapon, RangeFeet, ReturnsAtTurnEnd, Weapon.ReturnsAfterThrow)
        {
        }

        public EncounterWeaponFlight(PlayerCharacter Thrower, Weapon Weapon, float RangeFeet, bool ReturnsAtTurnEnd, bool ReturnsAfterStrike)
        {
            this.ReturnsAfterStrike = ReturnsAfterStrike;
            this.Thrower = Thrower;
            this.Weapon = Weapon;
            this.RangeFeet = RangeFeet;
            this.ReturnsAtTurnEnd = ReturnsAtTurnEnd;
            Origin = Thrower.Position;
            OriginFrame = CombatFrame.FrameOf(Thrower);
            OriginCreature = Thrower;
        }

        public void LeaveHand()
        {
            Thrower.Combat.ReleaseWeapon(Weapon);
            CarriedWeapons.DrawNextCopy(Thrower, Weapon);
        }

        // The weapon falls to the ground where it struck.
        public void Land()
        {
            DropAt(ChunkOrigin.ModelWorld(Origin, ChunkOrigin.Shift(OriginFrame)));
        }

        // The weapon flies back from where it struck to its thrower, who catches it; a solid on the way drops it there, in the chunk under the drop. One that rebounds farther
        // than its range increment falls once it has flown that far.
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
                    DropAt(DropPoint - Height);
                    return;
                }
            }

            float ReboundDistance = PracticeMath.ToUnits(RangeFeet);
            if (Rebounds && !ReturnsAfterStrike && Distance > ReboundDistance)
            {
                DropAt(From + Direction / Distance * ReboundDistance - Height);
                return;
            }

            if (Thrower.Combat.TakeInHand(Weapon))
            {
                Thrower.Animation.Projectiles.ReturnWeapon(Weapon, Distance);
                return;
            }

            Drop(ThrowerFrame, Thrower.Position);
        }

        // Drops the weapon under the absolute point, in the chunk there. The point is as high as the feet of the creatures that the weapon flew between.
        private void DropAt(Vector3 DropPoint)
        {
            MapInfo DropFrame = ChunkCross.At(DropPoint.X, DropPoint.Z);
            if (DropFrame == null)
            {
                DropFrame = OriginFrame;
            }

            Vector3 Shift = ChunkOrigin.Shift(DropFrame);
            Drop(DropFrame, new Vector3(DropPoint.X - Shift.X, DropPoint.Z - Shift.Z, DropPoint.Y - Shift.Y));
        }

        private void Drop(MapInfo Area, Vector3 Position)
        {
            Thrower.Animation.Projectiles.RemoveWeapon(Weapon);
            Thrower.Combat.ListWeapon.Remove(Weapon);
            Area.AddDroppedWeapon(Weapon, Position, Thrower);
            Thrower.Combat.GetActiveStance();
            Thrower.ActiveSpells.EndSpellsOnReleasedWeapon(Weapon);
            Thrower.Animation.PrepareWeaponClips();
            Thrower.Logs.AddLog(Weapon.Name + " falls to the ground.");
        }
    }

    public abstract class EncounterWeaponAction
    {
        // What the action is taken on: a weapon another creature holds, one its user holds, one its user carries out of its hands, or one on the ground.
        public enum Targets { Held, Own, Carried, Ground }
        public readonly Targets Target;
        // How far on the ground the weapon can lie, 0 for within reach of a hand.
        public readonly float GroundReachFeet;
        // What the gesture of the action is chosen by (ManeuverNames). Null for an action without a gesture.
        public readonly string ManeuverName;

        protected EncounterWeaponAction(Targets Target)
            : this(Target, null)
        {
        }

        protected EncounterWeaponAction(Targets Target, string ManeuverName)
            : this(Target, ManeuverName, 0f)
        {
        }

        protected EncounterWeaponAction(Targets Target, string ManeuverName, float GroundReachFeet)
        {
            this.Target = Target;
            this.ManeuverName = ManeuverName;
            this.GroundReachFeet = GroundReachFeet;
        }

        // An action that draws a weapon or picks one up takes it in hand.
        public CreatureAction.Kinds GetActionKind()
        {
            if (Target == Targets.Carried || Target == Targets.Ground)
            {
                return CreatureAction.Kinds.WeaponInHand;
            }

            return CreatureAction.Kinds.Other;
        }

        // What the AI expects it to take from the hostile creature that holds the weapon, in average damage, less what its failure would cost the character
        // (AIActionPreview.ExpectedWeakening). 0 for one that isn't made to weaken.
        public virtual int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
        {
            return 0;
        }

        public abstract bool CanUse(Skirmish Fight, PlayerCharacter Character);
        public abstract bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection);
        public abstract void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection);
    }
}
