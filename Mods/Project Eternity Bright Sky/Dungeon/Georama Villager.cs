using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A villager slot of the town or an interior (CNPCharacter, EdVillager[10]): which villager it holds, where it stands and how it is
    /// turned, whether it walks the town (event_status 1) or stands at its house, the one step it plays (PlaySeq's queue: a walk to a place at
    /// a speed, or a wait), how far it has faded in (ambient_offset alpha, 8 a tick toward 128 while near the camera, toward 0 otherwise),
    /// the motion it plays (0 standing, 1 walking, 3 talking) and the character drawn for it.
    /// </summary>
    public class GeoramaVillager
    {
        public const int NoVillager = -1;
        public const int StandMotion = 0;
        public const int WalkMotion = 1;
        public const int TalkMotion = 3;
        public const float FullAlpha = 128f;
        public const float AlphaStep = 8f;

        /// <summary>
        /// CNPCharacter::Initialize's body_width of every villager: its talk reach (5 + 1.2 times it) and the wall it puts before the player.
        /// </summary>
        public const float BodyWidth = 7f;

        /// <summary>
        /// Its own body width, BodyWidth unless _SET_NPC_BODY_SIZE gave another (Queens' seated King 24, Wilder 22).
        /// </summary>
        public float Width;

        /// <summary>
        /// PlaySeq turns a walker toward its way by at most 0.1 a tick (AngleInterpolate STEP).
        /// </summary>
        public const float TurnStep = 0.1f;

        public int Villager;
        public bool IsPlaced;
        public bool Walks;

        /// <summary>
        /// It can be talked to (villager_id; _LOAD_OUT_VILLAGER's cannot).
        /// </summary>
        public bool IsTalkable;

        /// <summary>
        /// How far it walks a tick (the cfg's speed).
        /// </summary>
        public float MoveSpeed;
        public Vector3 Position;
        public float Turn;

        /// <summary>
        /// Where a standing villager is put back each tick (its VILLAGER_INFO place), so a turn toward the player does not last.
        /// </summary>
        public Vector3 HomePosition;
        public float HomeTurn;
        public bool IsDrawEnabled;
        public bool IsSequenceEnabled;
        public bool HasStep;
        public bool IsWaitStep;
        public Vector3 StepTarget;
        public float StepSpeed;
        public int WaitTicks;
        public float Alpha;
        public bool IsNearCamera;

        /// <summary>
        /// foot_sound_enable: a walker shown near the camera is heard, on the ground it walks on.
        /// </summary>
        public bool AreStepsHeard;

        /// <summary>
        /// alpha_step_override: the fade's step for the next tick only, as talking hides the others at once (128).
        /// </summary>
        public float AlphaStepOverride;
        public bool IsTalkTarget;

        /// <summary>
        /// One of two players talks with it while the other walks on: it stays and turns to the talk.
        /// </summary>
        public bool IsTalking;

        /// <summary>
        /// Its TALK_DIR: talked to from any side.
        /// </summary>
        public bool IsTalkFromAnySide;
        public int Motion;
        public DungeonEventCharacter Character;

        public GeoramaVillager()
        {
            Clear();
        }

        /// <summary>
        /// An empty slot (EdInitVilager's release).
        /// </summary>
        public void Clear()
        {
            Villager = NoVillager;
            IsPlaced = false;
            Walks = false;
            IsTalkable = false;
            MoveSpeed = 0f;
            Position = Vector3.Zero;
            Turn = 0f;
            HomePosition = Vector3.Zero;
            HomeTurn = 0f;
            IsDrawEnabled = false;
            IsSequenceEnabled = true;
            HasStep = false;
            IsWaitStep = false;
            StepTarget = Vector3.Zero;
            StepSpeed = 0f;
            WaitTicks = 0;
            Alpha = 0f;
            IsNearCamera = false;
            AreStepsHeard = false;
            AlphaStepOverride = 0f;
            IsTalkTarget = false;
            IsTalking = false;
            Motion = StandMotion;
            Character = null;
            Width = BodyWidth;
        }

        public bool IsUsed
        {
            get
            {
                return Villager != NoVillager;
            }
        }

        /// <summary>
        /// ClearSeq: no step left.
        /// </summary>
        public void ClearSteps()
        {
            HasStep = false;
            IsWaitStep = false;
            WaitTicks = 0;
        }

        /// <summary>
        /// SetSeq: a walk to Target at Speed a tick.
        /// </summary>
        public void SetStep(Vector3 Target, float Speed)
        {
            HasStep = true;
            IsWaitStep = false;
            StepTarget = Target;
            StepSpeed = Speed;
        }

        /// <summary>
        /// SetWait: a wait that ends once its count goes below 0, Ticks plus one ticks.
        /// </summary>
        public void SetWait(int Ticks)
        {
            HasStep = true;
            IsWaitStep = true;
            WaitTicks = Ticks;
        }

        /// <summary>
        /// PlaySeq: a walk goes on toward its place on the ground's plane, turning toward it by 0.1 at most, and ends on it (motion 1 even on that
        /// tick); a wait counts down in motion 0. Nothing while the queue is empty or held.
        /// </summary>
        public void PlayStep()
        {
            if (!HasStep || !IsSequenceEnabled)
            {
                return;
            }

            if (IsWaitStep)
            {
                --WaitTicks;
                if (WaitTicks < 0)
                {
                    ClearSteps();
                }

                Motion = StandMotion;
                return;
            }

            Vector3 Way = StepTarget - Position;
            Way.Y = 0f;
            float Distance = Way.Length();
            if (Distance > 0f)
            {
                Way /= Distance;
            }

            Vector3 Move = Way * StepSpeed;
            if (Distance <= StepSpeed)
            {
                Position = new Vector3(StepTarget.X, Position.Y, StepTarget.Z);
                ClearSteps();
            }
            else
            {
                Position += Move;
            }

            if (Distance > 0f)
            {
                Turn = GeoramaEditor.StepAngle(Turn, (float)Math.Atan2(Way.X, Way.Z), TurnStep);
            }

            Motion = WalkMotion;
        }

        /// <summary>
        /// The fade of a tick (CNPCharacter::Step): toward 128 near the camera, toward 0 otherwise, by the step (or its one-tick override).
        /// </summary>
        public void StepAlpha()
        {
            float Step = AlphaStep;
            if (AlphaStepOverride > 0f)
            {
                Step = AlphaStepOverride;
                AlphaStepOverride = 0f;
            }

            if (IsNearCamera)
            {
                Alpha = Math.Min(FullAlpha, Alpha + Step);
            }
            else
            {
                Alpha = Math.Max(0f, Alpha - Step);
            }
        }

        /// <summary>
        /// CNPCharacter::CheckDraw: it is drawn once it has faded in at all.
        /// </summary>
        public bool IsDrawn
        {
            get
            {
                return IsUsed && IsPlaced && Alpha > 0f;
            }
        }
    }
}
