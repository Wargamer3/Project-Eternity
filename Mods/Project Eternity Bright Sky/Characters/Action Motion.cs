using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The motion of a Dark Cloud 2 character (CCharacter2's motion state): the KEY lines of its model by name, the motion playing and the one
    /// asked for, the frame, its step a tick and the blend from the last motion. NormalDrive advances it a tick at 30 ticks a second.
    /// </summary>
    public class ActionMotion
    {
        public const int NoMotion = -1;

        /// <summary>
        /// SetMotion flags: the motion does not advance, stops on its last frame instead of looping, starts again from its first frame.
        /// </summary>
        public const int Pause = 1;
        public const int Hold = 2;
        public const int Restart = 4;

        /// <summary>
        /// CHARA_MOTION_STATUS: what the last tick did to the motion.
        /// </summary>
        public const int StatusNone = 0;
        public const int StatusStart = 1;
        public const int StatusPlay = 2;
        public const int StatusBlend = 3;
        public const int StatusEnd = 4;

        private const float BlendStart = 0.1f;
        public const float DefaultBlendSpeed = 0.2f;

        /// <summary>
        /// The game counts key frames a 30 Hz tick; MonsterMotion keeps them a 60 Hz tick.
        /// </summary>
        private const float StepScale = (float)DungeonPlayer.TicksPerSecond / ActionCharacter.TicksPerSecond;

        private readonly List<MonsterMotion> ListMotion;
        private readonly List<string> ListMotionName;

        private int NowMotion;
        private int NextMotion;
        private int PosedMotion;
        private int NowFlags;
        private int NextFlags;
        private float Blend;
        private float BlendSpeed;
        private int PoseFromMotion;
        private float PoseFromFrame;
        private float PoseFrame;
        private float PoseWeight;

        /// <summary>
        /// The key frame the motion stands on, the frames it advances a tick, how far through it is (0 to 1) and what the last tick did.
        /// </summary>
        public float Frame;
        public float StepRate;
        public float FrameRatio;
        public int Status;

        public ActionMotion(List<MonsterMotion> ListMotion, List<string> ListMotionName)
        {
            this.ListMotion = ListMotion;
            this.ListMotionName = ListMotionName;

            NowMotion = NoMotion;
            NextMotion = NoMotion;
            PosedMotion = NoMotion;
            NowFlags = 0;
            NextFlags = 0;
            Blend = 1f;
            BlendSpeed = DefaultBlendSpeed;
            PoseFromMotion = NoMotion;
            PoseFromFrame = 0f;
            PoseFrame = 0f;
            PoseWeight = 1f;
            Frame = 0f;
            StepRate = 0f;
            FrameRatio = 0f;
            Status = StatusNone;
        }

        public string NowMotionName
        {
            get
            {
                if (NowMotion == NoMotion || NowMotion >= ListMotionName.Count)
                {
                    return string.Empty;
                }

                return ListMotionName[NowMotion];
            }
        }

        /// <summary>
        /// The first KEY line of that name (CCharacter2::GetKeyListPtr), or NoMotion.
        /// </summary>
        public int GetMotionIndex(string MotionName)
        {
            for (int M = 0; M < ListMotionName.Count && M < ListMotion.Count; ++M)
            {
                if (ListMotionName[M] == MotionName)
                {
                    return M;
                }
            }

            return NoMotion;
        }

        public int MotionCount
        {
            get
            {
                return Math.Min(ListMotion.Count, ListMotionName.Count);
            }
        }

        public string GetMotionName(int Motion)
        {
            return ListMotionName[Motion];
        }

        public MonsterMotion GetMotion(int Motion)
        {
            return ListMotion[Motion];
        }

        /// <summary>
        /// CActionChara::GetWaitToFrame: the frame at a ratio of a named motion, 0 for a motion the model does not have.
        /// </summary>
        public float GetWaitToFrame(string MotionName, float Ratio)
        {
            int Motion = GetMotionIndex(MotionName);
            if (Motion == NoMotion)
            {
                return 0f;
            }

            MonsterMotion Keys = ListMotion[Motion];
            return Keys.Start + Ratio * (Keys.End - Keys.Start);
        }

        /// <summary>
        /// CCharacter2::SetMotion by name (SetMotionPara): the next motion and its flags, blended in at 0.2 a tick. An unknown name changes nothing.
        /// </summary>
        public void SetMotion(string MotionName, int Flags)
        {
            int Motion = GetMotionIndex(MotionName);
            if (Motion == NoMotion)
            {
                return;
            }

            NextMotion = Motion;
            NextFlags = Flags;
            BlendSpeed = DefaultBlendSpeed;
        }

        /// <summary>
        /// CEohMother::SetChangeStep: the motion coming in takes this much of the pose a tick, all of it at once from 1.
        /// </summary>
        public void SetBlendSpeed(float NewBlendSpeed)
        {
            BlendSpeed = NewBlendSpeed;
            if (BlendSpeed >= 1f)
            {
                Blend = 1f;
            }
        }

        /// <summary>
        /// CEohMother::SetMotionNowTime: the playing motion goes on from Time key frames after its first; nothing past its last.
        /// </summary>
        public void SetTime(float Time)
        {
            if (NowMotion == NoMotion)
            {
                return;
            }

            float NewFrame = ListMotion[NowMotion].Start + Time;
            if (NewFrame >= ListMotion[NowMotion].End)
            {
                return;
            }

            Frame = NewFrame;
            NormalDrive();
            Frame = NewFrame;
        }

        /// <summary>
        /// CCharacter2::ResetMotion: no motion playing or asked for, so the next one starts without a blend.
        /// </summary>
        public void ResetMotion()
        {
            NowMotion = NoMotion;
            NextMotion = NoMotion;
        }

        /// <summary>
        /// SetStep(GetDefaultStep()): the step goes back to the playing KEY's own, as ThinkHost does before each monster's Step.
        /// </summary>
        public void SetDefaultStep()
        {
            if (NowMotion != NoMotion)
            {
                StepRate = GetKeyStep(NowMotion);
            }
        }

        /// <summary>
        /// The game's step of a motion: key frames a 30 Hz tick.
        /// </summary>
        private float GetKeyStep(int Motion)
        {
            return ListMotion[Motion].Speed * StepScale;
        }

        /// <summary>
        /// The pose a scene of the scene editor gives: a motion on one of its frames, coming in over another one, NoMotion for none.
        /// </summary>
        public void SetPose(int FromMotion, float FromFrame, int Motion, float MotionFrame, float Weight)
        {
            NowMotion = Motion;
            NextMotion = Motion;
            PosedMotion = Motion;
            PoseFromMotion = FromMotion;
            PoseFromFrame = FromFrame;
            Frame = MotionFrame;
            PoseFrame = MotionFrame;
            PoseWeight = Weight;
        }

        /// <summary>
        /// CCharacter2::CheckMotionEnd: no motion, or the frame within two steps of the motion's end.
        /// </summary>
        public bool CheckMotionEnd()
        {
            if (NowMotion == NoMotion)
            {
                return true;
            }

            float End = ListMotion[NowMotion].End;
            if (Frame <= End && !(Frame + 2f * StepRate < End))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// CCharacter2::NormalDrive: a new motion blends in from the frame the last one stood on (from 0.1, by its blend speed a tick) unless it
        /// restarts; a playing motion advances by its step, loops to its start or, held, stops on its end. FrameRatio is how far through it is.
        /// </summary>
        public void NormalDrive()
        {
            if (NextMotion != NowMotion && NextMotion != NoMotion)
            {
                PosedMotion = NowMotion;
                NowMotion = NextMotion;
                StepRate = GetKeyStep(NowMotion);
                NowFlags = NextFlags;
                Blend = BlendStart;
                Status = StatusStart;

                if ((NextFlags & Restart) != 0)
                {
                    PosedMotion = NextMotion;
                    Frame = ListMotion[NowMotion].Start;
                }
            }
            else if (NowFlags != NextFlags && NextMotion != NoMotion)
            {
                NowFlags = NextFlags;
                if ((NextFlags & Restart) != 0)
                {
                    Status = StatusStart;
                    PosedMotion = NextMotion;
                    Frame = ListMotion[NowMotion].Start;
                }
            }

            if (NowMotion == NoMotion)
            {
                return;
            }

            MonsterMotion Keys = ListMotion[NowMotion];
            if (PosedMotion == NowMotion)
            {
                float FrameStep = StepRate;
                if ((NowFlags & Pause) != 0)
                {
                    FrameStep = 0f;
                }

                Frame += FrameStep;
                if (!(FrameStep <= 0f))
                {
                    Status = StatusPlay;
                }

                if (Frame < Keys.Start + StepRate && !(Frame < Keys.Start))
                {
                    Frame = Keys.Start;
                    Status = StatusStart;
                }

                if (!(Frame + StepRate <= Keys.End))
                {
                    if ((NowFlags & Hold) != 0)
                    {
                        Frame = Keys.End;
                        Status = StatusEnd;
                        StepRate = 0f;
                    }
                    else
                    {
                        Frame = Keys.Start;
                        Status = StatusEnd;
                    }
                }
            }

            if (PosedMotion == NowMotion)
            {
                FrameRatio = 0f;
                if (Keys.End != Keys.Start)
                {
                    FrameRatio = (Frame - Keys.Start) / (Keys.End - Keys.Start);
                }

                PoseFromMotion = NoMotion;
                PoseFrame = Frame;
                return;
            }

            if (!(Blend < 1f))
            {
                PosedMotion = NowMotion;
                Frame = Keys.Start;
                Status = StatusStart;
                PoseFromMotion = NoMotion;
                PoseFrame = Frame;
                return;
            }

            FrameRatio = 0f;
            Status = StatusBlend;
            PoseFromMotion = PosedMotion;
            PoseFromFrame = (int)(0.9f + Frame);
            PoseFrame = Keys.Start;
            PoseWeight = Blend;
            Blend += BlendSpeed;
            if (!(Blend < 1f))
            {
                PosedMotion = NowMotion;
                Frame = Keys.Start;
                Status = StatusStart;
            }
        }

        /// <summary>
        /// Poses the model as the motion stands: blending (ChangeMotion) from the last motion's frame into the new one's first, or on its frame.
        /// </summary>
        public void Pose(CharacterModel Model)
        {
            if (NowMotion == NoMotion)
            {
                return;
            }

            float Seconds = ListMotion[NowMotion].GetSeconds(PoseFrame);
            if (PoseFromMotion == NoMotion)
            {
                Model.Pose(NowMotion, Seconds, false);
                return;
            }

            Model.PoseBlend(PoseFromMotion, ListMotion[PoseFromMotion].GetSeconds(PoseFromFrame), NowMotion, Seconds, PoseWeight);
        }
    }
}
