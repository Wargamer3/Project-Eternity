using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character the player drives on something narrow (NarrowGround), outside of a fight: it keeps to its middle and goes along it, one foot before the other, turns back on it, and
    // steps off it where the player insists.
    public sealed class BeamMoves
    {
        public enum Steps { Waits, Walks, Trots, Turns, Wobbles }

        // How far a step of each clip takes the body, in meters of the one they are authored on, and how fast it goes, in meters per second.
        private const float WalkStep = .34f;
        private const float TrotStep = .65f;
        private const float WalkSpeed = .8f;
        private const float TrotSpeed = 1.65f;
        private const float Acceleration = 5f;
        private const float WobbleSeconds = 1.35f;
        // A step cuts what is left of a wobble from there on.
        private const float WobbleCutSeconds = .8f;
        // How far ahead of the middle of the body its foot lands at the end of a step, with its toes.
        private const float ToesAhead = .3f;
        // It steps over a gap smaller than that.
        private const float GapAhead = .55f;
        // The share of the wish that counts as going along it.
        private const float WishShare = .5f;
        // It gets on it when it goes, or looks, about that way.
        private const float EnterShare = .64f;
        // How long the player steers to its side, or past its end, before the character steps off.
        private const float StepOffSeconds = .4f;
        private const float StepOffDelay = .8f;
        // In units per second.
        private const float HopSpeed = 1.5f * PracticeMath.UnitsPerMeter;
        private const float HopRise = 1.35f * PracticeMath.UnitsPerMeter;
        private const float LostSeconds = .12f;
        // Less than that in the air is a step up or down, not a jump.
        private const float ShortestFall = .2f;
        // One that has been on it for less than that wasn't walking on it: it only crossed something narrow.
        private const float ShortestStay = .5f;
        private const float PullRate = 9f;
        private const float FastestPull = 1.6f * PracticeMath.UnitsPerMeter;
        private const float TurnRate = 9f;
        // The way of its turn, back over its rear foot and beyond, and how far around it is, every twentieth of a second.
        private static readonly ClipWay TurnBack = new ClipWay(WalkStep, .05f, new List<float> { 0f, .036f, .125f, .243f, .362f, .456f, .499f, .5f, .5f, .5f, .5f, .5f, .508f, .566f, .664f, .778f, .887f, .968f, 1f });
        private static readonly ClipWay TurnAround = new ClipWay(0f, .05f, new List<float> { 0f, 0f, 0f, 0f, .004f, .049f, .134f, .249f, .383f, .526f, .667f, .795f, .9f, .972f, 1f, 1f, 1f, 1f, 1f });
        private const float TurnSeconds = .9f;

        private readonly PlayerCharacter Character;
        // Null when it isn't on one.
        private NarrowGround Ground;
        // Along it, the way the character looks.
        private Vector3 Direction;
        private float Speed;
        private float StepSeconds;
        private float SideSeconds;
        private float LostForSeconds;
        private float TakenSeconds;
        private float EnterDelay;
        private float AirSeconds;

        public Steps Step { get; private set; }
        // The foot that is ahead as its step starts.
        public bool LeadsLeft { get; private set; }
        // How far through its step it is, from 0 to 1.
        public float StepShare { get; private set; }

        public BeamMoves(PlayerCharacter Character)
        {
            this.Character = Character;
            LeadsLeft = true;
        }

        public bool IsTaken()
        {
            return Ground != null;
        }

        // Moves the character for the player this frame. False when it isn't on something narrow.
        public bool Follow(GroundMoveWish Wish, float Seconds)
        {
            EnterDelay -= Seconds;
            JumpMotion Jumping = Character.Movement.Jumping;
            if (Jumping.Airborne || Jumping.Phase == JumpPhases.Preparing || Jumping.Phase == JumpPhases.Rising)
            {
                AirSeconds += Seconds;
                Leave();
                return false;
            }

            NarrowGround SeenGround;
            if (IsTaken())
            {
                SeenGround = NarrowGround.Follow(Character, Direction);
            }
            else if (AirSeconds > ShortestFall)
            {
                // It can come down on a post of one.
                SeenGround = NarrowGround.Follow(Character, GetWantedDirection(Wish));
            }
            else
            {
                SeenGround = NarrowGround.Find(Character, GetWantedDirection(Wish));
            }

            if (SeenGround == null)
            {
                AirSeconds = 0f;
                LostForSeconds += Seconds;
                if (IsTaken() && TakenSeconds > ShortestStay && LostForSeconds <= StepOffSeconds && StepsOverDrop(Wish))
                {
                    // It stops at its end, as long as the player doesn't insist.
                    ActionStep.Dash(Character, Direction, 0f, Seconds);
                    Step = Steps.Waits;
                    StepShare = 0f;
                    Speed = 0f;
                    return true;
                }

                if (LostForSeconds > LostSeconds)
                {
                    Leave();
                }

                return false;
            }

            LostForSeconds = 0f;
            if (!IsTaken() && !Enter(SeenGround, Wish))
            {
                return false;
            }

            Ground = SeenGround;
            TakenSeconds += Seconds;
            if (Step != Steps.Turns)
            {
                Direction = Ground.Axis;
            }

            Character.Movement.CurrentPose = Pose.Stand;
            FollowWish(Wish, Seconds);
            if (!IsTaken())
            {
                return false;
            }

            AdvanceStep(Wish, Seconds);
            MoveBody(Seconds);
            return true;
        }

        // Nothing is under the next step that way.
        private bool StepsOverDrop(GroundMoveWish Wish)
        {
            float Meter = GetMeter();
            return Wish.Direction != Vector3.Zero && !NarrowGround.HasFoothold(Character, Wish.Direction * (ToesAhead * Meter)) && !NarrowGround.HasFoothold(Character, Wish.Direction * (GapAhead * Meter));
        }

        public void Leave()
        {
            Ground = null;
            TakenSeconds = 0f;
            Step = Steps.Waits;
            Speed = 0f;
            StepShare = 0f;
            SideSeconds = 0f;
        }

        // How far a step of its clip takes it, in units.
        private float GetStepUnits()
        {
            float Meters = WalkStep;
            if (Step == Steps.Trots)
            {
                Meters = TrotStep;
            }

            return Meters * GetMeter();
        }

        private float GetMeter()
        {
            return ClipWay.BodyUnitsPerMeter * Character.Animation.BodyScale;
        }

        // Something narrow that crosses its way doesn't stop it, unless it could only stand on it with its feet in the air. Neither does something shorter than its step.
        private bool Enter(NarrowGround SeenGround, GroundMoveWish Wish)
        {
            bool HasFallen = AirSeconds > ShortestFall;
            AirSeconds = 0f;
            float Share = Vector3.Dot(SeenGround.Axis, GetWantedDirection(Wish));
            if (EnterDelay > 0f || (Share < EnterShare && !(SeenGround.IsSheer && (HasFallen || Wish.Direction == Vector3.Zero))))
            {
                return false;
            }

            if (Wish.Direction != Vector3.Zero && !HasFallen && !CanStep(SeenGround, SeenGround.Axis, Steps.Walks))
            {
                return false;
            }

            Speed = Character.Animation.GroundSpeed / PracticeMath.UnitsPerMeter;
            SideSeconds = 0f;
            LeadsLeft = true;
            Begin(Steps.Waits);
            if (HasFallen)
            {
                Character.Movement.Jumping.Reset();
                Begin(Steps.Wobbles);
            }

            return true;
        }

        private void FollowWish(GroundMoveWish Wish, float Seconds)
        {
            float Along = Vector3.Dot(Wish.Direction, Direction);
            bool StepsAside = Wish.Direction != Vector3.Zero && Math.Abs(Along) < WishShare;
            bool StepsPastEnd = Along >= WishShare && Step == Steps.Waits && !CanStep(Ground, Direction, GetWantedStep(Wish));
            if (!StepsAside && !StepsPastEnd)
            {
                SideSeconds = 0f;
                return;
            }

            // It lowers itself to hang from it (ClimbMoves), or stays there when it can't. Beside the ridge of a roof, its feet go down the slope.
            if (Wish.Crouches && (Ground.IsSheer || StepsPastEnd))
            {
                Character.Movement.CurrentPose = Pose.Crouch;
                return;
            }

            if (StepsAside && Step == Steps.Waits && TakeCrossing(Wish))
            {
                return;
            }

            SideSeconds += Seconds;
            if (SideSeconds > StepOffSeconds && Step == Steps.Waits)
            {
                StepOff(Wish);
            }
        }

        // Another narrow thing meets this one there, and goes that way.
        private bool TakeCrossing(GroundMoveWish Wish)
        {
            NarrowGround Crossing = NarrowGround.Find(Character, Wish.Direction);
            if (Crossing == null || Vector3.Dot(Crossing.Axis, Wish.Direction) < EnterShare)
            {
                return false;
            }

            Ground = Crossing;
            Direction = Crossing.Axis;
            SideSeconds = 0f;
            return true;
        }

        // With a hop where there is nothing beside it.
        private void StepOff(GroundMoveWish Wish)
        {
            if (Ground.IsSheer)
            {
                Character.Movement.Physics.Hop(Character, new Vector3(Wish.Direction.X * HopSpeed, Wish.Direction.Y * HopSpeed, HopRise));
            }

            EnterDelay = StepOffDelay;
            Leave();
        }

        private void AdvanceStep(GroundMoveWish Wish, float Seconds)
        {
            StepSeconds += Seconds;
            switch (Step)
            {
                case Steps.Waits:
                    StartStep(Wish);
                    break;

                case Steps.Walks:
                case Steps.Trots:
                    // One that something stops goes on in place until its foot is down.
                    StepShare += Math.Max(Character.Animation.GroundSpeed, Speed * PracticeMath.UnitsPerMeter * .5f) * Seconds / GetStepUnits();
                    if (StepShare >= 1f)
                    {
                        float ShareLeft = StepShare - 1f;
                        LeadsLeft = !LeadsLeft;
                        Footfalls.Add(Character, WorldAnchor.Absolute(ChunkOrigin.ModelWorld(Character.Position, ChunkOrigin.Near(CombatFrame.FrameOf(Character)))));
                        Step = Steps.Waits;
                        StartStep(Wish);
                        if (Step == Steps.Walks || Step == Steps.Trots)
                        {
                            StepShare = ShareLeft;
                        }
                    }

                    break;

                case Steps.Turns:
                    StepShare = Math.Min(1f, StepSeconds / TurnSeconds);
                    if (StepShare >= 1f)
                    {
                        Direction = -Direction;
                        Begin(Steps.Waits);
                        StartStep(Wish);
                    }

                    break;

                case Steps.Wobbles:
                    StepShare = Math.Min(1f, StepSeconds / WobbleSeconds);
                    if (StepShare >= 1f || (StepSeconds > WobbleCutSeconds && Wish.Direction != Vector3.Zero))
                    {
                        Begin(Steps.Waits);
                        StartStep(Wish);
                    }

                    break;
            }
        }

        // From where both its feet are down.
        private void StartStep(GroundMoveWish Wish)
        {
            float Along = Vector3.Dot(Wish.Direction, Direction);
            if (Along <= -WishShare)
            {
                Begin(Steps.Turns);
            }
            else if (Along >= WishShare && CanStep(Ground, Direction, GetWantedStep(Wish)))
            {
                Begin(GetWantedStep(Wish));
            }
            else if (Along >= WishShare && CanStep(Ground, Direction, Steps.Walks))
            {
                Begin(Steps.Walks);
            }
            else if (Step != Steps.Waits || StepShare > 0f)
            {
                Begin(Steps.Waits);
            }
        }

        private static Steps GetWantedStep(GroundMoveWish Wish)
        {
            if (Wish.Runs)
            {
                return Steps.Trots;
            }

            return Steps.Walks;
        }

        private void Begin(Steps NewStep)
        {
            Step = NewStep;
            StepSeconds = 0f;
            StepShare = 0f;
        }

        // It goes on far enough for the foot of that step.
        private bool CanStep(NarrowGround SteppedGround, Vector3 StepDirection, Steps WantedStep)
        {
            float Way = WalkStep;
            if (WantedStep == Steps.Trots)
            {
                Way = TrotStep;
            }

            float Meter = GetMeter();
            Vector3 Toes = SteppedGround.Offset + StepDirection * ((Way + ToesAhead) * Meter);
            Vector3 PastGap = SteppedGround.Offset + StepDirection * ((Way + GapAhead) * Meter);
            return NarrowGround.HasFoothold(Character, Toes) || NarrowGround.HasFoothold(Character, PastGap);
        }

        private void MoveBody(float Seconds)
        {
            float WantedSpeed = 0f;
            if (Step == Steps.Walks)
            {
                WantedSpeed = WalkSpeed;
            }
            else if (Step == Steps.Trots)
            {
                WantedSpeed = TrotSpeed;
            }

            Speed += MathHelper.Clamp(WantedSpeed - Speed, -2f * Acceleration * Seconds, Acceleration * Seconds);
            Vector3 Velocity = Direction * (Speed * PracticeMath.UnitsPerMeter);
            float Yaw = MathF.Atan2(Direction.X, Direction.Y);
            if (Step == Steps.Turns)
            {
                Velocity = -Direction * TurnBack.GetSpeed(StepSeconds, Character.Animation.BodyScale);
                float Turn = MathHelper.Pi * TurnAround.GetShare(StepSeconds);
                // On the foot behind, to its side.
                if (LeadsLeft)
                {
                    Turn = -Turn;
                }

                Character.RotationMatrix = Matrix.CreateRotationY(Yaw + Turn);
            }
            else
            {
                ActionStep.Turn(Character, Yaw, TurnRate, Seconds);
            }

            Velocity += GetPull(Ground.Offset);
            float Pace = Velocity.Length();
            if (Pace < .01f)
            {
                ActionStep.Dash(Character, Direction, 0f, Seconds);
                return;
            }

            ActionStep.Dash(Character, Velocity / Pace, Pace / PracticeMath.UnitsPerMeter, Seconds);
            Noise.Stamp(Character, Pace);
        }

        // To its middle.
        private static Vector3 GetPull(Vector3 Offset)
        {
            float Way = Offset.Length();
            if (Way < .02f)
            {
                return Vector3.Zero;
            }

            return Offset / Way * Math.Min(FastestPull, Way * PullRate);
        }

        private Vector3 GetWantedDirection(GroundMoveWish Wish)
        {
            if (Wish.Direction != Vector3.Zero)
            {
                return Wish.Direction;
            }

            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            return new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f);
        }
    }
}
