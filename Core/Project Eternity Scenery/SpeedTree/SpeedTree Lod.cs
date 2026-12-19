using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How SpeedTreeRT picks what a tree draws (GetLodValues, 82863F60) with the billboard drop the game turns on (825EEF38 sets 0x82FCCAB0):
    /// past the far end of the level range nothing but the billboards, then the branches and fronds by level count and faded in by alpha test
    /// over the first part of the range, and the leaves one level fading into the next. The game draws a part only when its level is not -1,
    /// with LODAlphaAdjustment = (84 - alpha test) / 255.
    /// </summary>
    public sealed class SpeedTreeLod
    {
        /// <summary>
        /// The alpha test value of a fully drawn part (tree +0x4C) and of a hidden one (0x8204BA14).
        /// </summary>
        public const float DrawnAlphaTest = 84f;
        public const float HiddenAlphaTest = 255f;

        private const int BlendedLodTransitionMode = 1;
        private const int PlainLeafLodTransitionMode = 3;
        private const float TransitionScale = 2f;
        private const float BillboardFadeScale = 1.5f;

        public readonly int TransitionMode;
        public readonly float FadeExponent;
        public readonly float BillboardTransition;
        public readonly int BranchLevelCount;
        public readonly int FrondLevelCount;
        public readonly int LeafLevelCount;

        /// <summary>
        /// The share of the range a fade takes (tree +0xD0), and for the leaves (tree +0xD8 and +0xE0) the share each level stays drawn alone
        /// and the share each level spans, its fade included (Compute, 8286AC58).
        /// </summary>
        public readonly float TransitionRange;
        public readonly float LeafHeldRange;
        public readonly float LeafLevelRange;

        public SpeedTreeLod(SpeedTreeGrowth Growth)
        {
            SpeedTreeDefinition Definition = Growth.Definition;
            TransitionMode = Definition.LodTransitionMode;
            FadeExponent = Definition.BillboardFadeExponent;
            BillboardTransition = Definition.BillboardTransition;
            BranchLevelCount = Growth.BranchGeometry.ListLod.Count;
            FrondLevelCount = Growth.FrondGeometry.Geometry.ListLod.Count;
            LeafLevelCount = Growth.LeafGeometry.ListLod.Count;
            TransitionRange = Definition.LodTransitionRange * TransitionScale;

            int LastLeafLevel = LeafLevelCount - 1;
            LeafHeldRange = 1f;
            if (LastLeafLevel != 0)
            {
                LeafHeldRange = (1f - Convert.ToSingle(LeafLevelCount) * TransitionRange) / Convert.ToSingle(LastLeafLevel);
            }

            LeafLevelRange = TransitionRange + LeafHeldRange;
        }

        /// <summary>
        /// The level of detail of a tree seen from the camera (ComputeLodLevel, 82878E20): one up to the near distance, zero from the far one,
        /// linear between, on the game's fast distance.
        /// </summary>
        public static float GetLevel(Vector3 TreePosition, Vector3 CameraPosition, float NearDistance, float FarDistance)
        {
            float Range = FarDistance - NearDistance;
            float OffsetX = TreePosition.X - CameraPosition.X;
            float OffsetY = TreePosition.Y - CameraPosition.Y;
            float OffsetZ = TreePosition.Z - CameraPosition.Z;
            float DistanceSquared = OffsetX * OffsetX + OffsetY * OffsetY + OffsetZ * OffsetZ;
            float Distance = SpeedTreeVector.GetApproximateSquareRoot(DistanceSquared);
            float Level = 1f - (Distance - NearDistance) / Range;
            if (Level > 1f)
            {
                Level = 1f;
            }
            else if (!(Level >= 0f))
            {
                Level = 0f;
            }

            return Level;
        }

        /// <summary>
        /// A level clamped between zero and one, as SetLodLevel (82863A00) keeps the component's LodLevelOverride.
        /// </summary>
        public static float GetClampedLevel(float Level)
        {
            if (Level >= 1f)
            {
                Level = 1f;
            }

            if (Level <= 0f)
            {
                Level = 0f;
            }

            return Level;
        }

        public SpeedTreeLodValues GetValues(float Level)
        {
            SpeedTreeLodValues Values = new SpeedTreeLodValues();
            float FadedRange = 1f - BillboardTransition;
            float BillboardRange = TransitionRange * FadedRange;
            SetBranchValues(Values, Level, BillboardRange);
            SetLeafValues(Values, Level, BillboardRange, FadedRange);
            return Values;
        }

        /// <summary>
        /// Branches and fronds: none past the far end, where the billboards are fully in; the first level from the near end; between, the level by count,
        /// faded in over the billboard range while the billboards fade out half again as fast.
        /// </summary>
        private void SetBranchValues(SpeedTreeLodValues Values, float Level, float BillboardRange)
        {
            if (!(Level > 0f))
            {
                Values.BillboardFade = 1f;
                Values.FrondLevel = SpeedTreeLodValues.NoLevel;
                Values.BranchLevel = SpeedTreeLodValues.NoLevel;
                return;
            }

            if (!(Level < 1f))
            {
                Values.FrondLevel = 0;
                Values.BranchLevel = 0;
                Values.FrondAlphaTest = DrawnAlphaTest;
                Values.BranchAlphaTest = DrawnAlphaTest;
                return;
            }

            float LevelsLeft = 1f - Level;
            Values.BranchLevel = Convert.ToInt32(Math.Truncate(Convert.ToSingle(BranchLevelCount) * LevelsLeft));
            Values.FrondLevel = Convert.ToInt32(Math.Truncate(Convert.ToSingle(FrondLevelCount) * LevelsLeft));
            if (!(Level < BillboardRange))
            {
                Values.FrondAlphaTest = DrawnAlphaTest;
                Values.BranchAlphaTest = DrawnAlphaTest;
                return;
            }

            float Share = Level / BillboardRange;
            float AlphaTest = GetFadedOutAlphaTest(Share);
            Values.FrondAlphaTest = AlphaTest;
            Values.BranchAlphaTest = AlphaTest;
            float BillboardFade = (1f - Share) * BillboardFadeScale;
            Values.BillboardFade = BillboardFade;
            if (BillboardFade > 1f)
            {
                Values.BillboardFade = 1f;
            }
        }

        /// <summary>
        /// Leaves: none past the far end; the first level from the near end; between, with blended transitions, the level the level falls in,
        /// held for LeafHeldRange then fading out while the next one fades in over TransitionRange.
        /// </summary>
        private void SetLeafValues(SpeedTreeLodValues Values, float Level, float BillboardRange, float FadedRange)
        {
            Values.SecondLeafLevel = SpeedTreeLodValues.NoLevel;
            if (!(Level > 0f))
            {
                Values.FirstLeafLevel = SpeedTreeLodValues.NoLevel;
                Values.FirstLeafAlphaTest = HiddenAlphaTest;
                return;
            }

            Values.FirstLeafAlphaTest = DrawnAlphaTest;
            if (!(Level < 1f))
            {
                Values.FirstLeafLevel = 0;
                return;
            }

            if (TransitionMode == PlainLeafLodTransitionMode)
            {
                Values.FirstLeafLevel = 0;
                return;
            }

            if (TransitionMode != BlendedLodTransitionMode)
            {
                Values.FirstLeafLevel = Convert.ToInt32(Math.Truncate(Convert.ToSingle(LeafLevelCount) * (1f - Level)));
                return;
            }

            Values.SecondLeafAlphaTest = HiddenAlphaTest;
            if (Level < BillboardRange)
            {
                float AlphaTest = GetFadedOutAlphaTest(Level / BillboardRange);
                Values.FirstLeafAlphaTest = AlphaTest;
                Values.FirstLeafLevel = LeafLevelCount - 1;
                if (AlphaTest == HiddenAlphaTest)
                {
                    Values.FirstLeafLevel = SpeedTreeLodValues.NoLevel;
                }

                return;
            }

            float LeafLevel = Level - TransitionRange;
            int PassedLevels = Convert.ToInt32(Math.Truncate(LeafLevel / LeafLevelRange));
            int DrawnLevel = LeafLevelCount - PassedLevels - 1;
            float LevelOffset = LeafLevel - Convert.ToSingle(PassedLevels) * LeafLevelRange;
            if (DrawnLevel <= 0)
            {
                DrawnLevel = 0;
            }

            Values.FirstLeafLevel = DrawnLevel;
            if (LevelOffset < LeafHeldRange)
            {
                return;
            }

            float TransitionShare = (LevelOffset - LeafHeldRange) / TransitionRange;
            Values.SecondLeafAlphaTest = DrawnAlphaTest;
            if (TransitionShare > BillboardTransition)
            {
                Values.SecondLeafAlphaTest = GetFadedInAlphaTest((TransitionShare - BillboardTransition) / FadedRange);
            }

            Values.FirstLeafAlphaTest = DrawnAlphaTest;
            if (TransitionShare < FadedRange)
            {
                Values.FirstLeafAlphaTest = GetFadedOutAlphaTest(TransitionShare / FadedRange);
            }

            Values.SecondLeafLevel = DrawnLevel;
            Values.FirstLeafLevel = DrawnLevel - 1;
        }

        /// <summary>
        /// The alpha test value at a share of a fade toward drawn (82863D58 with its flag set): hidden at zero, drawn at one, along the fade exponent.
        /// </summary>
        private float GetFadedOutAlphaTest(float Share)
        {
            float Curve = Convert.ToSingle(Math.Pow(1f - Share, FadeExponent));
            return Curve * (HiddenAlphaTest - DrawnAlphaTest) + DrawnAlphaTest;
        }

        /// <summary>
        /// The alpha test value at a share of a fade toward hidden (82863D58 with its flag clear): drawn at zero, hidden at one.
        /// </summary>
        private float GetFadedInAlphaTest(float Share)
        {
            float Curve = Convert.ToSingle(Math.Pow(Share, FadeExponent));
            return Curve * (HiddenAlphaTest - DrawnAlphaTest) + DrawnAlphaTest;
        }
    }
}
