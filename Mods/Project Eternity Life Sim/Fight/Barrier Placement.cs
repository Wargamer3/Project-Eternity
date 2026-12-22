using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where the spell user puts the barrier of its spell: the points of a line or a path, or the center of a ring or a hemisphere, in the frame of one chunk.
    /// A line can lie flat between its two points, which may stand at different heights, as a bridge between two roofs or stairs up to one.
    /// </summary>
    public sealed class BarrierPlacement
    {
        public readonly MapInfo Frame;
        public readonly SpellBarrierForm.Shapes Shape;
        // Two points or more for a line or a path, one for a ring or a hemisphere.
        public readonly List<Vector3> ListPoint;
        public readonly bool IsLaid;
        // How wide a line laid flat is. 0 for as wide as the barrier is high.
        public readonly int LaidWidthFeet;

        public BarrierPlacement(MapInfo Frame, SpellBarrierForm.Shapes Shape, List<Vector3> ListPoint, bool IsLaid)
        {
            this.Frame = Frame;
            this.Shape = Shape;
            this.ListPoint = new List<Vector3>(ListPoint);
            this.IsLaid = IsLaid;
        }

        // A line laid flat between its two points, as wide as given.
        public BarrierPlacement(MapInfo Frame, List<Vector3> ListPoint, int LaidWidthFeet)
        {
            this.Frame = Frame;
            Shape = SpellBarrierForm.Shapes.Line;
            this.ListPoint = new List<Vector3>(ListPoint);
            IsLaid = true;
            this.LaidWidthFeet = LaidWidthFeet;
        }

        // The middle of the barrier: the center of a ring or a square, or the point halfway along a line or a path.
        public Vector3 GetMiddle()
        {
            if (ListPoint.Count == 1)
            {
                return ListPoint[0];
            }

            float LengthLeft = GetLengthUnits() * .5f;
            for (int P = 1; P < ListPoint.Count; P++)
            {
                Vector3 Step = ListPoint[P] - ListPoint[P - 1];
                float StepLength = GetStepLength(Step);
                if (StepLength >= LengthLeft && StepLength > .001f)
                {
                    return ListPoint[P - 1] + Step * (LengthLeft / StepLength);
                }

                LengthLeft -= StepLength;
            }

            return ListPoint[ListPoint.Count - 1];
        }

        // The length of a line or a path along the ground, or from one end to the other of a line laid flat.
        public float GetLengthUnits()
        {
            float Length = 0f;
            for (int P = 1; P < ListPoint.Count; P++)
            {
                Length += GetStepLength(ListPoint[P] - ListPoint[P - 1]);
            }

            return Length;
        }

        private float GetStepLength(Vector3 Step)
        {
            if (!IsLaid)
            {
                Step.Z = 0f;
            }

            return Step.Length();
        }
    }
}
