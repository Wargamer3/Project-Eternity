using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where one character of a monster stands in its motions (CCharacter's motion_type): the monster's own model or a model it carries. Each
    /// plays the motion number the monster's script asks for with its own KEY lines, so a monster and what it carries step together.
    /// CCharacter::Step and SetMotionEX: a new motion takes over after its blend, starting on its first key frame (motions 1 and 2 on the
    /// frame as far through them as the motion left was); a playing motion advances by its speed and loops. Flag 1 pauses it, flag 2 holds
    /// its last frame, flag 4 restarts it.
    /// </summary>
    public class MonsterMotionPlayer
    {
        public const int MotionFlagPause = 1;
        public const int MotionFlagHoldEnd = 2;
        public const int MotionFlagRestart = 4;

        private const int FirstPhaseMatchedMotion = 1;
        private const int LastPhaseMatchedMotion = 2;
        private const float PhaseMatchedFrameShift = 2f;
        private const float HoldEndMargin = 0.01f;

        private readonly List<MonsterMotion> ListMotion;
        private float _MotionFrame;
        private int PlayingMotion;
        private float NextMotionFrame;
        private bool IsBlendingMotion;
        private float MotionBlend;

        /// <summary>
        /// While a blend runs, the pose goes from the motion left, held at a whole frame, toward NextMotionFrame of the new one.
        /// </summary>
        private int BlendFromMotion;
        private float BlendFromFrame;

        public MonsterMotionPlayer(List<MonsterMotion> ListMotion)
        {
            this.ListMotion = ListMotion;
            _MotionFrame = 0f;
            PlayingMotion = 0;
            NextMotionFrame = 0f;
            IsBlendingMotion = false;
            MotionBlend = 0f;
            BlendFromMotion = 0;
            BlendFromFrame = 0f;
            if (ListMotion.Count > 0)
            {
                _MotionFrame = ListMotion[0].Start;
            }
        }

        /// <summary>
        /// Whether the KEY lines have this motion.
        /// </summary>
        public bool HasMotion(int Motion)
        {
            return Motion >= 0 && Motion < ListMotion.Count;
        }

        /// <summary>
        /// One tick of Motion, asked at MotionSpeed when above 0 (else the motion's own speed), with the request's flags and the blend's step.
        /// </summary>
        public void Advance(int Motion, float MotionSpeed, int MotionFlags, float MotionBlendStep)
        {
            if (!HasMotion(Motion))
            {
                return;
            }

            MonsterMotion ActiveMotion = ListMotion[Motion];
            bool IsMotionChanged = Motion != PlayingMotion;

            if (IsMotionChanged)
            {
                NextMotionFrame = GetNextMotionFrame(Motion);
            }

            float Speed = ActiveMotion.Speed;
            if (MotionSpeed > 0f)
            {
                Speed = MotionSpeed;
            }

            float BlendStep = MotionBlendStep;
            if ((MotionFlags & MotionFlagPause) != 0)
            {
                Speed = 0f;
                BlendStep = 0f;
            }

            if ((MotionFlags & MotionFlagHoldEnd) != 0 && !(_MotionFrame + ActiveMotion.Speed + HoldEndMargin < ActiveMotion.End))
            {
                Speed = 0f;
            }

            if ((MotionFlags & MotionFlagRestart) != 0)
            {
                BlendStep = 1f;
                _MotionFrame = ActiveMotion.Start;
                NextMotionFrame = ActiveMotion.Start;
            }

            if (IsMotionChanged || IsBlendingMotion)
            {
                if (!IsBlendingMotion)
                {
                    MotionBlend = 0f;
                    BlendFromMotion = PlayingMotion;
                    BlendFromFrame = (float)Math.Floor(_MotionFrame);
                }

                IsBlendingMotion = true;
                MotionBlend += BlendStep;
                PlayingMotion = Motion;

                if (MotionBlend >= 1f)
                {
                    _MotionFrame = NextMotionFrame;
                    MotionBlend = 0f;
                    IsBlendingMotion = false;
                }

                return;
            }

            _MotionFrame += Speed;
            if (_MotionFrame >= ActiveMotion.End)
            {
                _MotionFrame -= ActiveMotion.End - ActiveMotion.Start;
            }
        }

        /// <summary>
        /// The frame a changed motion starts on once blended into: its first key, or for motions 1 and 2 the frame as far through it as the
        /// motion left was, two frames on (NextMotionTime_GET_EX).
        /// </summary>
        private float GetNextMotionFrame(int Motion)
        {
            MonsterMotion NewMotion = ListMotion[Motion];
            bool IsPhaseMatched = Motion >= FirstPhaseMatchedMotion && Motion <= LastPhaseMatchedMotion;
            if (!IsPhaseMatched || !HasMotion(PlayingMotion))
            {
                return NewMotion.Start;
            }

            MonsterMotion LeftMotion = ListMotion[PlayingMotion];
            float Progress = (_MotionFrame - LeftMotion.Start) / (LeftMotion.End - LeftMotion.Start);
            int PhaseFrame = (int)(NewMotion.Start + Progress * (NewMotion.End - NewMotion.Start));
            PhaseFrame = Math.Max(Math.Min(PhaseFrame, NewMotion.End), NewMotion.Start);
            return PhaseFrame + PhaseMatchedFrameShift;
        }

        /// <summary>
        /// Poses a model on Motion where it stands, mixing in the motion left while a blend runs.
        /// </summary>
        public void Pose(CharacterModel Model, int Motion)
        {
            if (!HasMotion(Motion))
            {
                return;
            }

            if (IsBlendingMotion && HasMotion(BlendFromMotion))
            {
                Model.PoseBlend(BlendFromMotion, ListMotion[BlendFromMotion].GetSeconds(BlendFromFrame), Motion, ListMotion[Motion].GetSeconds(NextMotionFrame),
                    MotionBlend);
                return;
            }

            Model.Pose(Motion, ListMotion[Motion].GetSeconds(_MotionFrame), false);
        }

        /// <summary>
        /// The key frame the motion stands on. Scripts read it and set it (_GET_MOTION_FRM, _SET_MOTION_FRM).
        /// </summary>
        public float MotionFrame
        {
            get
            {
                return _MotionFrame;
            }
            set
            {
                _MotionFrame = value;
            }
        }
    }
}
