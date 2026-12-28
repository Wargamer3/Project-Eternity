using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character the player makes climb, outside of a fight: it catches the edge of a wall it jumps to, moves along it and around its corners, goes up and down from an edge to the next one,
    // climbs over the last one, or lets go.
    public sealed class ClimbMoves
    {
        // The share of the wish that counts as going up, down or along the wall.
        private const float WishShare = .55f;
        private const float ViewRise = .45f * PracticeMath.UnitsPerMeter;
        private const float SameWishShare = .8f;
        // A body that falls faster than this can't catch anything, in units per second.
        private const float FastestCatch = 8f * PracticeMath.UnitsPerMeter;
        // One that rises faster than this may still get over an edge on its own.
        private const float SlowestRise = 1f * PracticeMath.UnitsPerMeter;
        // One that let go doesn't catch the wall again at once.
        private const float CatchDelaySeconds = .45f;
        // The body leaves its last motion that early when the player already goes on.
        private const float StandEarlySeconds = .22f;
        // A weapon gets on the back this much faster than before a climb from the ground.
        private const float StowPace = 3f;
        private const float WallCheckSeconds = .5f;
        private const float LongestJumpRise = CharacterMotion.JumpVelocity * CharacterMotion.JumpVelocity / (2f * CharacterMotion.Gravity);

        private readonly PlayerCharacter Character;
        private readonly ClimbPlanner Planner;
        // What it holds while it waits. Null when it isn't on a wall, or while it moves.
        private ClimbHold Hold;
        // Null when it doesn't move on the wall.
        private ClimbStep Step;
        private float StepSeconds;
        private float WaitedSeconds;
        private float CatchDelay;
        private float WallCheckDelay;
        private bool HasStowedWeapon;
        // Where the player steered as the body turned to another wall, and which side of the wall that is then, or 0 when it waits there: it goes on so as long as the player does.
        private Vector3 TurnDirection;
        private float TurnSide;
        // The map its places are on.
        private MapInfo Frame;

        public ClimbMoves(PlayerCharacter Character)
        {
            this.Character = Character;
            Planner = new ClimbPlanner(Character);
        }

        public bool IsOnWall()
        {
            return Hold != null || Step != null;
        }

        // Null while it waits.
        public ClimbStep GetStep()
        {
            return Step;
        }

        // Null while it moves.
        public ClimbHold GetHold()
        {
            return Hold;
        }

        // How far through its motion it is, or how long it has waited.
        public float GetClipSeconds()
        {
            if (Step != null)
            {
                return StepSeconds;
            }

            return WaitedSeconds;
        }

        // How much of the world a meter of its clips is.
        public float GetMeter()
        {
            return Planner.GetMeter();
        }

        // Where its feet are drawn, on the map.
        public Vector3 GetDrawnPlace()
        {
            if (Step != null)
            {
                return Step.GetPlace(StepSeconds);
            }

            return Hold.Place;
        }

        // From where it is to where the camera looks, on the map and up: it sees what the hands can reach.
        public Vector3 GetViewShift()
        {
            if (!IsOnWall())
            {
                return Vector3.Zero;
            }

            return new Vector3(0f, 0f, ViewRise);
        }

        public float GetYaw()
        {
            if (Step != null)
            {
                return Step.GetYaw(StepSeconds);
            }

            return Hold.GetYaw();
        }

        // Each frame the player drives a character that isn't on a wall: it catches the edge it jumps to, or lowers itself from the one it crouches to.
        public void LookForWall(GroundMoveWish Wish, float Seconds)
        {
            CatchDelay -= Seconds;
            WallCheckDelay -= Seconds;
            if (!CanStart())
            {
                return;
            }

            if (WallCheckDelay <= 0f)
            {
                WallCheckDelay = WallCheckSeconds;
                Planner.PrepareWalls();
            }

            if (Character.Movement.IsGroundedForCombat())
            {
                DrawWeapon();
            }

            if (Wish.Direction == Vector3.Zero || CatchDelay > 0f)
            {
                return;
            }

            if (Character.Movement.Jumping.Airborne && Math.Abs(Character.Movement.Jumping.VerticalSpeed) < FastestCatch)
            {
                Catch(Wish.Direction);
            }
            else if (Wish.Crouches && Character.Movement.CurrentPose == Pose.Crouch && !Character.Movement.IsSliding)
            {
                ClimbStep LowerStep = Planner.PlanLowerDown(Wish.Direction, GetDrawnBody());
                if (LowerStep != null)
                {
                    TurnDirection = Wish.Direction;
                    TurnSide = 0f;
                    Begin(LowerStep);
                }
            }
        }

        // The player asks the character on the ground to jump: it gets on the edge ahead that its hands can reach. False when there is none.
        public bool Mount(Vector3 Direction)
        {
            if (!CanStart())
            {
                return false;
            }

            ClimbStep MountStep = Planner.PlanMount(Direction, GetDrawnBody());
            if (MountStep == null)
            {
                return false;
            }

            TurnDirection = Vector3.Zero;
            Begin(MountStep);
            return true;
        }

        private bool CanStart()
        {
            return Character.Movement.PhysicsDriven && Character.Movement.Body.CanLedgeClimb && Character.Animation.Climb.CanClimb();
        }

        // Moves the character on its wall for the player this frame. It may have left it after that.
        public void Advance(GroundMoveWish Wish, bool Jumps, bool LetsGo, float Seconds)
        {
            FollowFrame();
            StowWeapon(Seconds);
            // In the middle of a motion too.
            if (LetsGo && Step != null && Step.Ending == ClimbStep.Endings.Holds)
            {
                Leave();
                return;
            }

            float Pace = Character.Movement.ClimbPace;
            if (Step == null)
            {
                WaitedSeconds += Seconds;
                StartStep(Wish, Jumps, LetsGo);
            }
            else
            {
                StepSeconds += Seconds * Pace;
            }

            if (Step != null && StepSeconds >= GetStepEnd(Wish))
            {
                float SecondsLeft = StepSeconds - Step.Clip.Seconds;
                EndStep();
                if (!IsOnWall())
                {
                    return;
                }

                StartStep(Wish, Jumps, LetsGo);
                if (Step != null)
                {
                    StepSeconds = Math.Max(0f, SecondsLeft);
                }
            }

            MoveBody();
        }

        // The weapon it put on its back to climb is back in its hands.
        public void DrawWeapon()
        {
            if (HasStowedWeapon && !IsOnWall())
            {
                HasStowedWeapon = false;
                Character.Movement.TraversalEquipment.Draw(Character);
            }
        }

        // It falls from where it is.
        public void Leave()
        {
            if (!IsOnWall())
            {
                return;
            }

            Hold = null;
            Step = null;
            CatchDelay = CatchDelaySeconds;
            Character.Movement.CurrentPose = Pose.Stand;
        }

        private void Catch(Vector3 Direction)
        {
            float VerticalSpeed = Character.Movement.Jumping.VerticalSpeed;
            ClimbStep CatchStep = Planner.PlanCatch(Direction, GetDrawnBody());
            // It waits for the highest edge its jump gets it to.
            if (CatchStep != null && VerticalSpeed > 0f && Planner.HasHigherLedge(CatchStep.End, Math.Min(LongestJumpRise, VerticalSpeed * VerticalSpeed / (2f * CharacterMotion.Gravity))))
            {
                return;
            }

            // An edge it gets too high to hang from: it goes on over it, unless its jump alone does.
            if (CatchStep == null && VerticalSpeed < SlowestRise)
            {
                CatchStep = Planner.PlanMount(Direction, GetDrawnBody());
            }

            if (CatchStep == null)
            {
                return;
            }

            TurnDirection = Vector3.Zero;
            Begin(CatchStep);
        }

        private void Begin(ClimbStep NewStep)
        {
            Frame = CombatFrame.FrameOf(Character);
            Character.Movement.Jumping.Reset();
            Character.Movement.WallRun.Reset();
            Character.Movement.WallBrace.Reset();
            Start(NewStep);
            MoveBody();
        }

        private void Start(ClimbStep NewStep)
        {
            Hold = null;
            Step = NewStep;
            StepSeconds = NewStep.StartSeconds;
            Character.Movement.CurrentPose = Pose.Climb;
        }

        private void StartStep(GroundMoveWish Wish, bool Jumps, bool LetsGo)
        {
            Vector3 Normal = Hold.Relief.Normal;
            float Up = -Vector3.Dot(Wish.Direction, Normal);
            float Along = Vector3.Dot(Wish.Direction, Hold.Relief.GetLeft());
            if (Vector3.Dot(Wish.Direction, TurnDirection) > SameWishShare)
            {
                Up = 0f;
                Along = TurnSide;
            }
            else
            {
                TurnDirection = Vector3.Zero;
            }

            ClimbStep NextStep = null;
            if (LetsGo)
            {
                NextStep = Planner.PlanLetGo(Hold);
            }
            else if (Up > WishShare || (Jumps && Wish.Direction == Vector3.Zero))
            {
                NextStep = Planner.PlanUp(Hold);
            }
            else if (Up < -WishShare)
            {
                NextStep = Planner.PlanDown(Hold);
            }
            else if (Math.Abs(Along) > WishShare)
            {
                NextStep = Planner.PlanAlong(Hold, Math.Sign(Along));
                if (NextStep != null && Vector3.Dot(NextStep.End.Relief.Normal, Normal) < SameWishShare)
                {
                    TurnDirection = Wish.Direction;
                    TurnSide = Math.Sign(Along);
                }
            }

            if (NextStep != null)
            {
                Start(NextStep);
            }
        }

        // A body that stands again leaves its last motion as soon as the player goes on.
        private float GetStepEnd(GroundMoveWish Wish)
        {
            if (Step.Ending == ClimbStep.Endings.Stands && Wish.Direction != Vector3.Zero)
            {
                return Step.Clip.Seconds - StandEarlySeconds;
            }

            return Step.Clip.Seconds;
        }

        private void EndStep()
        {
            ClimbStep EndedStep = Step;
            Step = null;
            WaitedSeconds = 0f;
            Hold = EndedStep.End;
            if (Hold != null)
            {
                return;
            }

            CatchDelay = CatchDelaySeconds;
            Character.Movement.CurrentPose = Pose.Stand;
            if (EndedStep.Ending == ClimbStep.Endings.Stands)
            {
                Character.Movement.Physics.MoveTraversalBody(Character, EndedStep.GetClearPlace(EndedStep.Clip.Seconds));
            }
        }

        private void MoveBody()
        {
            Vector3 ClearPlace;
            if (Step != null)
            {
                ClearPlace = Step.GetClearPlace(StepSeconds);
            }
            else
            {
                ClearPlace = Planner.GetClearPlace(Hold.Place, Hold.Relief.Normal);
            }

            Character.RotationMatrix = Matrix.CreateRotationY(GetYaw());
            Character.Movement.Physics.MoveTraversalBody(Character, ClearPlace);
        }

        // Its hands are free on the wall. The weapon is back in them once it stands again.
        private void StowWeapon(float Seconds)
        {
            HasStowedWeapon = true;
            Character.Movement.TraversalEquipment.Wear(Character, Seconds * StowPace);
        }

        // The physics changes the map a character is on as it crosses its border.
        private void FollowFrame()
        {
            MapInfo NewFrame = CombatFrame.FrameOf(Character);
            if (NewFrame == Frame)
            {
                return;
            }

            Vector3 Offset = ChunkOrigin.Rebase(Vector3.Zero, Frame, NewFrame);
            Frame = NewFrame;
            List<WallRelief> ListRelief = new List<WallRelief>();
            if (Step != null)
            {
                Step.Rebase(Offset);
                RebaseHold(Step.Start, Offset, ListRelief);
                RebaseHold(Step.End, Offset, ListRelief);
            }

            RebaseHold(Hold, Offset, ListRelief);
            foreach (WallRelief SeenRelief in ListRelief)
            {
                SeenRelief.Rebase(Offset);
            }

            Planner.ForgetWall();
        }

        // Several holds can share a relief.
        private static void RebaseHold(ClimbHold RebasedHold, Vector3 Offset, List<WallRelief> ListRelief)
        {
            if (RebasedHold == null)
            {
                return;
            }

            RebasedHold.Rebase(Offset);
            if (!ListRelief.Contains(RebasedHold.Relief))
            {
                ListRelief.Add(RebasedHold.Relief);
            }
        }

        // Where the feet of the body are drawn now, on the map.
        private Vector3 GetDrawnBody()
        {
            Vector3 Offset = Character.Rendering.GetBodyWorld(Vector3.Zero).Translation - ChunkOrigin.ModelWorld(Character.Position, Vector3.Zero);
            return Character.Position + new Vector3(Offset.X, Offset.Z, Offset.Y);
        }
    }
}
