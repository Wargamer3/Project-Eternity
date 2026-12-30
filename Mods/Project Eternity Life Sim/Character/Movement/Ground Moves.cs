using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moves a player gives its character with a key, outside of a fight: it rolls, slides, lies down, rolls aside on its belly and gets up. One asked for a little too early
    // starts as soon as the body can, and each can cut the end of the one before.
    public sealed class GroundMoves
    {
        private enum Moves { None, Roll, Slide, SlideRise, BellyRoll }
        private enum Requests { None, Roll, Slide, Jump, LieDown, Rest, Cover }

        // How long a key pressed too early still counts.
        private const float RequestSeconds = .2f;
        // A roll or a slide to a wall ends behind it.
        private const float CoverRequestSeconds = .7f;
        // A character the player hasn't driven for this long goes on without it.
        private const float UnattendedLimitSeconds = .1f;
        private const float UngroundedLimitSeconds = .12f;
        // One that has something to do doesn't wait any longer than this for its body to be on its feet.
        private const float LongestRiseSeconds = 2.5f;
        private const float TurnRate = 14f;

        // A slide starts from this share of the speed of a run, a little faster than it, and slows down on the ground. In meters per second, and per second each second.
        private const float SlideStartShare = .8f;
        private const float SlowestSlideStart = 2.5f;
        private const float SlideBoost = 1.35f;
        private const float SlideBraking = 1.9f;
        private const float SlowestSlide = .9f;
        private const float SlideTurnRate = 1.1f;
        // A key only tapped still slides for this long, and another move can cut the slide from there.
        private const float ShortestSlideSeconds = .3f;
        // A body that covers less than this share of the ground it should is against something.
        private const float BlockedShare = .3f;
        private const float BlockedAfterSeconds = .15f;

        private readonly PlayerCharacter Character;
        public readonly CoverMoves Cover;
        public readonly ClimbMoves Climb;
        public readonly BeamMoves Beam;
        public readonly RestMoves Rest;
        public readonly GroundTilt Tilt;
        private Moves Move;
        private Vector3 MoveDirection;
        private float MoveSeconds;
        // In meters per second: what a roll keeps of the run it starts from, and how fast the slide still goes.
        private float KeptSpeed;
        private Requests Request;
        private float RequestRemainingSeconds;
        private bool IsLying;
        private bool WasCrouching;
        private float UnattendedSeconds;
        private float UngroundedSeconds;
        private float RiseSeconds;
        private LifeSimModel PreparedBody;
        private string PreparedHandsName;

        public GroundMoves(PlayerCharacter Character)
        {
            this.Character = Character;
            Cover = new CoverMoves(Character);
            Climb = new ClimbMoves(Character);
            Beam = new BeamMoves(Character);
            Rest = new RestMoves(Character);
            Tilt = new GroundTilt(Character);
        }

        // The body rolls or slides.
        public bool IsMoving()
        {
            return Move != Moves.None;
        }

        // The body is in one of these moves, on the ground, in cover or on a wall.
        public bool IsBusy()
        {
            return IsMoving() || IsLying || Cover.IsTaken() || Climb.IsOnWall() || Character.Animation.Crawl.IsGettingUp() || IsDown();
        }

        // It gets up from its rest, for what it does next.
        public bool IsGettingUp()
        {
            return RiseSeconds > 0f && RiseSeconds < LongestRiseSeconds;
        }

        // It rests on the ground, or it isn't on its feet yet.
        private bool IsDown()
        {
            return Rest.IsResting() || Character.Animation.Rest.IsDown();
        }

        private void StopResting()
        {
            if (Rest.IsResting())
            {
                Rest.GetUp();
                Character.Animation.Rest.GiveUpSitting();
            }
        }

        // A blow gets it up. False when it wasn't resting.
        public bool WakeUp()
        {
            if (!Rest.IsResting())
            {
                return false;
            }

            StopResting();
            CrouchOrStand(false);
            return true;
        }

        // Over an edge ahead that is too high to vault and too low to hang from. False when there is none.
        public bool Mount()
        {
            return IsFree() && Climb.Mount(GetDirection(ThirdPersonRig.YawOf(Character.RotationMatrix)));
        }

        public void AskToJump()
        {
            Ask(Requests.Jump);
        }

        // Moves the character for the player this frame. False when its legs carry it as usual (CharacterMovement.Move).
        public bool Follow(GroundMoveWish Wish, float Seconds)
        {
            UnattendedSeconds = 0f;
            if (FollowClimb(Wish, Seconds))
            {
                return true;
            }

            if (Wish.OnlyCrouches || !CanUseLegs())
            {
                End();
                LeaveCover();
                Beam.Leave();
                IsLying = false;
                StopResting();
                WasCrouching = Wish.Crouches;
                CrouchOrStand(Wish.Crouches);
                return false;
            }

            PrepareClips();
            // What is left of the cover it took in a fight.
            TakenCover.End(Character);
            NoteRequests(Wish);
            FollowGround(Seconds);
            AdvanceMove(Wish, Seconds);
            if (!IsBusy() && Beam.Follow(Wish, Seconds))
            {
                if (Request == Requests.Jump)
                {
                    StartJump();
                }

                return true;
            }

            if (CanStart())
            {
                StartRequest(Wish);
            }

            if (Cover.IsTaken())
            {
                Cover.Advance(Wish, Seconds);
                if (Cover.IsTaken())
                {
                    return true;
                }

                LeaveCover();
            }

            FollowPose(Wish);
            return DriveBody(Wish, Seconds);
        }

        // Each frame, whether the player drives the character or not.
        public void Update(float Seconds)
        {
            RequestRemainingSeconds -= Seconds;
            if (RequestRemainingSeconds <= 0f)
            {
                Request = Requests.None;
            }

            Tilt.Advance(Rest.IsResting() || Character.Movement.CurrentPose == Pose.Crawl, Seconds);
            FollowRise(Seconds);
            UnattendedSeconds += Seconds;
            if (UnattendedSeconds < UnattendedLimitSeconds)
            {
                return;
            }

            End();
            Beam.Leave();
            // It lies there until it has something to do.
            if (IsLying && Character.Orders.ListCurrentAIObjectiveStep.Count > 0)
            {
                IsLying = false;
                CrouchOrStand(false);
            }

            if (Character.Orders.ListCurrentAIObjectiveStep.Count > 0)
            {
                WakeUp();
                if (Character.Animation.Rest.IsOnFeet())
                {
                    Character.Animation.Rest.EndRise();
                }
            }

            if (Cover.IsTaken() && Character.Orders.ListCurrentAIObjectiveStep.Count > 0)
            {
                LeaveCover();
                CrouchOrStand(false);
            }

            if (Climb.IsOnWall() && (Character.Orders.ListCurrentAIObjectiveStep.Count > 0 || !IsFree()))
            {
                Climb.Leave();
            }

            Climb.DrawWeapon();
        }

        private void FollowRise(float Seconds)
        {
            if (!Rest.IsResting() && Character.Animation.Rest.IsDown())
            {
                RiseSeconds += Seconds;
            }
            else
            {
                RiseSeconds = 0f;
            }
        }

        // A fight in turns starts, before it enters it: a creature behind a wall has taken cover there.
        public void KeepCover()
        {
            if (Cover.IsBesideWall())
            {
                TakenCover.Take(Character);
            }
        }

        // A fight starts: a creature on its belly is prone in it.
        public void EnterFight()
        {
            End();
            LeaveCover();
            Beam.Leave();
            Climb.Leave();
            Climb.DrawWeapon();
            IsLying = false;
            if (Rest.IsResting())
            {
                StopResting();
                Character.Movement.CurrentPose = Pose.Stand;
            }

            if (Character.Movement.CurrentPose != Pose.Crawl)
            {
                return;
            }

            Character.Movement.CurrentPose = Pose.Stand;
            Character.Combat.Prone = true;
            if (Character.Animation.BodyModel != null)
            {
                Character.Animation.Crawl.Leave();
                Character.Animation.ProneBody.LieOnBelly();
            }
        }

        // The walls the player makes its character climb. True while they carry it.
        private bool FollowClimb(GroundMoveWish Wish, float Seconds)
        {
            if (Wish.OnlyCrouches || !IsFree())
            {
                Climb.Leave();
                return false;
            }

            if (Climb.IsOnWall())
            {
                bool Jumps = Request == Requests.Jump;
                bool LetsGo = Wish.Crouches && !WasCrouching;
                Request = Requests.None;
                WasCrouching = Wish.Crouches;
                Climb.Advance(Wish, Jumps, LetsGo, Seconds);
                return Climb.IsOnWall();
            }

            if (IsDown())
            {
                return false;
            }

            Character.Animation.Climb.PrepareClips();
            Climb.LookForWall(Wish, Seconds);
            if (!Climb.IsOnWall())
            {
                return false;
            }

            End();
            LeaveCover();
            Beam.Leave();
            IsLying = false;
            Request = Requests.None;
            return true;
        }

        // Nothing else has the body.
        private bool IsFree()
        {
            CharacterMovement Movement = Character.Movement;
            if (Character.Combat.Incapacitated || Character.Combat.Prone || Character.Combat.CombatEncounter != null || Character.Animation.BodyModel == null)
            {
                return false;
            }

            if (Movement.Seating.Active || Movement.BedRest.Active || Movement.Pickup.Active || Movement.HandingItem || Movement.OnBike || TownLife.Riding(Character))
            {
                return false;
            }

            return !Movement.Swimming.Active && !Movement.Dash.Active && !Movement.Flight.Active;
        }

        private bool CanUseLegs()
        {
            CharacterMovement Movement = Character.Movement;
            bool IsOnWall = Movement.WallRun.Active || (Movement.Parkour != null && Movement.Parkour.IsActive) || Movement.CurrentPose == Pose.Climb;
            return IsFree() && !IsOnWall;
        }

        // Reads the clips in the background as soon as the player drives the character: the first roll doesn't wait for them.
        private void PrepareClips()
        {
            string HandsName = Character.Animation.GetHandsName();
            if (PreparedBody == Character.Animation.BodyModel && PreparedHandsName == HandsName)
            {
                return;
            }

            PreparedBody = Character.Animation.BodyModel;
            PreparedHandsName = HandsName;
            Character.Animation.Roll.PrepareClips();
            Character.Animation.Slide.PrepareClips(HandsName);
            Character.Animation.Crawl.PrepareClips(HandsName);
            Character.Animation.BellyRoll.PrepareClips(HandsName);
            Character.Animation.Cover.PrepareClips(HandsName);
            Character.Animation.Beam.PrepareClips(HandsName);
            Character.Animation.Rest.PrepareClips(HandsName);
        }

        private void NoteRequests(GroundMoveWish Wish)
        {
            bool StartsToCrouch = Wish.Crouches && !WasCrouching;
            WasCrouching = Wish.Crouches;
            bool AsksForMove = Wish.Direction != Vector3.Zero || StartsToCrouch || Wish.Rolls || Wish.LiesDown || Wish.TakesCover;
            if (Rest.IsResting() && AsksForMove)
            {
                // Whatever it does next, it gets up first.
                StopResting();
                return;
            }

            if (Wish.Rests)
            {
                Ask(Requests.Rest);
            }
            else if (Wish.Rolls)
            {
                Ask(Requests.Roll);
            }
            else if (Wish.LiesDown)
            {
                Ask(Requests.LieDown);
            }
            else if (Wish.TakesCover)
            {
                Ask(Requests.Cover);
                RequestRemainingSeconds = CoverRequestSeconds;
            }
            else if (Cover.IsTaken())
            {
                return;
            }
            else if (StartsToCrouch && IsLying)
            {
                GetUp();
            }
            else if (StartsToCrouch || (Wish.Crouches && Character.Movement.Jumping.Airborne && Request == Requests.None))
            {
                // A runner that lands with the key held slides on.
                Ask(Requests.Slide);
            }
        }

        private void Ask(Requests NewRequest)
        {
            Request = NewRequest;
            RequestRemainingSeconds = RequestSeconds;
        }

        // A body that leaves the ground in the middle of a move falls.
        private void FollowGround(float Seconds)
        {
            UngroundedSeconds += Seconds;
            if (Character.Movement.IsGroundedForCombat())
            {
                UngroundedSeconds = 0f;
            }

            if (UngroundedSeconds > UngroundedLimitSeconds && (IsMoving() || IsLying || Rest.IsResting()))
            {
                End();
                IsLying = false;
                StopResting();
                CrouchOrStand(false);
            }
        }

        private void AdvanceMove(GroundMoveWish Wish, float Seconds)
        {
            MoveSeconds += Seconds;
            switch (Move)
            {
                case Moves.Roll:
                    if (Character.Animation.Roll.IsOnFeet())
                    {
                        LeaveMove(Wish);
                    }

                    break;

                case Moves.Slide:
                    AdvanceSlide(Wish, Seconds);
                    break;

                case Moves.SlideRise:
                    if (!Character.Animation.Slide.IsGettingUp() || (Wish.Direction != Vector3.Zero && Character.Animation.Slide.CanStep()))
                    {
                        LeaveMove(Wish);
                    }

                    break;

                case Moves.BellyRoll:
                    if (!Character.Animation.BellyRoll.IsRolling())
                    {
                        Move = Moves.None;
                    }

                    break;
            }

            if (Character.Animation.Crawl.IsOnFeet() && (StaysLow(Wish) || Wish.Direction != Vector3.Zero))
            {
                if (StaysLow(Wish))
                {
                    Character.Movement.Sneak.StartCrouched();
                }

                Character.Animation.Crawl.EndRise();
            }

            if (Character.Animation.Rest.IsOnFeet() && (StaysLow(Wish) || Wish.Direction != Vector3.Zero))
            {
                if (StaysLow(Wish))
                {
                    Character.Movement.Sneak.StartCrouched();
                }

                Character.Animation.Rest.EndRise();
            }
        }

        private void AdvanceSlide(GroundMoveWish Wish, float Seconds)
        {
            KeptSpeed -= SlideBraking * Seconds;
            if (Wish.Direction != Vector3.Zero)
            {
                float Yaw = MathF.Atan2(MoveDirection.X, MoveDirection.Y);
                float Turn = MathHelper.WrapAngle(MathF.Atan2(Wish.Direction.X, Wish.Direction.Y) - Yaw);
                Yaw += MathHelper.Clamp(Turn, -SlideTurnRate * Seconds, SlideTurnRate * Seconds);
                MoveDirection = GetDirection(Yaw);
            }

            bool IsBlocked = MoveSeconds > BlockedAfterSeconds && Character.Animation.GroundSpeed < KeptSpeed * PracticeMath.UnitsPerMeter * BlockedShare;
            bool IsLetGo = !Wish.Crouches && MoveSeconds >= ShortestSlideSeconds;
            if (KeptSpeed > SlowestSlide && !IsBlocked && !IsLetGo)
            {
                return;
            }

            Character.Movement.IsSliding = false;
            Move = Moves.SlideRise;
            if (StaysLow(Wish))
            {
                Move = Moves.None;
            }
        }

        // Its feet already carry it: it goes on crouched, or gets up into its next steps.
        private void LeaveMove(GroundMoveWish Wish)
        {
            if (StaysLow(Wish))
            {
                Character.Movement.Sneak.StartCrouched();
            }

            End();
        }

        private void End()
        {
            if (Move == Moves.Roll)
            {
                Character.Animation.Roll.End();
            }
            else if (Move == Moves.Slide || Move == Moves.SlideRise)
            {
                Character.Movement.IsSliding = false;
                Character.Animation.Slide.End();
            }

            Move = Moves.None;
        }

        // The key is held, or the ceiling is too low to stand.
        private bool StaysLow(GroundMoveWish Wish)
        {
            return Wish.Crouches || !HasRoomFor(Pose.Stand);
        }

        private bool HasRoomFor(Pose WantedPose)
        {
            return Character.Movement.Physics == null || Character.Movement.Physics.HasRoomFor(Character, WantedPose);
        }

        private bool CanStart()
        {
            if (Character.Animation.Crawl.IsGoingDown() || Character.Animation.Crawl.IsGettingUp() || Character.Animation.Rest.IsPassing())
            {
                return false;
            }

            switch (Move)
            {
                case Moves.Roll:
                    return Character.Animation.Roll.CanChain();

                case Moves.Slide:
                    return MoveSeconds >= ShortestSlideSeconds;

                case Moves.BellyRoll:
                    return false;

                default:
                    return true;
            }
        }

        // One that can't start yet waits for its turn until its key was pressed too long ago.
        private void StartRequest(GroundMoveWish Wish)
        {
            switch (Request)
            {
                case Requests.Roll:
                    if (IsLying)
                    {
                        RollAside(Wish);
                    }
                    else
                    {
                        StartRoll(Wish);
                    }

                    break;

                case Requests.Slide:
                    StartSlide(Wish);
                    break;

                case Requests.Jump:
                    if (IsLying)
                    {
                        GetUp();
                    }
                    else if (Rest.IsResting())
                    {
                        Request = Requests.None;
                        StopResting();
                    }
                    else
                    {
                        StartJump();
                    }

                    break;

                case Requests.LieDown:
                    if (IsLying)
                    {
                        GetUp();
                    }
                    else
                    {
                        LieDown();
                    }

                    break;

                case Requests.Rest:
                    ChangeRest();
                    break;

                case Requests.Cover:
                    TakeCover(Wish);
                    break;
            }
        }

        private void ChangeRest()
        {
            if (!IsLying && UngroundedSeconds == 0f && !Character.Movement.WasInWater && Rest.Change())
            {
                Request = Requests.None;
                End();
                LeaveCover();
            }
        }

        // The key takes the cover, and leaves it.
        private void TakeCover(GroundMoveWish Wish)
        {
            if (Cover.IsTaken())
            {
                Request = Requests.None;
                LeaveCover();
                return;
            }

            if (!IsLying && UngroundedSeconds == 0f && Cover.Take(GetWantedDirection(Wish)))
            {
                Request = Requests.None;
                End();
            }
        }

        private void LeaveCover()
        {
            if (Cover.IsTaken())
            {
                Character.Animation.Cover.End();
                Cover.Leave();
            }
        }

        private void StartRoll(GroundMoveWish Wish)
        {
            if (UngroundedSeconds > 0f || !Character.Animation.Roll.CanBegin())
            {
                return;
            }

            float RunSpeed = GetSpeed();
            StartMove(Moves.Roll, GetWantedDirection(Wish));
            KeptSpeed = RunSpeed;
            Character.Animation.Roll.Begin();
        }

        private void StartSlide(GroundMoveWish Wish)
        {
            CharacterMovement Movement = Character.Movement;
            float SlowestRun = Movement.BaseMoveSpeed * GroundLocomotion.RunStrength * Movement.GroundMovementMultiplier * SlideStartShare / PracticeMath.UnitsPerMeter;
            float RunSpeed = GetSpeed();
            if (UngroundedSeconds > 0f || Wish.Direction == Vector3.Zero || RunSpeed < SlowestRun || !Movement.Body.CanSlide || !Character.Animation.Slide.CanBegin())
            {
                return;
            }

            StartMove(Moves.Slide, Wish.Direction);
            KeptSpeed = Math.Max(SlowestSlideStart, RunSpeed * SlideBoost);
            Movement.IsSliding = true;
        }

        private void StartJump()
        {
            if (Cover.IsTaken())
            {
                JumpFromCover();
                return;
            }

            bool WasMoving = IsMoving();
            // Under a low ceiling, or to a body that can't jump, the key does nothing.
            if (!HasRoomFor(Pose.Stand) || (WasMoving && !Character.Movement.Body.CanJump))
            {
                return;
            }

            if (WasMoving)
            {
                End();
                Character.Movement.CurrentPose = Pose.Stand;
            }

            if (Character.Movement.StartParkour() || Climb.Mount(GetDirection(ThirdPersonRig.YawOf(Character.RotationMatrix))) || Character.Movement.Jump() || WasMoving)
            {
                Request = Requests.None;
            }
        }

        // Over the wall it hides behind when it is low enough, or up on it.
        private void JumpFromCover()
        {
            Vector3 WallDirection = -Cover.GetWall().Normal;
            LeaveCover();
            Request = Requests.None;
            CrouchOrStand(false);
            PhysicsManager Physics = Character.Movement.Physics;
            Character.Animation.Cover.Release();
            if (Physics != null && Physics.TryParkour(Character, WallDirection))
            {
                return;
            }

            Character.Movement.Jump();
        }

        private void LieDown()
        {
            if (UngroundedSeconds > 0f || !Character.Movement.Body.CanCrawl || !Character.Animation.Crawl.CanLieDown(Character.Animation.GetHandsName()))
            {
                return;
            }

            End();
            LeaveCover();
            Request = Requests.None;
            IsLying = true;
        }

        private void GetUp()
        {
            Request = Requests.None;
            if (!Character.Animation.Crawl.IsGoingDown() && HasRoomFor(Pose.Crouch))
            {
                IsLying = false;
            }
        }

        private void RollAside(GroundMoveWish Wish)
        {
            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            bool GoesLeft = false;
            if (Wish.Direction != Vector3.Zero)
            {
                GoesLeft = MathHelper.WrapAngle(MathF.Atan2(Wish.Direction.X, Wish.Direction.Y) - Yaw) > 0f;
            }

            string HandsName = Character.Animation.GetHandsName();
            if (!Character.Animation.BellyRoll.CanBegin(HandsName, GoesLeft))
            {
                return;
            }

            float Side = -MathHelper.PiOver2;
            if (GoesLeft)
            {
                Side = MathHelper.PiOver2;
            }

            StartMove(Moves.BellyRoll, GetDirection(Yaw + Side));
            Character.Animation.BellyRoll.Begin(HandsName, GoesLeft);
        }

        private void StartMove(Moves NewMove, Vector3 Direction)
        {
            End();
            LeaveCover();
            Move = NewMove;
            MoveDirection = Direction;
            MoveSeconds = 0f;
            Request = Requests.None;
        }

        private void FollowPose(GroundMoveWish Wish)
        {
            if (Rest.IsResting())
            {
                Character.Movement.CurrentPose = Rest.GetPose();
            }
            else if (IsLying)
            {
                Character.Movement.CurrentPose = Pose.Crawl;
            }
            else if (Move == Moves.Roll || Move == Moves.Slide)
            {
                Character.Movement.CurrentPose = Pose.Crouch;
            }
            else if (!Character.Movement.Jumping.Airborne)
            {
                CrouchOrStand(Wish.Crouches);
            }
        }

        private void CrouchOrStand(bool Crouches)
        {
            Pose CurrentPose = Character.Movement.CurrentPose;
            if (Crouches)
            {
                Character.Movement.CurrentPose = Pose.Crouch;
            }
            else if (CurrentPose == Pose.Crouch || CurrentPose == Pose.Crawl)
            {
                Character.Movement.CurrentPose = Pose.Crouch;
                if (HasRoomFor(Pose.Stand))
                {
                    Character.Movement.CurrentPose = Pose.Stand;
                }
            }
        }

        private bool DriveBody(GroundMoveWish Wish, float Seconds)
        {
            switch (Move)
            {
                case Moves.Roll:
                    float RollSpeed = Character.Animation.Roll.GetSpeed() / PracticeMath.UnitsPerMeter;
                    if (Vector3.Dot(Wish.Direction, MoveDirection) > 0f)
                    {
                        RollSpeed = Math.Max(RollSpeed, KeptSpeed);
                    }

                    CarryBody(RollSpeed, Seconds);
                    TurnBody(Seconds);
                    return true;

                case Moves.Slide:
                    CarryBody(KeptSpeed, Seconds);
                    TurnBody(Seconds);
                    return true;

                case Moves.SlideRise:
                    CarryBody(Character.Animation.Slide.GetSpeed() / PracticeMath.UnitsPerMeter, Seconds);
                    TurnBody(Seconds);
                    return true;

                case Moves.BellyRoll:
                    CarryBody(Character.Animation.BellyRoll.GetSpeed() / PracticeMath.UnitsPerMeter, Seconds);
                    return true;

                default:
                    // It stays where it is while it gets down or up.
                    return Character.Animation.Crawl.IsGoingDown() || Character.Animation.Crawl.IsGettingUp() || IsDown();
            }
        }

        private void CarryBody(float SpeedMeters, float Seconds)
        {
            ActionStep.Dash(Character, MoveDirection, SpeedMeters, Seconds);
            Noise.Stamp(Character, SpeedMeters * PracticeMath.UnitsPerMeter);
        }

        private void TurnBody(float Seconds)
        {
            ActionStep.Turn(Character, MathF.Atan2(MoveDirection.X, MoveDirection.Y), TurnRate, Seconds);
        }

        // In meters per second.
        private float GetSpeed()
        {
            PhysicsManager Physics = Character.Movement.Physics;
            if (Physics != null && Physics.Drives(Character))
            {
                return Physics.HorizontalSpeed(Character) / PracticeMath.UnitsPerMeter;
            }

            return Character.Animation.GroundSpeed / PracticeMath.UnitsPerMeter;
        }

        private Vector3 GetWantedDirection(GroundMoveWish Wish)
        {
            if (Wish.Direction != Vector3.Zero)
            {
                return Wish.Direction;
            }

            return GetDirection(ThirdPersonRig.YawOf(Character.RotationMatrix));
        }

        private static Vector3 GetDirection(float Yaw)
        {
            return new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f);
        }
    }
}
