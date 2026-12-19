using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One branch of a grown tree, from the trunk to the twigs that carry the leaves, as SpeedTreeRT's CBranch::Compute (828761E0) grows it:
    /// a chain of sections bent by gravity, disturbance and twist, with its children placed along it.
    /// </summary>
    public sealed class SpeedTreeBranch
    {
        public const int FrondType = 0;
        public const int BranchType = 1;
        public const int NoneType = 2;

        private const float DegreesPerRadian = 57.29578f;
        private const float ParentRadiusRatio = 0.85f;
        private const float FirstChildMinimumRatio = 0.85f;
        private const float FirstChildMaximumRatio = 0.95f;
        private const float GravityFactorPerDegree = 0.011111111f;
        private const float MinimumLodSideCount = 3f;
        private const float TwoPi = 6.2831855f;
        private const float HalfPi = 1.5707964f;
        private const double NormalBlendCurveExponent = 0.5;
        private const int RandomTableSize = 1000;
        private const float LastLodLimit = -1f;

        public readonly SpeedTreeBranch Parent;
        public float PositionOnParent;
        public readonly List<SpeedTreeSection> ListSection;
        public int SideCount;
        public int FirstVertexIndex;
        public float RadiusLengthSum;
        public float LodKey;
        public readonly List<SpeedTreeFlare> ListFlare;
        public readonly List<SpeedTreeBranchChild> ListChild;

        public SpeedTreeBranch(SpeedTreeBranch Parent)
        {
            this.Parent = Parent;
            FirstVertexIndex = -1;
            ListSection = new List<SpeedTreeSection>();
            ListFlare = new List<SpeedTreeFlare>();
            ListChild = new List<SpeedTreeBranchChild>();
        }

        /// <summary>
        /// Grows the branch and, through its children, everything above it. Returns the branch's type: a branch, a frond, or none when it is not grown.
        /// StartMatrix is the parent's frame at the start and RollAxisSource the direction, in that frame, the branch is rolled around.
        /// </summary>
        public int Compute(SpeedTreeGrowth Growth, float Size, float ParentPosition, float PrimaryWindWeight, float SecondaryWindWeight, float ParentRadius, int Seed, int Level,
            Vector3 StartPosition, SpeedTreeMatrix3 StartMatrix, Vector3 RollAxisSource, int PrimaryWindIndex, int SecondaryWindIndex, bool IsExtraChild)
        {
            SpeedTreeDefinition Definition = Growth.Definition;
            SpeedTreeRandom Random = Growth.Random;
            Growth.LeafRotationCounter = 0;
            int GrownType = BranchType;
            if (Level >= Definition.Frond.FrondLevel)
            {
                GrownType = GetFrondType(Definition.Frond, ParentPosition);
            }

            if (GrownType == FrondType && IsExtraChild)
            {
                GrownType = BranchType;
            }

            if (GrownType == NoneType)
            {
                return NoneType;
            }

            if (Level == Definition.WindLevel)
            {
                PrimaryWindIndex = Growth.WindIndexCounter;
                ++Growth.WindIndexCounter;
            }

            if (Level == Definition.WindLevel + 1)
            {
                SecondaryWindIndex = Growth.WindIndexCounter;
                ++Growth.WindIndexCounter;
            }

            if (Level == 0)
            {
                Growth.FillLeafTextureChoices();
            }

            SpeedTreeBranchLevel Info = Definition.ExtraLevel;
            if (!IsExtraChild)
            {
                Info = Definition.ListBranchLevel[Level];
            }

            bool IsGeometry = GrownType == BranchType && Level >= Definition.FirstGeometryLevel;
            if (IsGeometry)
            {
                FirstVertexIndex = Growth.BranchGeometry.ListPosition.Count;
            }

            PositionOnParent = ParentPosition;
            if (GrownType == BranchType)
            {
                CreateFlares(Growth.CrtRandom, Info);
            }

            float Length = Info.Length.Evaluate(ParentPosition, false, Random) * Size;
            float Roll = Random.GetUniform(-180f, 180f);
            float StartAngle = Info.StartAngle.Evaluate(ParentPosition, false, Random);
            float Gravity = Info.Gravity.Evaluate(ParentPosition, false, Random);
            float Radius = Info.Radius.Evaluate(ParentPosition, false, Random) * Size;
            if (!(Radius >= 0f))
            {
                Radius = -Radius;
            }

            float Flexibility = Info.Flexibility.Evaluate(ParentPosition, false, Random);
            SideCount = Info.RadialSegmentCount & 0xFFFF;
            float ParentRadiusLimit = ParentRadius * ParentRadiusRatio;
            float RollFraction = (Roll + 180f) / 360f + ParentPosition;
            float MaximumRadius = Info.Radius.Maximum * Size;
            if (Level > Definition.FirstGeometryLevel && ParentRadius > 0f && ParentRadiusLimit < MaximumRadius)
            {
                MaximumRadius = ParentRadiusLimit;
            }

            if (Radius > MaximumRadius)
            {
                Radius = MaximumRadius;
            }

            float BaseRadius = Info.RadiusProfile.Evaluate(0f, false, Random) * Radius;
            int SectionCount = Info.LengthSegmentCount + 1;
            if (GrownType == FrondType && Definition.Frond.IsSegmentCountOverridden)
            {
                SectionCount = Definition.Frond.SegmentCount + 1;
            }
            else
            {
                SectionCount = GetReducedSectionCount(Info, Size, Length, SectionCount);
                SideCount = GetReducedSideCount(Info, Size, Radius);
            }

            if (SectionCount < 2)
            {
                return GrownType;
            }

            for (int S = 0; S < SectionCount; ++S)
            {
                ListSection.Add(new SpeedTreeSection());
            }

            bool IsTwistReversed = false;
            if (!Info.IsTwistAlwaysForward)
            {
                int RollDegrees = Convert.ToInt32(Math.Truncate(Roll));
                IsTwistReversed = RollDegrees % 2 == 0;
            }

            SpeedTreeSection RootSection = ListSection[0];
            RootSection.Position = StartPosition;
            bool IsAboveGround = StartPosition.Z >= Definition.GroundHeight;
            float DisturbanceYaw = Info.Disturbance.GetVarianceOffset(0f, Random);
            float DisturbancePitch = Info.Disturbance.GetVarianceOffset(0f, Random);
            Vector3 RollAxis = StartMatrix.TransformColumn(RollAxisSource);
            SpeedTreeMatrix3 Frame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateAxisRotation(Roll, RollAxis), StartMatrix);
            Frame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreatePitchYawRotation(DisturbancePitch + StartAngle, DisturbanceYaw), Frame);
            RootSection.Direction = Frame.TransformRow(Vector3.UnitX);
            RootSection.Radius = Info.RadiusProfile.Evaluate(0f, true, Random) * Radius;
            float RootFlexibility = Info.FlexibilityProfile.Evaluate(0f, false, Random) * Flexibility;
            Frame = BendByGravity(Frame, RootSection.Direction, Info, 0f, Gravity, Random);
            Frame = Twist(Frame, Info, 0f, IsTwistReversed);
            RootSection.Matrix = Frame;
            RootSection.Direction = Frame.TransformRow(Vector3.UnitX);
            RootSection.SnappedChildCount = 0;
            SetWindWeights(RootSection, Definition, 0f, RootFlexibility, Level, PrimaryWindWeight, SecondaryWindWeight);
            int RingSideCount = GetLodSideCount(Info, 0f);
            if (GrownType == BranchType)
            {
                if (IsGeometry)
                {
                    CreateRing(Growth, Info, RootSection, RingSideCount, 0f, RollFraction, MaximumRadius, Size, RootSection.Radius, Length, PrimaryWindIndex, SecondaryWindIndex, IsTwistReversed);
                }
            }
            else
            {
                Growth.StartFrond(SectionCount);
                Growth.AddFrondSection(RootSection, PrimaryWindIndex, SecondaryWindIndex);
            }

            float Distance = 0f;
            RootSection.Distance = 0f;
            SpeedTreeSection PreviousSection = RootSection;
            for (int S = 1; S < SectionCount; ++S)
            {
                SpeedTreeSection ActiveSection = ListSection[S];
                float LinearPosition = Convert.ToSingle(S) / Convert.ToSingle(SectionCount - 1);
                float SectionPosition = Convert.ToSingle(Math.Pow(LinearPosition, Info.SectionDistributionExponent));
                float Increment = SectionPosition * Length - Distance;
                RingSideCount = GetLodSideCount(Info, SectionPosition);
                ActiveSection.Radius = Info.RadiusProfile.Evaluate(SectionPosition, true, Random) * Radius;
                float SectionFlexibility = Info.FlexibilityProfile.Evaluate(SectionPosition, false, Random) * Flexibility;
                SpeedTreeMatrix3 SectionFrame = PreviousSection.Matrix;
                ActiveSection.Direction = SectionFrame.TransformRow(Vector3.UnitX);
                SectionFrame = BendByGravity(SectionFrame, ActiveSection.Direction, Info, SectionPosition, Gravity, Random);
                float SectionYaw = Info.Disturbance.GetVarianceOffset(SectionPosition, Random);
                float SectionPitch = Info.Disturbance.GetVarianceOffset(SectionPosition, Random);
                SectionFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreatePitchYawRotation(SectionPitch, SectionYaw), SectionFrame);
                SectionFrame = Twist(SectionFrame, Info, SectionPosition, IsTwistReversed);
                ActiveSection.Matrix = SectionFrame;
                ActiveSection.Direction = SectionFrame.TransformRow(Vector3.UnitX);
                Vector3 SectionStart = PreviousSection.Position + PreviousSection.Direction * Increment;
                if (Definition.IsGroundClampEnabled && IsAboveGround && Level >= Definition.GroundClampFirstLevel && SectionStart.Z <= PreviousSection.Position.Z)
                {
                    float ClampWeight = Convert.ToSingle(Math.Pow(LinearPosition, Definition.GroundClampExponent));
                    if (SectionStart.Z < Definition.GroundHeight)
                    {
                        SectionStart.Z = (SectionStart.Z - Definition.GroundHeight) * (ClampWeight * Definition.GroundClampScale) + Definition.GroundHeight;
                    }
                }

                ActiveSection.Position = SectionStart;
                if (SectionStart.Z >= Definition.GroundHeight)
                {
                    IsAboveGround = true;
                }

                ActiveSection.SnappedChildCount = 0;
                SetWindWeights(ActiveSection, Definition, SectionPosition, SectionFlexibility, Level, PrimaryWindWeight, SecondaryWindWeight);
                if (GrownType == BranchType)
                {
                    if (IsGeometry)
                    {
                        CreateRing(Growth, Info, ActiveSection, RingSideCount, SectionPosition, RollFraction, MaximumRadius, Size, RootSection.Radius, Length, PrimaryWindIndex, SecondaryWindIndex,
                            IsTwistReversed);
                    }
                }
                else
                {
                    Growth.AddFrondSection(ActiveSection, PrimaryWindIndex, SecondaryWindIndex);
                }

                Distance = Distance + Increment;
                ActiveSection.Distance = Distance;
                PreviousSection = ActiveSection;
            }

            if (IsGeometry)
            {
                ComputeNormals(Growth.BranchGeometry, Info, ParentPosition);
            }

            if (GrownType == FrondType)
            {
                Growth.FinishFrond(BaseRadius);
            }

            GrowChildren(Growth, Info, Size, Length, Seed, Level, PrimaryWindIndex, SecondaryWindIndex, IsExtraChild);
            ComputeRadiusLengthSum();
            return GrownType;
        }

        /// <summary>
        /// The ring of vertices around a section (828710A8): RingSideCount sides and a last vertex on the first one's position to close the texture seam.
        /// Each vertex gets its texture layers, binormal and tangent, a position pushed out by the flares, the roughness and a random jitter from the table,
        /// and the section's wind. The normals come later from the finished rings (82870668).
        /// </summary>
        private void CreateRing(SpeedTreeGrowth Growth, SpeedTreeBranchLevel Info, SpeedTreeSection ActiveSection, int RingSideCount, float SectionPosition, float RollFraction,
            float MaximumRadius, float Size, float BaseRadius, float Length, int PrimaryWindIndex, int SecondaryWindIndex, bool IsTwistReversed)
        {
            SpeedTreeIndexedGeometry Geometry = Growth.BranchGeometry;
            ActiveSection.SideCount = RingSideCount;
            Vector3 FirstPosition = ActiveSection.Position;
            float AroundStep = 1f / Convert.ToSingle(RingSideCount);
            float RoughnessProfileValue = Info.RoughnessProfile.GetValue(SectionPosition);
            float LengthOverSize = Length / Size;
            float AroundFraction = 0f;
            for (int V = 0; V <= RingSideCount; ++V)
            {
                float AroundAngle = TwoPi * AroundFraction;
                for (int L = 0; L < SpeedTreeIndexedGeometry.TextureLayerCount; ++L)
                {
                    Vector2 LayerTexcoord = Info.ListTextureLayer[L].GetTexcoord(AroundFraction, SectionPosition, RollFraction, BaseRadius, LengthOverSize, IsTwistReversed);
                    if (L == 0)
                    {
                        Geometry.SetBaseTexcoord(LayerTexcoord, 0);
                    }
                    else
                    {
                        Geometry.AddTexcoord(L, LayerTexcoord);
                    }
                }

                Vector3 Outward = GetRingDirection(ActiveSection.Matrix, AroundAngle);
                Vector3 Binormal = GetRingDirection(ActiveSection.Matrix, HalfPi + AroundAngle);
                Geometry.AddBinormal(Binormal);
                Geometry.AddTangent(SpeedTreeVector.Cross(Outward, Binormal));
                if (V == RingSideCount)
                {
                    Geometry.AddPosition(FirstPosition);
                }
                else
                {
                    Vector3 VertexPosition = GetRingVertexPosition(Growth, Info, ActiveSection, Outward, AroundAngle, SectionPosition, MaximumRadius, Size, RoughnessProfileValue);
                    Geometry.AddPosition(VertexPosition);
                    if (V == 0)
                    {
                        FirstPosition = VertexPosition;
                    }
                }

                Geometry.AddPrimaryWind(ActiveSection.PrimaryWindWeight, PrimaryWindIndex);
                Geometry.AddSecondaryWind(ActiveSection.SecondaryWindWeight, SecondaryWindIndex);
                ++Geometry.VertexCursor;
                AroundFraction = AroundStep + AroundFraction;
            }
        }

        /// <summary>
        /// The direction AroundAngle radians around the section, in the plane of its frame's second and third rows.
        /// </summary>
        private static Vector3 GetRingDirection(SpeedTreeMatrix3 SectionMatrix, float AroundAngle)
        {
            float Cosine = Convert.ToSingle(Math.Cos(AroundAngle));
            float Sine = Convert.ToSingle(Math.Sin(AroundAngle));
            float X = SectionMatrix.M31 * Sine + SectionMatrix.M21 * Cosine;
            float Y = SectionMatrix.M32 * Sine + SectionMatrix.M22 * Cosine;
            float Z = Sine * SectionMatrix.M33 + Cosine * SectionMatrix.M23;
            return new Vector3(X, Y, Z);
        }

        /// <summary>
        /// Where a ring vertex sits: the section's radius waved by the level's roughness and capped at the branch's largest radius, plus a jitter
        /// from the next entry of the random table, pushed further out by the flares.
        /// </summary>
        private Vector3 GetRingVertexPosition(SpeedTreeGrowth Growth, SpeedTreeBranchLevel Info, SpeedTreeSection ActiveSection, Vector3 Outward, float AroundAngle, float SectionPosition,
            float MaximumRadius, float Size, float RoughnessProfileValue)
        {
            float FlareScale = 0f;
            foreach (SpeedTreeFlare ActiveFlare in ListFlare)
            {
                FlareScale = ActiveFlare.GetPush(AroundAngle, SectionPosition) + FlareScale;
            }

            FlareScale = FlareScale + 1f;
            float SectionRadius = ActiveSection.Radius;
            float RadiusFraction = SectionRadius / MaximumRadius;
            float LengthWave = Convert.ToSingle(Math.Sin(Info.RoughnessLengthFrequency * SectionPosition));
            float SectionWave = Convert.ToSingle(Math.Sin(Info.RoughnessRadialFrequency * SectionPosition));
            float AroundWave = Convert.ToSingle(Math.Cos(Info.RoughnessRadialFrequency * AroundAngle));
            float RoughRadius = (((((Info.Roughness * RadiusFraction) * Size) * RoughnessProfileValue) * LengthWave) * SectionWave) * AroundWave + SectionRadius;
            if (!(RoughRadius <= MaximumRadius))
            {
                RoughRadius = MaximumRadius;
            }

            int TableIndex = Growth.RingTableCounter % RandomTableSize;
            ++Growth.RingTableCounter;
            float Jitter = (Growth.ArrayRandomTable[TableIndex] - 0.5f) * 2f;
            float VertexRadius = ((((Jitter * Info.RandomRoughness) * Size) * RadiusFraction) * RoughnessProfileValue) + RoughRadius;
            Vector3 Offset = Outward * VertexRadius;
            if (FlareScale != 1f)
            {
                return Offset * FlareScale + ActiveSection.Position;
            }

            return ActiveSection.Position + Offset;
        }

        /// <summary>
        /// Adds the branch's strip to level of detail Lod (828743F0) when the branch has geometry: each pair of neighboring rings is stitched with as many vertex pairs
        /// as the larger ring has vertices, each ring stepping through its own vertices in proportion, rounded, and every stretch ends by repeating its next to last index twice.
        /// Its vertices are then marked as drawn down to that level. The strips the branch made while growing (82876FDC) are replaced by these.
        /// </summary>
        public void CreateLodStrip(SpeedTreeIndexedGeometry Geometry, int Lod)
        {
            if (ListSection.Count < 2 || FirstVertexIndex == -1)
            {
                return;
            }

            List<int> ListNewStripIndex = new List<int>();
            int RingStart = 0;
            for (int S = 0; S < ListSection.Count - 1; ++S)
            {
                int LowVertexCount = ListSection[S].SideCount + 1;
                int HighVertexCount = ListSection[S + 1].SideCount + 1;
                int PairCount = HighVertexCount;
                if (LowVertexCount > HighVertexCount)
                {
                    PairCount = LowVertexCount;
                }

                if (PairCount > 0)
                {
                    float LastPair = Convert.ToSingle(PairCount) - 1f;
                    float LowLastVertex = Convert.ToSingle(LowVertexCount - 1);
                    float HighLastVertex = Convert.ToSingle(HighVertexCount - 1);
                    for (int P = 0; P < PairCount; ++P)
                    {
                        float PairFraction = Convert.ToSingle(P) / LastPair;
                        int LowVertex = Convert.ToInt32(Math.Truncate(LowLastVertex * PairFraction + 0.5f));
                        int HighVertex = Convert.ToInt32(Math.Truncate(HighLastVertex * PairFraction + 0.5f));
                        ListNewStripIndex.Add((FirstVertexIndex + HighVertex + LowVertexCount + RingStart) & 0xFFFF);
                        ListNewStripIndex.Add((FirstVertexIndex + LowVertex + RingStart) & 0xFFFF);
                    }
                }

                int StretchEndIndex = ListNewStripIndex[ListNewStripIndex.Count - 2];
                ListNewStripIndex.Add(StretchEndIndex);
                ListNewStripIndex.Add(StretchEndIndex);
                RingStart = RingStart + LowVertexCount;
            }

            Geometry.AddStrip(Lod, ListNewStripIndex);
            float LodLimit = LastLodLimit;
            if (Lod != Geometry.ListLod.Count - 1)
            {
                LodLimit = 1f - Convert.ToSingle(Lod + 1) / Convert.ToSingle(Geometry.ListLod.Count);
            }

            foreach (int VertexIndex in ListNewStripIndex)
            {
                Geometry.ListLodLimit[VertexIndex] = LodLimit;
            }
        }

        /// <summary>
        /// Adds this branch, then its children and theirs in order, to ListBranch (82874CE0).
        /// </summary>
        public void AddBranchesInOrder(List<SpeedTreeBranch> ListBranch)
        {
            ListBranch.Add(this);
            foreach (SpeedTreeBranchChild ActiveChild in ListChild)
            {
                ActiveChild.Branch.AddBranchesInOrder(ListBranch);
            }
        }

        /// <summary>
        /// The normals of the branch's vertices (82870668): the cross product of the direction around the ring and the direction along the branch
        /// between the neighboring rings, blended from the section's direction by the level's normal blend profiles.
        /// </summary>
        private void ComputeNormals(SpeedTreeIndexedGeometry Geometry, SpeedTreeBranchLevel Info, float ParentPosition)
        {
            float NormalBlendStart = Info.NormalBlendStartProfile.GetValue(ParentPosition);
            int RingStart = 0;
            for (int S = 0; S < ListSection.Count; ++S)
            {
                SpeedTreeSection ActiveSection = ListSection[S];
                int RingSideCount = ActiveSection.SideCount;
                float NormalBlendRest = 1f - NormalBlendStart;
                float SideCountValue = Convert.ToSingle(RingSideCount);
                float SectionIndexValue = Convert.ToSingle(S);
                for (int V = 0; V <= RingSideCount; ++V)
                {
                    int AroundLowIndex = V + RingStart - 1;
                    if (V == 0)
                    {
                        AroundLowIndex = RingSideCount + RingStart - 1;
                    }

                    int AroundHighIndex = RingStart + 1 + V;
                    if (V == RingSideCount)
                    {
                        AroundHighIndex = RingStart + 1;
                    }

                    Vector3 AroundDirection = GetVertexDirection(Geometry, AroundLowIndex, AroundHighIndex);
                    float AroundFraction = Convert.ToSingle(V) / SideCountValue;
                    int AlongLowIndex = V + RingStart;
                    if (S > 0)
                    {
                        int LowSideCount = ListSection[S - 1].SideCount;
                        AlongLowIndex = Convert.ToInt32(Math.Truncate(Convert.ToSingle(LowSideCount) * AroundFraction)) - LowSideCount + RingStart - 1;
                    }

                    int AlongHighIndex = V + RingStart;
                    if (S < ListSection.Count - 1)
                    {
                        int HighSideCount = ListSection[S + 1].SideCount;
                        AlongHighIndex = Convert.ToInt32(Math.Truncate(Convert.ToSingle(HighSideCount) * AroundFraction)) + RingSideCount + RingStart + 1;
                    }

                    Vector3 AlongDirection = GetVertexDirection(Geometry, AlongLowIndex, AlongHighIndex);
                    Vector3 SurfaceNormal = SpeedTreeVector.Cross(AroundDirection, AlongDirection);
                    if (SurfaceNormal.X == 0f && SurfaceNormal.Y == 0f && SurfaceNormal.Z == 0f)
                    {
                        SurfaceNormal = ActiveSection.Direction;
                    }

                    float SectionFraction = SectionIndexValue / (Convert.ToSingle(ListSection.Count) - 1f);
                    float NormalBlendProfileValue = Info.NormalBlendProfile.GetValue(SectionFraction);
                    float NormalBlendCurve = Convert.ToSingle(Math.Pow(SectionFraction, NormalBlendCurveExponent));
                    float NormalBlend = (NormalBlendRest * NormalBlendCurve + NormalBlendStart) * NormalBlendProfileValue;
                    Vector3 BlendedNormal = ActiveSection.Direction + (SurfaceNormal - ActiveSection.Direction) * NormalBlend;
                    Geometry.AddNormal(SpeedTreeVector.Normalize(BlendedNormal));
                }

                RingStart = RingSideCount + RingStart + 1;
            }
        }

        /// <summary>
        /// The unit direction from one of the branch's vertices to another, both counted from its first vertex.
        /// </summary>
        private Vector3 GetVertexDirection(SpeedTreeIndexedGeometry Geometry, int FromIndex, int ToIndex)
        {
            Vector3 From = Geometry.ListPosition[FirstVertexIndex + FromIndex];
            Vector3 To = Geometry.ListPosition[FirstVertexIndex + ToIndex];
            return SpeedTreeVector.Normalize(To - From);
        }

        /// <summary>
        /// Places the children along the branch (828761E0, from 82877258): branches of the next level, extra children of the extra level,
        /// or leaves when the next level is the last one. Children that grow as fronds are kept by the frond engine only.
        /// </summary>
        private void GrowChildren(SpeedTreeGrowth Growth, SpeedTreeBranchLevel Info, float Size, float Length, int Seed, int Level, int PrimaryWindIndex, int SecondaryWindIndex, bool IsExtraChild)
        {
            SpeedTreeDefinition Definition = Growth.Definition;
            SpeedTreeRandom Random = Growth.Random;
            int ChildLevel = Level + 1;
            int RegularChildCount = Convert.ToInt32(Math.Truncate((Info.ChildFrequency / Size) * Length));
            int ChildCount = RegularChildCount;
            if (ChildLevel == Definition.ExtraLevelIndex)
            {
                ChildCount = Convert.ToInt32(Math.Truncate((Definition.ExtraChildFrequency / Size) * Length)) + RegularChildCount;
            }

            int ChildSeed = Seed;
            if (IsExtraChild)
            {
                ChildCount = 0;
            }

            bool IsLeafLevel = ChildLevel >= Definition.ListBranchLevel.Count - 1;
            float PositionMinimum = Info.ChildPositionMinimum;
            float PositionMaximum = Info.ChildPositionMaximum;
            for (int C = 0; C < ChildCount; ++C)
            {
                bool IsExtraPosition = C >= RegularChildCount;
                if (C == RegularChildCount)
                {
                    Random.Reseed(Seed);
                }
                else if (!IsLeafLevel && C < RegularChildCount)
                {
                    ChildSeed += 3;
                    Random.Reseed(ChildSeed);
                }

                float ChildPosition;
                if (!IsLeafLevel && C == 0 && ChildLevel > Definition.FirstGeometryLevel && !IsExtraPosition)
                {
                    float PositionRange = PositionMaximum - PositionMinimum;
                    ChildPosition = Random.GetUniform(PositionRange * FirstChildMinimumRatio + PositionMinimum, PositionRange * FirstChildMaximumRatio + PositionMinimum);
                }
                else if (IsExtraPosition)
                {
                    ChildPosition = Random.GetUniform(Definition.ExtraChildPositionMinimum, Definition.ExtraChildPositionMaximum);
                }
                else
                {
                    ChildPosition = Random.GetUniform(PositionMinimum, PositionMaximum);
                }

                if (!IsExtraPosition)
                {
                    float ProbabilityPosition = (ChildPosition - PositionMinimum) / (PositionMaximum - PositionMinimum);
                    if (!(ProbabilityPosition >= 0f))
                    {
                        ProbabilityPosition = 0f;
                    }
                    else if (ProbabilityPosition > 1f)
                    {
                        ProbabilityPosition = 1f;
                    }

                    float Probability = Info.ChildProbabilityProfile.GetValue(ProbabilityPosition);
                    if (Probability != 1f)
                    {
                        int TableIndex = Growth.ChildProbabilityCounter % RandomTableSize;
                        ++Growth.ChildProbabilityCounter;
                        if (Growth.ArrayRandomTable[TableIndex] > Probability)
                        {
                            continue;
                        }
                    }

                    if (!IsLeafLevel && Info.IsChildPositionSnapped)
                    {
                        float SnapDraw = Random.GetUniform(0f, 1f);
                        if (SnapDraw <= Info.ChildSnapProbability)
                        {
                            ChildPosition = GetSnappedPosition(ChildPosition, Length, Info.ChildSnapMinimumAngle, Info.ChildSnapLimitPerSection);
                            if (ChildPosition < PositionMinimum || !(ChildPosition <= PositionMaximum))
                            {
                                continue;
                            }
                        }
                    }
                }

                if (IsPruned(ChildPosition, Info.ChildPruningPosition, Info.ChildPruningDepth))
                {
                    continue;
                }

                int SectionIndex;
                float SectionFraction;
                GetSectionAt(ChildPosition * Length, out SectionIndex, out SectionFraction);
                SpeedTreeSection LowSection = ListSection[SectionIndex];
                SpeedTreeSection HighSection = ListSection[SectionIndex + 1];
                float ChildPrimaryWindWeight = (HighSection.PrimaryWindWeight - LowSection.PrimaryWindWeight) * SectionFraction + LowSection.PrimaryWindWeight;
                float ChildSecondaryWindWeight = (HighSection.SecondaryWindWeight - LowSection.SecondaryWindWeight) * SectionFraction + LowSection.SecondaryWindWeight;
                if (!IsLeafLevel && !IsExtraPosition)
                {
                    Random.Reseed(ChildSeed);
                    Random.GetUniform(0f, 100f);
                }

                Vector3 ChildStart = LowSection.Position + (HighSection.Position - LowSection.Position) * SectionFraction;
                float ChildParentPosition = 1f;
                if (!IsExtraPosition)
                {
                    if (PositionMaximum != PositionMinimum)
                    {
                        ChildParentPosition = (ChildPosition - PositionMinimum) / (PositionMaximum - PositionMinimum);
                    }
                }
                else if (Definition.ExtraChildPositionMaximum != Definition.ExtraChildPositionMinimum)
                {
                    ChildParentPosition = (ChildPosition - Definition.ExtraChildPositionMinimum) / (Definition.ExtraChildPositionMaximum - Definition.ExtraChildPositionMinimum);
                }

                if (IsLeafLevel)
                {
                    Growth.AddLeaf(this, ChildLevel, Size, ChildParentPosition, ChildPrimaryWindWeight, ChildSecondaryWindWeight, ChildStart, LowSection, PrimaryWindIndex, SecondaryWindIndex);
                    continue;
                }

                float ChildRadius = (HighSection.Radius - LowSection.Radius) * SectionFraction + LowSection.Radius;
                SpeedTreeBranch Child = new SpeedTreeBranch(this);
                int ChildType;
                if (ChildLevel == Definition.FirstGeometryLevel)
                {
                    ChildType = Child.Compute(Growth, Size, ChildParentPosition, ChildPrimaryWindWeight, ChildSecondaryWindWeight, ChildRadius, ChildSeed, ChildLevel,
                        ChildStart, SpeedTreeMatrix3.Identity, Vector3.UnitZ, PrimaryWindIndex, SecondaryWindIndex, false);
                }
                else
                {
                    ChildType = Child.Compute(Growth, Size, ChildParentPosition, ChildPrimaryWindWeight, ChildSecondaryWindWeight, ChildRadius, ChildSeed, ChildLevel,
                        ChildStart, LowSection.Matrix, LowSection.Direction, PrimaryWindIndex, SecondaryWindIndex, IsExtraPosition);
                }

                if (Definition.Frond.IsEnabled && ChildType != BranchType)
                {
                    continue;
                }

                ListChild.Add(new SpeedTreeBranchChild(SectionIndex, SectionFraction, Child));
            }

            if (IsLeafLevel)
            {
                Growth.ListBranchLeaf.Clear();
            }
        }

        /// <summary>
        /// Fewer sections for shorter branches when the level's length segment reduction is not 1: the count goes from all of them for the longest branch
        /// down to the reduced share for the shortest, never below 2.
        /// </summary>
        private static int GetReducedSectionCount(SpeedTreeBranchLevel Info, float Size, float Length, int SectionCount)
        {
            if (Info.LengthSegmentReduction == 1f)
            {
                return SectionCount;
            }

            float ShortestLength = Info.Length.Minimum * Size;
            float LongestLength = Info.Length.Maximum * Size;
            if (!(ShortestLength < LongestLength))
            {
                return SectionCount;
            }

            float LengthFraction = GetClampedFraction((Length - ShortestLength) / (LongestLength - ShortestLength));
            float FullCount = Convert.ToSingle(SectionCount);
            float ReducedCount = FullCount * Info.LengthSegmentReduction;
            int ReducedSectionCount = Convert.ToInt32(Math.Truncate((FullCount - ReducedCount) * LengthFraction + ReducedCount));
            if (ReducedSectionCount < 2)
            {
                return 2;
            }

            return ReducedSectionCount;
        }

        /// <summary>
        /// Fewer sides for thinner branches when the level's radial segment reduction is not 1, never below 3.
        /// </summary>
        private int GetReducedSideCount(SpeedTreeBranchLevel Info, float Size, float Radius)
        {
            if (Info.RadialSegmentReduction == 1f)
            {
                return SideCount;
            }

            float ThinnestRadius = Info.Radius.Minimum * Size;
            float ThickestRadius = Info.Radius.Maximum * Size;
            if (!(ThinnestRadius < ThickestRadius))
            {
                return SideCount;
            }

            float RadiusFraction = GetClampedFraction((Radius - ThinnestRadius) / (ThickestRadius - ThinnestRadius));
            float FullCount = Convert.ToSingle(SideCount);
            float ReducedCount = FullCount * Info.RadialSegmentReduction;
            int ReducedSideCount = Convert.ToInt32(Math.Truncate((FullCount - ReducedCount) * RadiusFraction + ReducedCount));
            if (ReducedSideCount < 3)
            {
                return 3;
            }

            return ReducedSideCount & 0xFFFF;
        }

        private static float GetClampedFraction(float Fraction)
        {
            if (!(Fraction >= 0f))
            {
                return 0f;
            }

            if (Fraction > 1f)
            {
                return 1f;
            }

            return Fraction;
        }

        /// <summary>
        /// The number of sides of the ring at SectionPosition: between 3 and the branch's side count, by the level's radial segment profile.
        /// </summary>
        private int GetLodSideCount(SpeedTreeBranchLevel Info, float SectionPosition)
        {
            float SideFraction = Info.RadialSegmentProfile.GetValue(SectionPosition);
            if (SideFraction > 1f)
            {
                SideFraction = 1f;
            }
            else if (SideFraction < 0f)
            {
                SideFraction = 0f;
            }

            float LodSideCount = (Convert.ToSingle(SideCount) - MinimumLodSideCount) * SideFraction + MinimumLodSideCount;
            return Convert.ToInt32(Math.Truncate(LodSideCount));
        }

        /// <summary>
        /// Turns the frame about the horizontal axis across Direction toward the ground, by the level's gravity times its gravity profile at SectionPosition,
        /// most when the branch is horizontal.
        /// </summary>
        private static SpeedTreeMatrix3 BendByGravity(SpeedTreeMatrix3 Frame, Vector3 Direction, SpeedTreeBranchLevel Info, float SectionPosition, float Gravity, SpeedTreeRandom Random)
        {
            Vector3 Down = new Vector3(0f, 0f, -1f);
            float DownAngle = SpeedTreeVector.GetAngle(Direction, Down) * DegreesPerRadian;
            float GravityFactor = 1f - MathF.Abs(90f - DownAngle) * GravityFactorPerDegree;
            Vector3 GravityAxis = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(Direction, Down));
            float GravityProfile = Info.GravityProfile.Evaluate(SectionPosition, false, Random);
            float GravityAngle = ((((GravityProfile - 0.5f) * 2f) * -1f) * Gravity) * DownAngle * GravityFactor;
            return SpeedTreeMatrix3.Multiply(Frame, SpeedTreeMatrix3.CreateAxisRotation(GravityAngle, GravityAxis));
        }

        /// <summary>
        /// Turns the frame about its own X axis by the level's twist at SectionPosition, the other way on branches whose roll is an even number of degrees.
        /// </summary>
        private static SpeedTreeMatrix3 Twist(SpeedTreeMatrix3 Frame, SpeedTreeBranchLevel Info, float SectionPosition, bool IsTwistReversed)
        {
            float TwistAngle = Info.TwistProfile.GetValue(SectionPosition) * Info.TwistScale;
            if (IsTwistReversed)
            {
                TwistAngle = -TwistAngle;
            }

            SpeedTreeMatrix3 TwistRotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateZRotation(TwistAngle), SpeedTreeMatrix3.Identity);
            return SpeedTreeMatrix3.Multiply(Frame, TwistRotation);
        }

        /// <summary>
        /// The two wind weights of a section (82870488): below the wind level the branch moves fully with the trunk, the wind level and the one above fade
        /// their own weight along the branch by its flexibility, and higher levels fade the second weight when the tree asks for it.
        /// </summary>
        private static void SetWindWeights(SpeedTreeSection ActiveSection, SpeedTreeDefinition Definition, float SectionPosition, float SectionFlexibility, int Level,
            float PrimaryWindWeight, float SecondaryWindWeight)
        {
            float SectionPrimaryWindWeight = PrimaryWindWeight;
            float SectionSecondaryWindWeight = SecondaryWindWeight;
            if (Level < Definition.WindLevel)
            {
                SectionPrimaryWindWeight = 1f;
            }
            else if (Level == Definition.WindLevel)
            {
                SectionPrimaryWindWeight = 1f - SectionPosition * SectionFlexibility;
            }
            else if (Level == Definition.WindLevel + 1)
            {
                SectionSecondaryWindWeight = 1f - SectionPosition * SectionFlexibility;
            }
            else if (Definition.IsSecondWindWeightFaded)
            {
                SectionSecondaryWindWeight = (0f - SectionSecondaryWindWeight) * SectionFlexibility + SectionSecondaryWindWeight;
            }

            ActiveSection.PrimaryWindWeight = SectionPrimaryWindWeight;
            ActiveSection.SecondaryWindWeight = SectionSecondaryWindWeight;
        }

        /// <summary>
        /// The flares of a level-branch (82875CC0), drawn from the C runtime's rand(): spread evenly around the branch from a random start,
        /// each moved within its share by the level's flare balance.
        /// </summary>
        private void CreateFlares(SpeedTreeCrtRandom CrtRandom, SpeedTreeBranchLevel Info)
        {
            ListFlare.Clear();
            if (Info.FlareCount == 0)
            {
                return;
            }

            float StartAngle = CrtRandom.GetUniform(0f, TwoPi);
            float AngleStep = TwoPi / Convert.ToSingle(Info.FlareCount);
            for (int F = 0; F < Info.FlareCount; ++F)
            {
                SpeedTreeFlare NewFlare = new SpeedTreeFlare();
                float Angle = CrtRandom.GetUniform(AngleStep * Info.FlareBalance, AngleStep) * Convert.ToSingle(F) + StartAngle;
                if (Angle > TwoPi)
                {
                    Angle = Angle - TwoPi;
                }

                NewFlare.Angle = Angle;
                NewFlare.RadialExponent = Info.FlareRadialExponent;
                NewFlare.LengthExponent = Info.FlareLengthExponent;
                float RadialInfluenceDegrees = CrtRandom.GetUniform(Info.FlareRadialInfluence - Info.FlareRadialInfluenceVariance, Info.FlareRadialInfluence + Info.FlareRadialInfluenceVariance);
                NewFlare.RadialInfluence = RadialInfluenceDegrees / DegreesPerRadian;
                NewFlare.Length = CrtRandom.GetUniform(Info.FlareLength - Info.FlareLengthVariance, Info.FlareLength + Info.FlareLengthVariance);
                NewFlare.Distance = CrtRandom.GetUniform(Info.FlareDistance - Info.FlareDistanceVariance, Info.FlareDistance + Info.FlareDistanceVariance);
                ListFlare.Add(NewFlare);
            }
        }

        /// <summary>
        /// The type the branch grows as from the frond level on (82870A30): a branch when fronds are off; otherwise the type chosen by where the ancestor
        /// TypeDepth levels up sits on its own parent, above or below the threshold (a negative threshold measures from the other end).
        /// </summary>
        private int GetFrondType(SpeedTreeFrondSettings Frond, float ParentPosition)
        {
            if (!Frond.IsEnabled)
            {
                return BranchType;
            }

            float TypePosition = ParentPosition;
            if (Frond.TypeDepth != 0)
            {
                SpeedTreeBranch Ancestor = this;
                int WalkedLevelCount = 0;
                while (Ancestor.Parent != null && WalkedLevelCount < Frond.TypeDepth)
                {
                    Ancestor = Ancestor.Parent;
                    ++WalkedLevelCount;
                }

                TypePosition = Ancestor.PositionOnParent;
            }

            if (Frond.TypeThreshold >= 0f)
            {
                if (TypePosition >= Frond.TypeThreshold)
                {
                    return Frond.TypeAboveThreshold;
                }

                return Frond.TypeBelowThreshold;
            }

            if (!(TypePosition >= -Frond.TypeThreshold))
            {
                return Frond.TypeAboveThreshold;
            }

            return Frond.TypeBelowThreshold;
        }

        /// <summary>
        /// Whether a child at ChildPosition is pruned (82870B30): the position of this branch, or of the ancestor Depth - 1 levels up, is checked against the
        /// threshold; below it is pruned, or above it for a negative threshold.
        /// </summary>
        private bool IsPruned(float ChildPosition, float Threshold, int Depth)
        {
            float PrunePosition = ChildPosition;
            if (Depth != 0)
            {
                SpeedTreeBranch Ancestor = this;
                int WalkedLevelCount = 1;
                while (Ancestor.Parent != null && WalkedLevelCount < Depth)
                {
                    Ancestor = Ancestor.Parent;
                    ++WalkedLevelCount;
                }

                PrunePosition = Ancestor.PositionOnParent;
            }

            if (Threshold >= 0f)
            {
                return !(PrunePosition >= Threshold);
            }

            return !(PrunePosition <= -Threshold);
        }

        /// <summary>
        /// The section that starts the stretch holding Distance along the branch, and how far into the stretch it lies (828705D8).
        /// Past the last section, SpeedTreeRT stays on the first stretch.
        /// </summary>
        private void GetSectionAt(float Distance, out int SectionIndex, out float SectionFraction)
        {
            SectionIndex = 0;
            for (int S = 1; S < ListSection.Count; ++S)
            {
                if (Distance < ListSection[S].Distance)
                {
                    SectionIndex = S - 1;
                    break;
                }
            }

            float StartDistance = ListSection[SectionIndex].Distance;
            SectionFraction = (Distance - StartDistance) / (ListSection[SectionIndex + 1].Distance - StartDistance);
        }

        /// <summary>
        /// Moves a child onto the nearest section (82871568) when that section still has room for one and the branch bends there by at least MinimumAngle degrees.
        /// Returns the new position on the branch, or -1 when the child cannot be snapped.
        /// </summary>
        private float GetSnappedPosition(float ChildPosition, float Length, float MinimumAngle, int ChildLimit)
        {
            float Distance = ChildPosition * Length;
            if (ListSection.Count < 2)
            {
                return -1f;
            }

            int SectionIndex = 0;
            for (int S = 1; S < ListSection.Count; ++S)
            {
                if (Distance < ListSection[S].Distance)
                {
                    SectionIndex = S - 1;
                    break;
                }
            }

            float DistanceFromStart = Distance - ListSection[SectionIndex].Distance;
            float DistanceToEnd = ListSection[SectionIndex + 1].Distance - Distance;
            if (DistanceFromStart > DistanceToEnd)
            {
                ++SectionIndex;
            }

            if (SectionIndex >= ListSection.Count - 1)
            {
                return -1f;
            }

            SpeedTreeSection SnapSection = ListSection[SectionIndex];
            if (SnapSection.SnappedChildCount >= ChildLimit)
            {
                return -1f;
            }

            ++SnapSection.SnappedChildCount;
            float BendAngle = 180f;
            if (SectionIndex > 0)
            {
                BendAngle = SpeedTreeVector.GetAngle(SnapSection.Direction, ListSection[SectionIndex - 1].Direction) * DegreesPerRadian;
            }

            if (!(BendAngle >= MinimumAngle))
            {
                return -1f;
            }

            return SnapSection.Distance / Length;
        }

        /// <summary>
        /// The sum over the branch's stretches of their two radii times their length (82870518), with the game's fast distance.
        /// </summary>
        private void ComputeRadiusLengthSum()
        {
            RadiusLengthSum = 0f;
            for (int S = 0; S < ListSection.Count - 1; ++S)
            {
                SpeedTreeSection StartSection = ListSection[S];
                SpeedTreeSection EndSection = ListSection[S + 1];
                float StretchLength = SpeedTreeVector.GetApproximateDistance(StartSection.Position, EndSection.Position);
                RadiusLengthSum = (StartSection.Radius + EndSection.Radius) * StretchLength + RadiusLengthSum;
            }
        }
    }
}
