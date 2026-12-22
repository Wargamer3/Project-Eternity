using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CSceneCmrSeq: the camera of an event as its script orders it, one order after the other, each taking its frames (30 a second): the eye and
    /// the point it looks at stay (_CMRS_PRDELAY), move at one speed (_CMRS_MOVE) or ease (_CMRS_MOVE2).
    /// </summary>
    public class ActionEventCamera
    {
        private readonly List<ActionEventCameraMove> ListMove;
        private int MoveFrame;
        private int EaseFrames;
        private Vector3 PositionSpeed;
        private Vector3 TargetSpeed;
        private float EaseRate;

        public Vector3 Position;
        public Vector3 Target;

        public bool IsMoving
        {
            get
            {
                return ListMove.Count > 0;
            }
        }

        public ActionEventCamera()
        {
            ListMove = new List<ActionEventCameraMove>();
            MoveFrame = 0;
        }

        /// <summary>
        /// _CMRS_INIT: no order left, the camera where it is.
        /// </summary>
        public void Clear()
        {
            ListMove.Clear();
            MoveFrame = 0;
        }

        public void AddMove(ActionEventCameraMove NewMove)
        {
            ListMove.Add(NewMove);
        }

        /// <summary>
        /// One frame of the first order; once it is over the next starts in the same frame.
        /// </summary>
        public void Step()
        {
            while (ListMove.Count > 0)
            {
                ActionEventCameraMove ActiveMove = ListMove[0];
                if (StepMove(ActiveMove))
                {
                    ++MoveFrame;
                    return;
                }

                ListMove.RemoveAt(0);
                MoveFrame = 0;
            }
        }

        /// <summary>
        /// Returns whether the order still ran this frame. scsMove and scsMove2 take the speed on their first frame without moving; an ease in and
        /// out speeds up over its frames then slows down over as many, an ease out slows down from half its easing before its last frame to half
        /// after it.
        /// </summary>
        private bool StepMove(ActionEventCameraMove ActiveMove)
        {
            if (ActiveMove.Kind == ActionEventCameraMove.Kinds.Delay)
            {
                return MoveFrame < ActiveMove.Frames;
            }

            if (MoveFrame == 0)
            {
                PositionSpeed = (ActiveMove.Position - Position) / ActiveMove.Frames;
                TargetSpeed = (ActiveMove.Target - Target) / ActiveMove.Frames;
                EaseFrames = ActiveMove.Frames;
                EaseRate = 1f;
                if (ActiveMove.Kind == ActionEventCameraMove.Kinds.EaseOut)
                {
                    EaseRate = EaseFrames;
                }

                return true;
            }

            switch (ActiveMove.Kind)
            {
                case ActionEventCameraMove.Kinds.Linear:
                    if (MoveFrame > ActiveMove.Frames)
                    {
                        return false;
                    }

                    Move(1f);
                    if (MoveFrame == ActiveMove.Frames)
                    {
                        Position = ActiveMove.Position;
                        Target = ActiveMove.Target;
                    }

                    return true;

                case ActionEventCameraMove.Kinds.EaseInOut:
                    if (MoveFrame >= ActiveMove.Frames + EaseFrames)
                    {
                        return false;
                    }

                    if (MoveFrame < ActiveMove.Frames)
                    {
                        ++EaseRate;
                    }
                    else
                    {
                        --EaseRate;
                    }

                    Move(EaseRate / EaseFrames);
                    return true;

                case ActionEventCameraMove.Kinds.EaseOut:
                    if (MoveFrame >= ActiveMove.Frames + EaseFrames / 2)
                    {
                        return false;
                    }

                    if (MoveFrame >= ActiveMove.Frames - EaseFrames / 2)
                    {
                        --EaseRate;
                    }

                    Move(EaseRate / EaseFrames);
                    return true;
            }

            return false;
        }

        private void Move(float Rate)
        {
            Position += PositionSpeed * Rate;
            Target += TargetSpeed * Rate;
        }
    }
}
