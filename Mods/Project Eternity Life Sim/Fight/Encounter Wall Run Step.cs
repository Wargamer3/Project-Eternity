using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class EncounterWallRunStep : AutomatedAction
    {
        private readonly OverworldEncounter Encounter;
        private readonly EncounterWallRun Rules;
        private readonly FollowPath Approach;
        // The chunk whose frame Start and End are in: the runner's when it chose the run. The approach may carry it into another chunk.
        private readonly MapInfo Frame;
        private readonly Vector3 Start;
        private readonly Vector3 End;
        private readonly Vector3 Normal;
        private readonly float Distance;
        private bool Approaching;
        private bool Running;
        private float Traveled;

        internal EncounterWallRunStep(PlayerCharacter Character, OverworldEncounter Encounter, string Name, EncounterWallRun Rules, FollowPath Approach, Vector3 Start, Vector3 End, Vector3 Normal)
            : base(Name, Character)
        {
            this.Encounter = Encounter;
            this.Rules = Rules;
            this.Approach = Approach;
            this.Start = Start;
            this.End = End;
            this.Normal = Normal;
            Frame = CombatFrame.FrameOf(Character);
            Distance = Vector3.Distance(Start, End);
        }

        public override void OnStarted()
        {
            if (Approach != null)
            {
                Approaching = true;
                Approach.OnStarted();
            }
            else
            {
                BeginRun();
            }
        }

        public override bool Update(GameTime Time)
        {
            if (!Owner.Movement.PhysicsDriven)
            {
                OnCancel();
                return false;
            }
            if (Approaching)
            {
                if (Approach.Update(Time))
                {
                    return true;
                }
                Approaching = false;
                if (!Approach.Failed)
                {
                    BeginRun();
                }
                return Running;
            }
            if (!Running)
            {
                return false;
            }

            float Seconds = Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            float RemainingMove = Math.Min(Distance - Traveled, Owner.Movement.BaseMoveSpeed * 1.4f * Seconds);
            PhysicsManager Physics = Owner.Movement.Physics;
            while (RemainingMove > 0f)
            {
                float Segment = Math.Min(RemainingMove, PracticeMath.ToUnits(.5f));
                Traveled += Segment;
                RemainingMove -= Segment;
                Vector3 Point = CombatFrame.PointForCreature(Owner, Vector3.Lerp(Start, End, Traveled / Distance), Frame);
                if (!Physics.HasTraversalWall(Owner, Point, Normal) || !Physics.IsTraversalStepClear(Owner, Owner.Position, Point))
                {
                    Encounter.Fight.Report(new CombatLogLine().AddAction(ActionName).AddText(" was blocked."));
                    OnCancel();
                    return false;
                }
                Physics.MoveTraversalBody(Owner, Point);
                Owner.Combat.Fall.NotePosition(Owner, Point.Z);
            }
            Owner.Movement.WallRun.AdvanceEncounterRun(Seconds);
            if (Traveled < Distance - .001f)
            {
                return true;
            }

            FinishRun();
            if (!Physics.GetJumpGround(Owner, Owner.Position, out Vector3 Ground) || Math.Abs(Ground.Z - Owner.Position.Z) > 1f)
            {
                Encounter.HoldAirEndpoint(Owner, Rules);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Owner).AddText(" ends ").AddAction(ActionName).AddText(" above the ground."));
            }
            else
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }
            return false;
        }

        private void BeginRun()
        {
            Vector3 OwnerStart = CombatFrame.PointForCreature(Owner, Start, Frame);
            if (!GroundController.IsAtGroundDestination(Owner.Position, OwnerStart, 2f) || !Owner.Movement.Physics.HasTraversalWall(Owner, OwnerStart, Normal))
            {
                Encounter.Fight.LastResult = "The wall approach was blocked.";
                return;
            }
            Running = true;
            Owner.Movement.Physics.MoveTraversalBody(Owner, OwnerStart);
            Owner.Movement.CurrentPose = Pose.MidAir;
            Owner.Combat.Fall.BeginTraversal(Owner, Start.Z, null);
            Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(-Normal.X, -Normal.Y));
            Vector3 WallPoint = OwnerStart - Normal * (PhysicsManager.CharacterRadius + PhysicsManager.CharacterMargin + 1f);
            Owner.Movement.WallRun.BeginEncounterRun(Normal, WallPoint, End - Start);
        }

        private void FinishRun()
        {
            if (Running)
            {
                Owner.Combat.Fall.EndTraversal();
                Owner.Movement.WallRun.Reset();
                Running = false;
            }
        }

        public override void OnCancel()
        {
            if (Approaching)
            {
                Approach.OnCancel();
                Approaching = false;
            }
            FinishRun();
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterWallRunStep(Owner, Encounter, ActionName, Rules, Approach, Start, End, Normal);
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
