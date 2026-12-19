using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How a branch level maps one of its seven texture layers: U around the branch, V along it (SPT tokens 50004 to 50018).
    /// </summary>
    public sealed class SpeedTreeTextureLayer
    {
        private const float TwoPi = 6.2831855f;
        private const float WindowStartDegreesPerUnit = 90f;
        private const float FullTurnDegrees = 360f;

        public float UTiling;
        public float VTiling;
        public bool IsUTilingAbsolute;
        public bool IsVTilingAbsolute;
        public bool IsVContinuedFromParent;
        public float UTwist;
        public float UOffset;
        public float VOffset;
        public bool IsUWindowed;
        public bool IsVClamped;
        public float UWindowStart;
        public float UWindowEnd;
        public float VRangeStart;
        public float VRangeEnd;
        public bool IsEnabled;

        public SpeedTreeTextureLayer()
        {
            UTiling = 1f;
            VTiling = 1f;
            IsUTilingAbsolute = true;
            IsVTilingAbsolute = false;
            IsVContinuedFromParent = false;
            UTwist = 0f;
            UOffset = 0f;
            VOffset = 0f;
            IsUWindowed = false;
            IsVClamped = false;
            UWindowStart = 0f;
            UWindowEnd = 1f;
            VRangeStart = 0f;
            VRangeEnd = 1f;
            IsEnabled = true;
        }

        /// <summary>
        /// Reads one layer's block, the tokens between 50002 and 50003.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 50003)
            {
                switch (Token)
                {
                    case 50004:
                        UTiling = Reader.GetSingle();
                        break;

                    case 50005:
                        VTiling = Reader.GetSingle();
                        break;

                    case 50006:
                        IsUTilingAbsolute = Reader.GetBoolean();
                        break;

                    case 50007:
                        IsVTilingAbsolute = Reader.GetBoolean();
                        break;

                    case 50008:
                        UTwist = Reader.GetSingle();
                        break;

                    case 50009:
                        IsVContinuedFromParent = Reader.GetBoolean();
                        break;

                    case 50010:
                        VOffset = Reader.GetSingle();
                        break;

                    case 50011:
                        IsUWindowed = Reader.GetBoolean();
                        break;

                    case 50012:
                        IsVClamped = Reader.GetBoolean();
                        break;

                    case 50013:
                        UWindowStart = Reader.GetSingle();
                        break;

                    case 50014:
                        UWindowEnd = Reader.GetSingle();
                        break;

                    case 50015:
                        VRangeStart = Reader.GetSingle();
                        break;

                    case 50016:
                        VRangeEnd = Reader.GetSingle();
                        break;

                    case 50017:
                        UOffset = Reader.GetSingle();
                        break;

                    case 50018:
                        IsEnabled = Reader.GetBoolean();
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// The texture coordinates of a branch vertex on this layer (828702D0). AroundFraction is how far around the ring the vertex lies, SectionPosition how far along the branch;
        /// relative tiling counts U around the base circumference and V along the branch's length over the tree's size.
        /// </summary>
        public Vector2 GetTexcoord(float AroundFraction, float SectionPosition, float RollFraction, float BaseRadius, float LengthOverSize, bool IsTwistReversed)
        {
            float SectionTwist = UTwist;
            if (IsTwistReversed)
            {
                SectionTwist = -UTwist;
            }

            float VScale = VTiling;
            if (!IsVTilingAbsolute)
            {
                VScale = VTiling * LengthOverSize;
            }

            float UScale = UTiling;
            if (!IsUTilingAbsolute)
            {
                UScale = (BaseRadius * UTiling) * TwoPi;
            }

            float U;
            if (IsUWindowed)
            {
                U = GetWindowedU(AroundFraction, UScale);
            }
            else
            {
                U = UScale * AroundFraction + UOffset + SectionTwist * SectionPosition;
            }

            float VStart = 0f;
            if (IsVContinuedFromParent)
            {
                VStart = RollFraction;
            }

            float V = (VStart + SectionPosition) * VScale - VOffset;
            if (IsVClamped)
            {
                if (!(V >= 0f))
                {
                    V = 0f;
                }

                if (!(V <= 1f))
                {
                    V = 1f;
                }

                V = (VRangeEnd - VRangeStart) * V + VRangeStart;
            }

            return new Vector2(U, V);
        }

        /// <summary>
        /// U when the layer covers only a window around the branch: the window starts at UOffset quarter turns and spans one turn over UScale,
        /// shifted back when it would pass a full turn; vertices outside it take its edges, and the window maps to UWindowStart..UWindowEnd.
        /// </summary>
        private float GetWindowedU(float AroundFraction, float UScale)
        {
            float WindowStart = UOffset * WindowStartDegreesPerUnit;
            if (!(WindowStart >= 0f))
            {
                WindowStart = 0f;
            }

            while (WindowStart > FullTurnDegrees)
            {
                WindowStart = WindowStart - FullTurnDegrees;
            }

            while (WindowStart < 0f)
            {
                WindowStart = WindowStart + FullTurnDegrees;
            }

            float WindowSpan = 0f;
            if (UScale != 0f)
            {
                WindowSpan = FullTurnDegrees / UScale;
            }

            float WindowEnd = WindowSpan + WindowStart;
            float AroundDegrees = AroundFraction * FullTurnDegrees;
            if (!(WindowEnd <= FullTurnDegrees))
            {
                WindowEnd = FullTurnDegrees;
                WindowStart = FullTurnDegrees - WindowSpan;
            }

            if (!(AroundDegrees >= WindowStart))
            {
                AroundDegrees = WindowStart;
            }
            else if (!(AroundDegrees <= WindowEnd))
            {
                AroundDegrees = WindowEnd;
            }

            return ((AroundDegrees - WindowStart) / WindowSpan) * (UWindowEnd - UWindowStart) + UWindowStart;
        }
    }
}
