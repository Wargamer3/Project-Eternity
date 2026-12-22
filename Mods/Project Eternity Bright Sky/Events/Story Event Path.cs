using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The path a story event moves an object or its camera along (CCharaPas and CCameraPas over C3DSpline): a smooth curve through up to 16 points, walked at an even speed in
    /// the ticks asked for, the object turned the way it goes.
    /// </summary>
    public class StoryEventPath
    {
        private const int PointMaximum = 16;

        /// <summary>
        /// C3DSpline::StepS: how far along the curve each try goes until the point is a tick's walk away.
        /// </summary>
        private const float WalkStep = 0.001f;
        private const float MeasureStep = 1f;

        private readonly List<Vector3> ListPoint;
        private readonly List<float> ListLength;
        private readonly List<float> ListStart;
        private readonly List<Vector3> ListCubic;
        private readonly List<Vector3> ListSquare;
        private readonly List<Vector3> ListLinear;

        private int TickCount;
        private int Key;
        private float Frame;
        private float Speed;
        private Vector3 Position;
        private bool IsRunning;
        private bool IsArrived;

        public StoryEventPath()
        {
            ListPoint = new List<Vector3>();
            ListLength = new List<float>();
            ListStart = new List<float>();
            ListCubic = new List<Vector3>();
            ListSquare = new List<Vector3>();
            ListLinear = new List<Vector3>();
            Clear();
        }

        public void Clear()
        {
            ListPoint.Clear();
            TickCount = 0;
            Speed = 0f;
            IsRunning = false;
            IsArrived = false;
            SetUpCurve();
        }

        public void SetTicks(int TickCount)
        {
            this.TickCount = TickCount;
        }

        public void AddPoint(Vector3 Point)
        {
            if (ListPoint.Count < PointMaximum)
            {
                ListPoint.Add(Point);
            }
        }

        public bool IsEnd
        {
            get
            {
                return !IsRunning;
            }
        }

        /// <summary>
        /// Setup then Run: measures the curve to walk it all in the ticks set, and starts at its first point.
        /// </summary>
        public void Start()
        {
            if (ListPoint.Count == 0)
            {
                return;
            }

            SetUpCurve();
            float Length = 0f;
            Vector3 LastPosition = Position;
            while (!Advance(MeasureStep))
            {
                Length += Vector3.Distance(LastPosition, Position);
                LastPosition = Position;
            }

            SetUpCurve();
            Speed = Length / TickCount;
            IsRunning = true;
        }

        /// <summary>
        /// CCharaPas::Step: the object goes to the curve's point, then the point moves on and gives the way to face.
        /// </summary>
        public void Step(ref Vector3 ObjectPosition, ref float Heading)
        {
            if (!IsRunning)
            {
                return;
            }

            ObjectPosition = Position;
            if (IsArrived)
            {
                IsRunning = false;
                IsArrived = false;
                return;
            }

            if (Walk())
            {
                IsArrived = true;
            }

            Vector3 Way = Position - ObjectPosition;
            if (Way.X != 0f || Way.Z != 0f)
            {
                Heading = (float)Math.Atan2(Way.X, Way.Z);
            }
        }

        /// <summary>
        /// A camera's path (CCameraPas::Step): the point moves on, then the camera takes it. True once it stands at the end.
        /// </summary>
        public bool StepAhead(out Vector3 Point)
        {
            bool IsOver = Walk();
            Point = Position;
            return IsOver;
        }

        /// <summary>
        /// SetUpSpline: a cubic between each point and the next, its slopes taken from the points around by the ticks given to each part.
        /// </summary>
        private void SetUpCurve()
        {
            ListLength.Clear();
            ListStart.Clear();
            ListCubic.Clear();
            ListSquare.Clear();
            ListLinear.Clear();
            Key = 0;
            Frame = 0f;
            if (ListPoint.Count == 0)
            {
                Position = Vector3.Zero;
                return;
            }

            Position = ListPoint[0];
            int Last = ListPoint.Count - 1;
            float PartStart = 0f;
            for (int P = 0; P <= Last; ++P)
            {
                float PartLength = 0f;
                if (P < Last)
                {
                    PartLength = TickCount / Last;
                }

                ListStart.Add(PartStart);
                ListLength.Add(PartLength);
                PartStart += PartLength;
            }

            for (int P = 0; P <= Last; ++P)
            {
                Vector3 Start = ListPoint[P];
                Vector3 End = ListPoint[Math.Min(P + 1, Last)];
                Vector3 After = ListPoint[Math.Min(P + 2, Last)];
                Vector3 StartSlope = End - Start;
                if (P > 0)
                {
                    StartSlope = (ListLength[P] * (Start - ListPoint[P - 1]) + ListLength[P - 1] * (End - Start)) / (ListLength[P - 1] + ListLength[P]);
                }

                Vector3 EndSlope = After - End;
                if (P < Last)
                {
                    EndSlope = (ListLength[P] * (After - End) + ListLength[P + 1] * (End - Start)) / (ListLength[P] + ListLength[P + 1]);
                }

                ListCubic.Add(StartSlope + 2f * Start - 2f * End + EndSlope);
                ListSquare.Add(-3f * Start + 3f * End - 2f * StartSlope - EndSlope);
                ListLinear.Add(StartSlope);
            }
        }

        private bool Advance(float FrameStep)
        {
            if (ListPoint.Count < 2)
            {
                return true;
            }

            Frame += FrameStep;
            if (Frame >= ListStart[Key] + ListLength[Key])
            {
                ++Key;
                if (Key >= ListPoint.Count)
                {
                    Key = ListPoint.Count - 1;
                    Position = ListPoint[Key];
                    return true;
                }
            }

            if (ListLength[Key] <= 0f)
            {
                Position = ListPoint[Key];
                return false;
            }

            float Ratio = (Frame - ListStart[Key]) / ListLength[Key];
            Position = ((ListCubic[Key] * Ratio + ListSquare[Key]) * Ratio + ListLinear[Key]) * Ratio + ListPoint[Key];
            return false;
        }

        /// <summary>
        /// C3DSpline::StepS: goes along the curve until it is a tick's walk away from where it stood. True at its end.
        /// </summary>
        private bool Walk()
        {
            if (Speed <= 0f)
            {
                return true;
            }

            Vector3 LastPosition = Position;
            while (Vector3.Distance(LastPosition, Position) < Speed)
            {
                if (Advance(WalkStep))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
