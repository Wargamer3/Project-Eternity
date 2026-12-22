using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The orders of one kind an object or the camera follows one after the other, with the count and the speeds of the one running.
    /// </summary>
    public class StoryEventLane
    {
        public readonly List<StoryEventNode> ListNode;

        /// <summary>
        /// The ticks the running order has taken, back to 0 when it ends.
        /// </summary>
        public int Tick;
        public Vector4 Speed;
        public Vector4 SecondSpeed;

        /// <summary>
        /// Move2: how long the easing lasts, what its speed gains a tick and its speed now, for the position and for the camera's reference.
        /// </summary>
        public int EaseTickCount;
        public Vector4 EaseGain;
        public Vector4 EaseSpeed;
        public Vector4 SecondEaseGain;
        public Vector4 SecondEaseSpeed;

        public StoryEventLane()
        {
            ListNode = new List<StoryEventNode>();
            Clear();
        }

        public void Clear()
        {
            ListNode.Clear();
            Tick = 0;
            Speed = Vector4.Zero;
            SecondSpeed = Vector4.Zero;
            EaseTickCount = 0;
            EaseGain = Vector4.Zero;
            EaseSpeed = Vector4.Zero;
            SecondEaseGain = Vector4.Zero;
            SecondEaseSpeed = Vector4.Zero;
        }

        /// <summary>
        /// A delay's tick. True once it is over.
        /// </summary>
        public bool Wait(int TickCount)
        {
            if (Tick >= TickCount)
            {
                Tick = 0;
                return true;
            }

            ++Tick;
            return false;
        }

        /// <summary>
        /// Move2's tick: how much the position and the second one (the camera's reference) go on, sped up and slowed down over a part of the move.
        /// True once it is over; it stops where its speeds led it, not exactly on the point.
        /// </summary>
        public bool StepEased(StoryEventNode ActiveNode, Vector4 Way, Vector4 SecondWay, out Vector4 Advance, out Vector4 SecondAdvance)
        {
            Advance = Vector4.Zero;
            SecondAdvance = Vector4.Zero;
            int ExtraTickCount = EaseTickCount / 2;
            if (ActiveNode.Mode == StoryEventNode.EaseBoth)
            {
                ExtraTickCount = EaseTickCount;
            }

            if (Tick >= ActiveNode.TickCount + ExtraTickCount)
            {
                Tick = 0;
                return true;
            }

            if (Tick == 0)
            {
                Speed = Way / ActiveNode.TickCount;
                SecondSpeed = SecondWay / ActiveNode.TickCount;
                EaseTickCount = (int)(ActiveNode.TickCount * ActiveNode.Rate);
                EaseGain = Vector4.Zero;
                SecondEaseGain = Vector4.Zero;
                if (EaseTickCount > 0)
                {
                    EaseGain = Speed / EaseTickCount;
                    SecondEaseGain = SecondSpeed / EaseTickCount;
                }

                EaseSpeed = EaseGain;
                SecondEaseSpeed = SecondEaseGain;
                if (ActiveNode.Mode == StoryEventNode.EaseEnd)
                {
                    EaseSpeed = Speed;
                    SecondEaseSpeed = SecondSpeed;
                }

                ++Tick;
                return false;
            }

            bool IsEased = false;
            if (Tick < EaseTickCount && ActiveNode.Mode != StoryEventNode.EaseEnd)
            {
                EaseSpeed += EaseGain;
                SecondEaseSpeed += SecondEaseGain;
                Advance += EaseSpeed;
                SecondAdvance += SecondEaseSpeed;
                IsEased = true;
            }

            if ((ActiveNode.Mode == StoryEventNode.EaseEnd && Tick >= ActiveNode.TickCount - EaseTickCount / 2)
                || (ActiveNode.Mode == StoryEventNode.EaseBoth && Tick >= ActiveNode.TickCount))
            {
                EaseSpeed -= EaseGain;
                SecondEaseSpeed -= SecondEaseGain;
                Advance += EaseSpeed;
                SecondAdvance += SecondEaseSpeed;
                IsEased = true;
            }

            if (!IsEased)
            {
                Advance = Speed;
                SecondAdvance = SecondSpeed;
            }

            ++Tick;
            return false;
        }
    }
}
