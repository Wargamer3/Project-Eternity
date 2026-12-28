using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the motions of a body on a wall, as it is authored in Tools/Blender/create_climbing_clips.py: when each hand and foot leaves what it holds and gets to the next one, and how
    // much of its way the body has done at each moment.
    public sealed class ClimbClip
    {
        public readonly string Name;
        public readonly float Seconds;
        public readonly LimbSwing LeftHand;
        public readonly LimbSwing RightHand;
        // Null for feet that go where the clip has them.
        public readonly LimbSwing LeftFoot;
        public readonly LimbSwing RightFoot;
        // When the right foot gets on the edge the hands leave, and off it. Null in the motions that don't step on it.
        public readonly LimbSwing StepOnEdge;
        public readonly LimbSwing StepOffEdge;
        // When each hand turns from under the edge it holds to flat on its top, or back. Null in the motions that don't go over an edge.
        public readonly LimbSwing LeftTop;
        public readonly LimbSwing RightTop;
        // Onto the edge, and not down from it.
        private readonly bool GoesOver;
        private readonly List<ClimbMoment> ListMoment;

        public ClimbClip(string Name, float Seconds, LimbSwing LeftHand, LimbSwing RightHand, LimbSwing LeftFoot, LimbSwing RightFoot, List<ClimbMoment> ListMoment)
            : this(Name, Seconds, LeftHand, RightHand, LeftFoot, RightFoot, ListMoment, null, null)
        {
        }

        // Over an edge, or back down from it.
        public ClimbClip(string Name, float Seconds, LimbSwing LeftHand, LimbSwing RightHand, LimbSwing LeftTop, LimbSwing RightTop, List<ClimbMoment> ListMoment, bool GoesOver)
            : this(Name, Seconds, LeftHand, RightHand, null, null, ListMoment, null, null)
        {
            this.GoesOver = GoesOver;
            this.LeftTop = LeftTop;
            this.RightTop = RightTop;
        }

        public ClimbClip(string Name, float Seconds, LimbSwing LeftHand, LimbSwing RightHand, LimbSwing LeftFoot, LimbSwing RightFoot, List<ClimbMoment> ListMoment, LimbSwing StepOnEdge,
            LimbSwing StepOffEdge)
        {
            this.StepOnEdge = StepOnEdge;
            this.StepOffEdge = StepOffEdge;
            this.Name = Name;
            this.Seconds = Seconds;
            this.LeftHand = LeftHand;
            this.RightHand = RightHand;
            this.LeftFoot = LeftFoot;
            this.RightFoot = RightFoot;
            this.ListMoment = ListMoment;
        }

        // How far the hand is from holding the edge to lying on its top, from 0 to 1.
        public float GetTopShare(bool IsLeft, float ClipSeconds)
        {
            LimbSwing Top = RightTop;
            if (IsLeft)
            {
                Top = LeftTop;
            }

            if (Top == null)
            {
                return 0f;
            }

            if (GoesOver)
            {
                return Top.GetShare(ClipSeconds);
            }

            return 1f - Top.GetShare(ClipSeconds);
        }

        // The first moment at which the body has done that much of its way up.
        public float GetSecondsUp(float UpShare)
        {
            for (int M = 1; M < ListMoment.Count; M++)
            {
                ClimbMoment Previous = ListMoment[M - 1];
                ClimbMoment Next = ListMoment[M];
                if (Next.UpShare >= UpShare && Next.UpShare > Previous.UpShare)
                {
                    float Share = Math.Max(0f, (UpShare - Previous.UpShare) / (Next.UpShare - Previous.UpShare));
                    return Previous.Seconds + (Next.Seconds - Previous.Seconds) * Share;
                }
            }

            return Seconds;
        }

        // How much of its way the body has done, up and level, and how much of its turn.
        public ClimbMoment GetMoment(float ClipSeconds)
        {
            for (int M = 1; M < ListMoment.Count; M++)
            {
                ClimbMoment Next = ListMoment[M];
                if (ClipSeconds < Next.Seconds)
                {
                    return ClimbMoment.Between(ListMoment[M - 1], Next, ClipSeconds);
                }
            }

            return ListMoment[ListMoment.Count - 1];
        }
    }
}
