using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event script's action sequence (CActionSeq, _ASQ_*): three queues played once a tick after the script ran. The move queue places,
    /// moves (over frames) and turns its character, and holds the triggers of the other two in time with the moves; the motion queue gives
    /// the character its motions, a played or stopped one held until the next trigger, a next one going on by itself one frame before its
    /// end; the texture animation queue shows and hides the character's texture animations. Once a tick it stands its character at its place
    /// and turn, the yaw wrapped into one turn, unless all three queues are empty.
    /// </summary>
    public class DungeonActionSequence
    {
        /// <summary>
        /// rotation_mode: no turn, toward a point, along the move, to an angle.
        /// </summary>
        public enum RotationModes { None, Reference, Movement, Angle }

        private const float CompleteAngleTolerance = 0.001f;
        private const float MotionEndMargin = 0.01f;

        public DungeonEventCharacter Character;

        /// <summary>
        /// Whether the sequence plays the player (-1) on a dungeon floor, where no event model stands for them: the script places the player
        /// where it moves (the Gallery of Time's walk in from the in-stair, F_21bb0).
        /// </summary>
        public bool IsPlayerSynced;
        public readonly List<DungeonActionStep> ListMoveStep;
        public readonly List<DungeonEventMotionStep> ListMotionStep;
        public readonly List<DungeonActionStep> ListAnimationStep;

        public Vector3 Position;
        public Vector3 Rotation;
        public RotationModes RotationMode;
        public bool IsRotationComplete;
        public bool IsMotionTriggered;
        public bool IsAnimationTriggered;

        private Vector3 StartPosition;
        private Vector3 QueuedPosition;
        private Vector3 RotationTarget;
        private float RotationSpeed;
        private int MoveFrame;
        private int RotationDelay;
        private int MotionDelay;
        private int AnimationDelay;
        private int AnimationFrame;

        public DungeonActionSequence()
        {
            ListMoveStep = new List<DungeonActionStep>();
            ListMotionStep = new List<DungeonEventMotionStep>();
            ListAnimationStep = new List<DungeonActionStep>();
            Clear();
        }

        /// <summary>
        /// ClearSeq (_ASQ_INIT): no character and nothing queued.
        /// </summary>
        public void Clear()
        {
            Character = null;
            IsPlayerSynced = false;
            ListMoveStep.Clear();
            ListMotionStep.Clear();
            ListAnimationStep.Clear();
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            StartPosition = Vector3.Zero;
            QueuedPosition = Vector3.Zero;
            RotationTarget = Vector3.Zero;
            RotationSpeed = 0f;
            RotationMode = RotationModes.None;
            IsRotationComplete = false;
            MoveFrame = 0;
            RotationDelay = 0;
            IsMotionTriggered = false;
            MotionDelay = 0;
            IsAnimationTriggered = false;
            AnimationDelay = 0;
            AnimationFrame = 0;
        }

        /// <summary>
        /// SyncChara (_ASQ_SYNC_CHARA): the sequence plays this character, from where it stands and as it is turned.
        /// </summary>
        public void SyncCharacter(DungeonEventCharacter NewCharacter)
        {
            Character = NewCharacter;
            IsPlayerSynced = false;
            if (NewCharacter != null)
            {
                SetPosition(NewCharacter.Position);
                SetRotation(NewCharacter.Rotation);
            }
        }

        /// <summary>
        /// SyncChara on the player of a dungeon floor: from where the player stands and as they are turned.
        /// </summary>
        public void SyncPlayer(Vector3 PlayerPosition, float PlayerFacing)
        {
            Character = null;
            IsPlayerSynced = true;
            SetPosition(PlayerPosition);
            SetRotation(new Vector3(0f, PlayerFacing, 0f));
        }

        /// <summary>
        /// SetPos (_ASQ_SET_POS).
        /// </summary>
        public void SetPosition(Vector3 Destination)
        {
            QueuedPosition = Destination;
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.SetPosition, Destination, 0f, 0));
        }

        /// <summary>
        /// SetRot (_ASQ_SET_ROT).
        /// </summary>
        public void SetRotation(Vector3 Angles)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.SetRotation, Angles, 0f, 0));
        }

        /// <summary>
        /// MoveSeq (_ASQ_MOVE): to Destination over Frames frames, a straight line from where the last move ended.
        /// </summary>
        public void Move(Vector3 Destination, int Frames)
        {
            QueuedPosition = Destination;
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.Move, Destination, 0f, Frames));
        }

        /// <summary>
        /// MoveSeq with a speed (_ASQ_MOVE_STEP): to Destination at Speed a frame from where the queue's last place is, the frames rounded up.
        /// </summary>
        public void MoveAtSpeed(Vector3 Destination, float Speed)
        {
            float Duration = Vector3.Distance(Destination, QueuedPosition) / Speed;
            int Frames = (int)Duration;
            if (Duration - Frames > 0f)
            {
                ++Frames;
            }

            Move(Destination, Frames);
        }

        /// <summary>
        /// MoveSeq with only frames: a wait in the move queue, standing where the queue's last place is.
        /// </summary>
        public void Move(int Frames)
        {
            Move(QueuedPosition, Frames);
        }

        /// <summary>
        /// RotAngleSeq (_ASQ_ROT_ANGLE): turns to the yaw by Speed a frame.
        /// </summary>
        public void RotateAngle(float Angle, float Speed)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.RotateAngle, new Vector3(0f, Angle, 0f), Speed, 0));
        }

        /// <summary>
        /// RotRefSeq (_ASQ_ROT_REF): turns to face a point by Speed a frame.
        /// </summary>
        public void RotateReference(Vector3 Reference, float Speed)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.RotateReference, Reference, Speed, 0));
        }

        /// <summary>
        /// RotMoveSeq (_ASQ_ROT_MOVE): turns to face the way the character moves by Speed a frame.
        /// </summary>
        public void RotateMovement(float Speed)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.RotateMovement, Vector3.Zero, Speed, 0));
        }

        /// <summary>
        /// SetDelayRot (_ASQ_DELAY_ROT): once the move queue reaches it, the turn holds still for Delay frames.
        /// </summary>
        public void DelayRotation(int Delay)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.DelayRotation, Vector3.Zero, 0f, Delay));
        }

        /// <summary>
        /// WaitRotSeq (_ASQ_WAIT_ROT): the move queue waits for the turn to end.
        /// </summary>
        public void WaitRotation()
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.WaitRotation, Vector3.Zero, 0f, 0));
        }

        /// <summary>
        /// MotionTrg (_ASQ_MOTION_TRG): once the move queue reaches it, the first trigger starts the motion queue Delay frames on, each later
        /// one drops the motion playing for the next.
        /// </summary>
        public void TriggerMotion(int Delay)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.TriggerMotion, Vector3.Zero, 0f, Delay));
        }

        /// <summary>
        /// AnimeTrg (_ASQ_ANIME_TRG): once the move queue reaches it, the texture animation queue starts Delay frames on.
        /// </summary>
        public void TriggerAnimation(int Delay)
        {
            ListMoveStep.Add(new DungeonActionStep(DungeonActionStep.Operations.TriggerAnimation, Vector3.Zero, 0f, Delay));
        }

        /// <summary>
        /// MotionSeq (_ASQ_MOTION_PLAY, _STOP, _NEXT).
        /// </summary>
        public void QueueMotion(DungeonEventMotionStep Step)
        {
            ListMotionStep.Add(Step);
        }

        /// <summary>
        /// AnimeSeq (_ASQ_ANIME): a texture animation shown or hidden, at once, or for Frames frames and then hidden when DisablesAfter.
        /// </summary>
        public void QueueAnimation(int Animation, bool IsEnabled, int Frames, bool DisablesAfter)
        {
            ListAnimationStep.Add(new DungeonActionStep(Animation, IsEnabled, Frames, Frames > 0 && DisablesAfter));
        }

        /// <summary>
        /// CheckEnd (_ASQ_CHECK): nothing left to move or show, and no motion waiting to go on by itself.
        /// </summary>
        public bool IsEnded()
        {
            bool IsMotionFinished = ListMotionStep.Count == 0 || ListMotionStep[0].Mode != DungeonEventMotionStep.StepModes.Next;
            return ListMoveStep.Count == 0 && IsMotionFinished && ListAnimationStep.Count == 0;
        }

        /// <summary>
        /// CActionSeq::Play, once a tick after the script ran.
        /// </summary>
        public void Play()
        {
            if (ListMoveStep.Count == 0 && ListMotionStep.Count == 0 && ListAnimationStep.Count == 0)
            {
                return;
            }

            PlayMoveQueue();
            PlayRotation();

            --RotationDelay;
            if (RotationDelay < 0)
            {
                RotationDelay = 0;
            }

            if (Character != null && ListMotionStep.Count > 0 && ListMotionStep[0].Mode == DungeonEventMotionStep.StepModes.Next)
            {
                DungeonEventMotionStep ActiveStep = ListMotionStep[0];
                if (ActiveStep.Motion == Character.PlayingMotionNumber && Character.IsOneFrameFromEnd())
                {
                    Character.RoundFrameUp();
                    ListMotionStep.RemoveAt(0);
                }
            }

            if (IsMotionTriggered && MotionDelay <= 0 && ListMotionStep.Count > 0 && Character != null)
            {
                DungeonEventMotionStep ActiveStep = ListMotionStep[0];
                bool PlaysOnce = ActiveStep.Mode != DungeonEventMotionStep.StepModes.Play;
                bool Restarts = ActiveStep.Restarts && Character.PlayingMotionNumber != ActiveStep.Motion;
                Character.SetMotion(ActiveStep.Motion, PlaysOnce, Restarts);
                Character.MotionSpeed = ActiveStep.Speed;
            }

            if (IsAnimationTriggered && AnimationDelay <= 0 && Character != null)
            {
                PlayAnimationQueue();
            }

            --MotionDelay;
            if (MotionDelay < 0)
            {
                MotionDelay = 0;
            }

            --AnimationDelay;
            if (AnimationDelay < 0)
            {
                AnimationDelay = 0;
            }

            if (Character != null)
            {
                Character.Position = Position;
                Character.Rotation = new Vector3(Rotation.X, WrapAngle(Rotation.Y), Rotation.Z);
            }
        }

        /// <summary>
        /// AngleInterpolate, INTERPOLATE_STEP: From turned toward To the short way by Step, To once closer than Step.
        /// </summary>
        public static float StepAngle(float From, float To, float Step)
        {
            float Delta = To - From;
            if (Delta > MathHelper.Pi)
            {
                Delta -= MathHelper.TwoPi;
            }

            if (Delta <= -MathHelper.Pi)
            {
                Delta += MathHelper.TwoPi;
            }

            if (Math.Abs(Delta) < Step)
            {
                return To;
            }

            float Result = From + Step;
            if (Delta < 0f)
            {
                Result = From - Step;
            }

            if (Result > MathHelper.Pi)
            {
                Result -= MathHelper.TwoPi;
            }

            if (Result <= -MathHelper.Pi)
            {
                Result += MathHelper.TwoPi;
            }

            return Result;
        }

        /// <summary>
        /// AngleCmp: whether two angles are the same within Tolerance, the short way round.
        /// </summary>
        public static bool IsSameAngle(float First, float Second, float Tolerance)
        {
            float Delta = First - Second;
            if (Delta > MathHelper.Pi)
            {
                Delta -= MathHelper.TwoPi;
            }

            if (Delta < -MathHelper.Pi)
            {
                Delta += MathHelper.TwoPi;
            }

            return Math.Abs(Delta) <= Tolerance;
        }

        /// <summary>
        /// The yaw brought into one turn, from -pi to pi.
        /// </summary>
        public static float WrapAngle(float Angle)
        {
            Angle -= MathHelper.TwoPi * (int)(Angle / MathHelper.TwoPi);
            if (Angle > MathHelper.Pi)
            {
                Angle -= MathHelper.TwoPi;
            }

            if (Angle < -MathHelper.Pi)
            {
                Angle += MathHelper.TwoPi;
            }

            return Angle;
        }

        /// <summary>
        /// The move queue: instant records go at once, one after another; a move or a wait for a turn holds the queue this tick.
        /// </summary>
        private void PlayMoveQueue()
        {
            while (ListMoveStep.Count > 0)
            {
                DungeonActionStep ActiveStep = ListMoveStep[0];
                switch (ActiveStep.Operation)
                {
                    case DungeonActionStep.Operations.TriggerMotion:
                        if (IsMotionTriggered && ListMotionStep.Count > 0)
                        {
                            ListMotionStep.RemoveAt(0);
                        }

                        if (ListMotionStep.Count > 0)
                        {
                            IsMotionTriggered = true;
                            MotionDelay = ActiveStep.Duration;
                        }

                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.TriggerAnimation:
                        IsAnimationTriggered = true;
                        AnimationDelay = ActiveStep.Duration;
                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.SetPosition:
                        Position = ActiveStep.Vector;
                        StartPosition = ActiveStep.Vector;
                        MoveFrame = 0;
                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.SetRotation:
                        Rotation = ActiveStep.Vector;
                        MoveFrame = 0;
                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.RotateReference:
                        StartRotation(RotationModes.Reference, ActiveStep);
                        continue;

                    case DungeonActionStep.Operations.RotateAngle:
                        StartRotation(RotationModes.Angle, ActiveStep);
                        continue;

                    case DungeonActionStep.Operations.RotateMovement:
                        StartRotation(RotationModes.Movement, ActiveStep);
                        continue;

                    case DungeonActionStep.Operations.ClearRotation:
                        RotationMode = RotationModes.None;
                        IsRotationComplete = false;
                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.DelayRotation:
                        RotationDelay = ActiveStep.Duration;
                        ListMoveStep.RemoveAt(0);
                        continue;

                    case DungeonActionStep.Operations.WaitRotation:
                        if (IsRotationComplete)
                        {
                            RotationMode = RotationModes.None;
                            IsRotationComplete = false;
                            ListMoveStep.RemoveAt(0);
                        }
                        break;

                    case DungeonActionStep.Operations.Move:
                        ++MoveFrame;
                        if (MoveFrame >= ActiveStep.Duration)
                        {
                            Position = ActiveStep.Vector;
                            StartPosition = ActiveStep.Vector;
                            MoveFrame = 0;
                            ListMoveStep.RemoveAt(0);
                        }
                        else
                        {
                            Position = StartPosition + (ActiveStep.Vector - StartPosition) * ((float)MoveFrame / ActiveStep.Duration);
                        }
                        break;
                }

                break;
            }
        }

        private void StartRotation(RotationModes NewRotationMode, DungeonActionStep ActiveStep)
        {
            RotationMode = NewRotationMode;
            IsRotationComplete = false;
            RotationTarget = ActiveStep.Vector;
            RotationSpeed = ActiveStep.Speed;
            ListMoveStep.RemoveAt(0);
        }

        /// <summary>
        /// The turn, unless it waits: to an angle, or to face a point or the way the move goes; a turn with nowhere to face is complete.
        /// </summary>
        private void PlayRotation()
        {
            if (RotationMode == RotationModes.None || RotationDelay != 0)
            {
                return;
            }

            if (RotationMode == RotationModes.Angle)
            {
                Rotation.Y = StepAngle(Rotation.Y, RotationTarget.Y, RotationSpeed);
                IsRotationComplete = IsSameAngle(Rotation.Y, RotationTarget.Y, CompleteAngleTolerance);
                return;
            }

            Vector3 Direction = Position - StartPosition;
            if (RotationMode == RotationModes.Reference)
            {
                Direction = RotationTarget - Position;
            }

            if (Direction.X == 0f && Direction.Z == 0f)
            {
                IsRotationComplete = true;
                return;
            }

            float TargetYaw = (float)Math.Atan2(Direction.X, Direction.Z);
            Rotation.Y = StepAngle(Rotation.Y, TargetYaw, RotationSpeed);
            IsRotationComplete = IsSameAngle(Rotation.Y, TargetYaw, CompleteAngleTolerance);
        }

        /// <summary>
        /// The texture animation queue: records without frames apply at once, one after another; one with frames shows its animation until
        /// they pass, then hides it if it should.
        /// </summary>
        private void PlayAnimationQueue()
        {
            while (ListAnimationStep.Count > 0)
            {
                DungeonActionStep ActiveStep = ListAnimationStep[0];
                if (ActiveStep.Duration == 0)
                {
                    ApplyAnimation(ActiveStep);
                    ListAnimationStep.RemoveAt(0);
                    AnimationFrame = 0;
                    continue;
                }

                if (AnimationFrame >= ActiveStep.Duration)
                {
                    if (ActiveStep.DisablesAfter)
                    {
                        Character.SetTextureAnimation(ActiveStep.Animation, false);
                    }

                    ListAnimationStep.RemoveAt(0);
                    AnimationFrame = 0;
                    continue;
                }

                ApplyAnimation(ActiveStep);
                break;
            }

            ++AnimationFrame;
            if (ListAnimationStep.Count == 0)
            {
                IsAnimationTriggered = false;
            }
        }

        private void ApplyAnimation(DungeonActionStep ActiveStep)
        {
            if (ActiveStep.Animation == -1 && !ActiveStep.IsEnabled)
            {
                Character.ClearTextureAnimations();
            }

            Character.SetTextureAnimation(ActiveStep.Animation, ActiveStep.IsEnabled);
        }
    }
}
