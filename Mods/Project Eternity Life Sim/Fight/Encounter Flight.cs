using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterFlight
    {
        private static readonly JumpLandingProtection GentleLanding = new GentleLandingProtection();
        internal readonly EncounterFlightRule Rule;
        // The active spell that gives the flight. The flight ends with it.
        internal readonly ActiveSpell FlightSpell;
        private readonly int SpellRank;
        private Vector3 HeldPosition;
        // The chunk whose frame HeldPosition is in.
        private MapInfo HeldFrame;
        internal bool UsedFlyAction;
        // An effect brought the creature down: it doesn't hold its place in the air at the end of its turn while it falls. It ends once the creature Flies again.
        private bool WasGrounded;
        internal bool Holding { get; private set; }

        public EncounterFlight(EncounterFlightRule Rule, int SpellRank, ActiveSpell FlightSpell)
        {
            this.Rule = Rule;
            this.SpellRank = SpellRank;
            this.FlightSpell = FlightSpell;
        }

        // The spell's rounds pass with the other active spells of the character, before its flights.
        internal bool IsActive()
        {
            return FlightSpell.RoundsLeft > 0;
        }

        internal string EndTurn(PlayerCharacter Character)
        {
            bool Flew = UsedFlyAction;
            UsedFlyAction = false;
            if (WasGrounded)
            {
                return string.Empty;
            }

            if (Character.CurrentHP <= 0 || !Character.Movement.PhysicsDriven)
            {
                Release(Character);
                return string.Empty;
            }
            if (!Holding && (Character.Movement.Swimming.Active || Character.Movement.CurrentPose != Pose.MidAir && !Character.Movement.Jumping.Airborne))
            {
                return string.Empty;
            }
            if (IsOnSolidGround(Character))
            {
                SetPosition(Character, false);
                return string.Empty;
            }
            string Result;
            if (Rule.RequiresFlyAction && !Flew)
            {
                Release(Character);
                Result = Character.Name + " ends their turn without Flying and falls.";
            }
            else if (Rule.HoldsAtTurnEnd(Character, SpellRank, out Result))
            {
                SetPosition(Character, false);
            }
            else
            {
                Release(Character);
            }
            if (!string.IsNullOrEmpty(Result))
            {
                Character.Logs.AddLog(Result);
            }
            return Result;
        }

        internal void SetPosition(PlayerCharacter Character, bool Moving)
        {
            if (Moving)
            {
                WasGrounded = false;
            }

            HeldPosition = Character.Position;
            HeldFrame = CombatFrame.FrameOf(Character);
            Holding = Moving || !IsOnSolidGround(Character);
            Character.Combat.Fall.Reset(Character, HeldPosition.Z);
            if (Holding)
            {
                Character.Movement.CurrentPose = Pose.MidAir;
            }
        }

        internal bool HoldForPhysics(PlayerCharacter Character, PhysicsManager Physics)
        {
            if (!Holding)
            {
                return false;
            }
            Vector3 Held = CombatFrame.PointForCreature(Character, HeldPosition, HeldFrame);
            if (Character.CurrentHP <= 0 || Character.Combat.Prone || Vector3.DistanceSquared(Character.Position, Held) > 1f)
            {
                Release(Character);
                return false;
            }
            Physics.MoveTraversalBody(Character, Held);
            return true;
        }

        internal void Release(PlayerCharacter Character)
        {
            if (Holding)
            {
                Holding = false;
                Character.Combat.Fall.Reset(Character, Character.Position.Z);
                Character.Combat.Fall.BeginDrop(Character, Character.Position.Z);
            }
        }

        // The spell of the flight ended while the creature flies: it falls, or with a flight that lands gently, it reaches the ground without damage from the fall.
        internal void EndWithSpell(PlayerCharacter Character)
        {
            Ground(Character, Rule.LandsGentlyAtEnd);
        }

        // The creature stops flying where it is: it falls, or reaches the ground without damage from the fall when it lands gently.
        public void Ground(PlayerCharacter Character, bool LandsGently)
        {
            WasGrounded = true;
            if (Holding && LandsGently)
            {
                Holding = false;
                Character.Combat.Fall.Reset(Character, Character.Position.Z);
                Character.Combat.Fall.BeginDrop(Character, Character.Position.Z, GentleLanding);
                return;
            }

            Release(Character);
        }

        private static bool IsOnSolidGround(PlayerCharacter Character)
        {
            return Character.Movement.PhysicsDriven && Character.Movement.Physics.GetJumpGround(Character, Character.Position, out Vector3 Ground)
                && Math.Abs(Character.Position.Z - Ground.Z) <= 1f;
        }
    }

    // A Fly action toward a point in the frame of the chunk the flyer stood in when it chose it; the flyer may cross into another chunk on the way.
    internal sealed class EncounterFlyStep : AutomatedAction
    {
        private readonly MapInfo Frame;
        private readonly Vector3 Destination;
        private readonly EncounterFlight Flight;

        internal EncounterFlyStep(PlayerCharacter Character, MapInfo Frame, Vector3 Destination, EncounterFlight Flight)
            : base("Fly", Character)
        {
            this.Frame = Frame;
            this.Destination = Destination;
            this.Flight = Flight;
        }

        public override void OnStarted()
        {
            Vector3 Direction = CombatFrame.PointForCreature(Owner, Destination, Frame) - Owner.Position;
            if (Direction.X != 0f || Direction.Y != 0f)
            {
                Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
            }
            Flight.SetPosition(Owner, true);
        }

        public override bool Update(GameTime Time)
        {
            if (Owner.Combat.Flight != Flight || !Owner.Movement.PhysicsDriven || Owner.Combat.Prone || Owner.Combat.Grabbed)
            {
                Flight.Release(Owner);
                return false;
            }

            Vector3 Goal = CombatFrame.PointForCreature(Owner, Destination, Frame);
            Vector3 Start = Owner.Position;
            float Distance = Vector3.Distance(Start, Goal);
            float MoveDistance = Owner.Movement.BaseMoveSpeed * Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            Vector3 Point = Goal;
            if (Distance > MoveDistance)
            {
                Point = Vector3.Lerp(Start, Goal, MoveDistance / Distance);
            }
            PhysicsManager Physics = Owner.Movement.Physics;
            if (Flight.Rule.PassableThicknessFeet > 0f && Distance > .01f)
            {
                if (!Physics.GetTraversalPointThroughSolids(Owner, Goal, Flight.Rule.PassableThicknessFeet, Math.Min(1f, MoveDistance / Distance), out Point))
                {
                    Flight.SetPosition(Owner, false);
                    return false;
                }
            }
            else if (!Physics.IsTraversalStepClear(Owner, Start, Point))
            {
                Flight.SetPosition(Owner, false);
                return false;
            }
            Physics.MoveTraversalBody(Owner, Point);
            bool Moving = Vector3.DistanceSquared(Point, Goal) > .0001f;
            Flight.SetPosition(Owner, Moving);
            return Moving;
        }

        public override void OnCancel()
        {
            if (Owner.Combat.Flight == Flight && Owner.Movement.PhysicsDriven)
            {
                Flight.SetPosition(Owner, false);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterFlyStep(Owner, Frame, Destination, Flight);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
