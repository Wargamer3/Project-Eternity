using System;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How far a watched joint has gone changes one of the numbers of a rule, straight or through a curve.
    /// </summary>
    public sealed class StageJointLink
    {
        private const int CornersKind = 1;
        private const int CurveKind = 2;
        // The numbers of a watched joint: the three of its place first, then how it bends.
        private const int FirstBendNumber = 6;

        private readonly StageWatchedJoint Watched;
        private readonly int WatchedNumber;
        private readonly int Kind;
        private readonly float Share;
        private readonly float Before;
        private readonly float After;
        private readonly float Least;
        private readonly float Most;
        private readonly float[] ArrayX;
        private readonly float[] ArrayY;
        // Two for each stretch between two points of a curve.
        private readonly float[] ArrayHandle;
        // How the curve goes on before its first point and after its last one.
        private readonly float[] ArraySlope;
        // The number of the rule that it changes.
        public readonly int RuleNumber;

        public StageJointLink(JsonNode Settings, StageWatchedJoint[] ArrayWatched)
        {
            Watched = ArrayWatched[StageClothesSettings.GetWhole(Settings, "Watched")];
            WatchedNumber = StageClothesSettings.GetWhole(Settings, "Read");
            RuleNumber = StageClothesSettings.GetWhole(Settings, "Number");
            Kind = StageClothesSettings.GetWhole(Settings, "Kind");
            Least = float.MinValue;
            Most = float.MaxValue;
            if (Kind == CornersKind || Kind == CurveKind)
            {
                ArrayX = StageVfxCurve.ReadNumbers(Settings["X"]);
                ArrayY = StageVfxCurve.ReadNumbers(Settings["Y"]);
                if (Kind == CurveKind)
                {
                    ArrayHandle = StageVfxCurve.ReadNumbers(Settings["Handles"]);
                    ArraySlope = StageVfxCurve.ReadNumbers(Settings["Slopes"]);
                }

                return;
            }

            Share = StageClothesSettings.GetNumber(Settings, "Share");
            Before = StageClothesSettings.GetNumber(Settings, "Before");
            After = StageClothesSettings.GetNumber(Settings, "After");
            if (Settings["Least"] != null)
            {
                Least = StageClothesSettings.GetNumber(Settings, "Least");
            }

            if (Settings["Most"] != null)
            {
                Most = StageClothesSettings.GetNumber(Settings, "Most");
            }
        }

        public float GetValue(StageJointPose Pose)
        {
            float Moved = GetMoved(Pose);
            switch (Kind)
            {
                case CornersKind:
                    return GetCornersValue(Moved);

                case CurveKind:
                    return GetCurveValue(Moved);

                default:
                    return MathF.Min(MathF.Max(Share * (Moved + Before) + After, Least), Most);
            }
        }

        private float GetMoved(StageJointPose Pose)
        {
            if (WatchedNumber >= FirstBendNumber)
            {
                return Watched.GetBend(Pose).GetNumber(WatchedNumber - FirstBendNumber);
            }

            switch (WatchedNumber)
            {
                case 0:
                    return Watched.GetMove(Pose).X;

                case 1:
                    return Watched.GetMove(Pose).Y;

                default:
                    return Watched.GetMove(Pose).Z;
            }
        }

        // The stretch between two points that a number falls in, the first or the last one when it is outside.
        private int GetStretch(float Moved)
        {
            int PointIndex = 0;
            while (PointIndex < ArrayX.Length - 2 && ArrayX[PointIndex + 1] < Moved)
            {
                PointIndex++;
            }

            return PointIndex;
        }

        private float GetCornersValue(float Moved)
        {
            if (ArrayX.Length == 1)
            {
                return ArrayY[0];
            }

            int P = GetStretch(Moved);
            float Progress = Math.Clamp((Moved - ArrayX[P]) / MathF.Max(ArrayX[P + 1] - ArrayX[P], 1e-9f), 0, 1);
            return ArrayY[P] + (ArrayY[P + 1] - ArrayY[P]) * Progress;
        }

        private float GetCurveValue(float Moved)
        {
            int P = GetStretch(Moved);
            float Progress = Math.Clamp((Moved - ArrayX[P]) / MathF.Max(ArrayX[P + 1] - ArrayX[P], 1e-9f), 0, 1);
            float Left = 1 - Progress;
            float Inside = ArrayY[P] * Left * Left * Left + 3 * ArrayHandle[P * 2] * Progress * Left * Left;
            Inside += 3 * ArrayHandle[P * 2 + 1] * Progress * Progress * Left + ArrayY[P + 1] * Progress * Progress * Progress;
            return Inside + MathF.Min(Moved - ArrayX[0], 0) * ArraySlope[0] + MathF.Max(Moved - ArrayX[ArrayX.Length - 1], 0) * ArraySlope[1];
        }
    }
}
