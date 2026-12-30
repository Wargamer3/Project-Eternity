using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Stride over temporary supports, such as water or a flimsy floor. Its points are in the frame of the chunk the mover stood in when it planned the route;
    // the mover may cross into another chunk on the way.
    public sealed class EncounterSurfaceStride : AutomatedAction
    {
        private readonly MapInfo Frame;
        private readonly List<Vector3> ListPoint;
        private int PointIndex;
        private Vector3 Position;
        private bool Moving;

        private EncounterSurfaceStride(PlayerCharacter Character, MapInfo Frame, List<Vector3> ListPoint)
            : base("Stride", Character)
        {
            this.Frame = Frame;
            this.ListPoint = ListPoint;
        }

        // The Destination is in the frame of the mover's chunk, Frame.
        internal static EncounterSurfaceStride GetRoute(PlayerCharacter Character, MapInfo Frame, Vector3 Destination, float MaximumDistance, StrideBudget Budget)
        {
            Vector3 Start = Character.Position;
            float Length = new Vector2(Destination.X - Start.X, Destination.Y - Start.Y).Length();
            if (Length <= 1f || Length > MaximumDistance)
            {
                return null;
            }
            int Segments = Convert.ToInt32(MathF.Ceiling(Length / PracticeMath.ToUnits(.5f)));
            List<Vector3> ListPoint = new List<Vector3>();
            Vector3 Previous = Start;
            bool UsesTemporarySupport = false;
            // How far it runs over the ground, which gives it the momentum to cross water.
            float GroundDistance = 0f;
            for (int S = 1; S <= Segments; S++)
            {
                Vector3 Point = Vector3.Lerp(Start, Destination, S / (float)Segments);
                Point.Z = Previous.Z;
                if (!TraversalSurfaces.GetGround(Character, CombatFrame.ChunksToward(Character, Point), Point, out Vector3 Ground, out bool Temporary, out BuildingItem FlimsyFloor))
                {
                    // It walks on thin air to the other side, where the ground is.
                    if (!Character.Combat.StridesOverAir || S == Segments)
                    {
                        return null;
                    }

                    Ground = Point;
                    Temporary = true;
                }

                // The momentum of a run carries it over water alone.
                if (FlimsyFloor != null && !Character.Combat.TemporaryStrideSupport)
                {
                    return null;
                }

                float SegmentDistance = Vector3.Distance(Previous, Ground);
                if (!Temporary)
                {
                    GroundDistance += SegmentDistance;
                }
                else if (Character.Combat.CrossesWaterSlowly && !Character.Combat.TemporaryStrideSupport && Budget.Advance(Previous, Ground, true) < SegmentDistance - .001f)
                {
                    return null;
                }

                if (Budget.Advance(Previous, Ground, true) < SegmentDistance - .001f || !Character.Movement.Physics.IsTraversalStepClear(Character, Previous, Ground))
                {
                    return null;
                }
                ListPoint.Add(Ground);
                Previous = Ground;
                UsesTemporarySupport |= Temporary;
            }
            if (UsesTemporarySupport && (Character.Combat.TemporaryStrideSupport || Character.Combat.HasWaterMomentum(GroundDistance)))
            {
                return new EncounterSurfaceStride(Character, Frame, ListPoint);
            }
            return null;
        }

        public override void OnStarted()
        {
            Position = CombatFrame.PositionIn(Owner, Frame);
            Moving = true;
            Vector3 Direction = ListPoint[ListPoint.Count - 1] - Position;
            Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
        }

        internal bool HoldForPhysics(PhysicsManager Physics)
        {
            if (!Moving)
            {
                return false;
            }
            Physics.MoveTraversalBody(Owner, CombatFrame.PointForCreature(Owner, Position, Frame));
            return true;
        }

        public override bool Update(GameTime Time)
        {
            if (!Moving || !Owner.Movement.PhysicsDriven)
            {
                OnCancel();
                return false;
            }
            float Remaining = Owner.Movement.BaseMoveSpeed * Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            PhysicsManager Physics = Owner.Movement.Physics;
            while (PointIndex < ListPoint.Count && Remaining > 0f)
            {
                Vector3 Goal = ListPoint[PointIndex];
                Vector3 OwnerGoal = CombatFrame.PointForCreature(Owner, Goal, Frame);
                bool HasGround = TraversalSurfaces.GetGround(Owner, CombatFrame.ChunksToward(Owner, OwnerGoal), OwnerGoal, out Vector3 Ground, out _, out _) && Math.Abs(Goal.Z - Ground.Z) <= 1f;
                if (!HasGround && !Owner.Combat.StridesOverAir)
                {
                    OnCancel();
                    return false;
                }
                float Length = Vector3.Distance(Position, Goal);
                if (Length > Remaining)
                {
                    Goal = Vector3.Lerp(Position, Goal, Remaining / Length);
                }
                else
                {
                    PointIndex++;
                }
                if (!Physics.IsTraversalStepClear(Owner, Owner.Position, CombatFrame.PointForCreature(Owner, Goal, Frame)))
                {
                    OnCancel();
                    return false;
                }
                Position = Goal;
                Physics.MoveTraversalBody(Owner, CombatFrame.PointForCreature(Owner, Position, Frame));
                Owner.Combat.Fall.Reset(Owner, Position.Z);
                Remaining -= Length;
            }
            if (PointIndex < ListPoint.Count)
            {
                return true;
            }
            EndMovement();
            return false;
        }

        public override void OnCancel()
        {
            EndMovement();
        }

        private void EndMovement()
        {
            if (!Moving)
            {
                return;
            }
            Moving = false;
            if (!Owner.Movement.PhysicsDriven)
            {
                return;
            }
            MapInfo Here = CombatFrame.FrameOf(Owner);
            TraversalSurfaces.GetGround(Owner, new MapInfo[] { Here }, Owner.Position, out Vector3 Ground, out bool Temporary, out BuildingItem FlimsyFloor);
            if (!Temporary || Math.Abs(Owner.Position.Z - Ground.Z) > 1f || (FlimsyFloor == null && Owner.Combat.StandsOnWater))
            {
                return;
            }
            Owner.Movement.CurrentPose = Pose.MidAir;
            if (FlimsyFloor != null)
            {
                BoxPlace.Drop(Here, FlimsyFloor);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterSurfaceStride(Owner, Frame, ListPoint);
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
