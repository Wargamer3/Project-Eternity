using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The settings of one branch level of a SpeedTree (SpeedTreeRT's SIdvBranchInfo): its curves by position along the parent,
    /// how many children it grows and where, its flares, roughness and texture mapping.
    /// </summary>
    public sealed class SpeedTreeBranchLevel
    {
        private const int TextureLayerCount = 7;
        private const string DefaultProfileText = "BezierSpline 0 1 0 { 2 0 1 1 0 0.1 1 1 1 0 0.1 }";

        public int RadialSegmentCount;
        public int LengthSegmentCount;
        public float ChildPositionMinimum;
        public float ChildPositionMaximum;
        public float ChildFrequency;
        public readonly List<SpeedTreeTextureLayer> ListTextureLayer;
        public float SectionDistributionExponent;
        public int FlareCount;
        public float FlareBalance;
        public float FlareRadialInfluence;
        public float FlareRadialInfluenceVariance;
        public float FlareRadialExponent;
        public float FlareDistance;
        public float FlareDistanceVariance;
        public float FlareLength;
        public float FlareLengthVariance;
        public float FlareLengthExponent;
        public float Roughness;
        public float RoughnessLengthFrequency;
        public float RoughnessRadialFrequency;
        public float RandomRoughness;
        public float LengthSegmentReduction;
        public float RadialSegmentReduction;
        public float ChildPruningPosition;
        public int ChildPruningDepth;
        public bool IsChildPositionSnapped;
        public float ChildSnapProbability;
        public float ChildSnapMinimumAngle;
        public int ChildSnapLimitPerSection;
        public float TwistScale;
        public bool IsTwistAlwaysForward;
        public SpeedTreeBezierSpline Disturbance;
        public SpeedTreeBezierSpline Gravity;
        public SpeedTreeBezierSpline Flexibility;
        public SpeedTreeBezierSpline FlexibilityProfile;
        public SpeedTreeBezierSpline Length;
        public SpeedTreeBezierSpline Radius;
        public SpeedTreeBezierSpline RadiusProfile;
        public SpeedTreeBezierSpline StartAngle;
        public SpeedTreeBezierSpline GravityProfile;
        public SpeedTreeBezierSpline RadialSegmentProfile;
        public SpeedTreeBezierSpline NormalBlendProfile;
        public SpeedTreeBezierSpline RoughnessProfile;
        public SpeedTreeBezierSpline ChildProbabilityProfile;
        public SpeedTreeBezierSpline NormalBlendStartProfile;
        public SpeedTreeBezierSpline TwistProfile;

        public SpeedTreeBranchLevel()
        {
            RadialSegmentCount = 6;
            LengthSegmentCount = 3;
            ChildPositionMinimum = 0.3f;
            ChildPositionMaximum = 1f;
            ChildFrequency = 0.3f;
            ListTextureLayer = new List<SpeedTreeTextureLayer>();
            for (int T = 0; T < TextureLayerCount; ++T)
            {
                ListTextureLayer.Add(new SpeedTreeTextureLayer());
            }

            SectionDistributionExponent = 1f;
            FlareCount = 0;
            FlareBalance = 1f;
            FlareRadialInfluence = 30f;
            FlareRadialInfluenceVariance = 10f;
            FlareRadialExponent = 1f;
            FlareDistance = 0.5f;
            FlareDistanceVariance = 0.25f;
            FlareLength = 0.3f;
            FlareLengthVariance = 0.1f;
            FlareLengthExponent = 1f;
            Roughness = 0f;
            RoughnessLengthFrequency = 30f;
            RoughnessRadialFrequency = 5f;
            RandomRoughness = 0f;
            LengthSegmentReduction = 1f;
            RadialSegmentReduction = 1f;
            ChildPruningPosition = 0f;
            ChildPruningDepth = 0;
            IsChildPositionSnapped = false;
            ChildSnapProbability = 1f;
            ChildSnapMinimumAngle = 0f;
            ChildSnapLimitPerSection = 1;
            TwistScale = 0f;
            IsTwistAlwaysForward = false;
            Disturbance = SpeedTreeBezierSpline.Parse(string.Empty);
            Gravity = SpeedTreeBezierSpline.Parse(string.Empty);
            Flexibility = SpeedTreeBezierSpline.Parse(string.Empty);
            FlexibilityProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            Length = SpeedTreeBezierSpline.Parse(string.Empty);
            Radius = SpeedTreeBezierSpline.Parse(string.Empty);
            RadiusProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            StartAngle = SpeedTreeBezierSpline.Parse(string.Empty);
            GravityProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            RadialSegmentProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            NormalBlendProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            RoughnessProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            ChildProbabilityProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            NormalBlendStartProfile = SpeedTreeBezierSpline.Parse(string.Empty);
            TwistProfile = SpeedTreeBezierSpline.Parse(string.Empty);
        }

        /// <summary>
        /// Reads the level's own block, the tokens between 1016 and 1017.
        /// </summary>
        public void ReadDefinition(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 1017)
            {
                switch (Token)
                {
                    case 6000:
                        Disturbance = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6001:
                        Gravity = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6002:
                        Flexibility = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6003:
                        FlexibilityProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6004:
                        Length = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6005:
                        Radius = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6006:
                        RadiusProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6007:
                        StartAngle = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 6008:
                        RadialSegmentCount = Reader.GetInteger();
                        break;

                    case 6009:
                        LengthSegmentCount = Reader.GetInteger();
                        break;

                    case 6010:
                        ChildPositionMinimum = Reader.GetSingle();
                        break;

                    case 6011:
                        ChildPositionMaximum = Reader.GetSingle();
                        break;

                    case 6012:
                        ChildFrequency = Reader.GetSingle();
                        break;

                    case 6013:
                        ListTextureLayer[0].UTiling = Reader.GetSingle();
                        break;

                    case 6014:
                        ListTextureLayer[0].VTiling = Reader.GetSingle();
                        break;

                    case 6015:
                        ListTextureLayer[0].IsUTilingAbsolute = Reader.GetBoolean();
                        break;

                    case 6016:
                        ListTextureLayer[0].IsVTilingAbsolute = Reader.GetBoolean();
                        break;

                    case 6017:
                        GravityProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Gives the curves of block 26000 that the SPT left without points the constant 1, as SpeedTreeRT does after loading (8287C780).
        /// </summary>
        public void FillMissingProfiles()
        {
            RadialSegmentProfile = GetProfileOrDefault(RadialSegmentProfile);
            NormalBlendProfile = GetProfileOrDefault(NormalBlendProfile);
            RoughnessProfile = GetProfileOrDefault(RoughnessProfile);
            ChildProbabilityProfile = GetProfileOrDefault(ChildProbabilityProfile);
            NormalBlendStartProfile = GetProfileOrDefault(NormalBlendStartProfile);
            TwistProfile = GetProfileOrDefault(TwistProfile);
        }

        private static SpeedTreeBezierSpline GetProfileOrDefault(SpeedTreeBezierSpline Profile)
        {
            if (Profile.PointCount < 1)
            {
                return SpeedTreeBezierSpline.Parse(DefaultProfileText);
            }

            return Profile;
        }

        /// <summary>
        /// Reads one of the level's later settings, from the per-level blocks 15000, 16000 and 26000 or the extra level's block.
        /// Settings the generator does not use are read past.
        /// </summary>
        public void ReadSetting(int Token, SpeedTreeTokenReader Reader)
        {
            switch (Token)
            {
                case 15002:
                    Reader.SkipBoolean();
                    break;

                case 26009:
                    IsChildPositionSnapped = Reader.GetBoolean();
                    break;

                case 15003:
                case 23002:
                case 23003:
                    Reader.SkipValue();
                    break;

                case 16002:
                    SectionDistributionExponent = Reader.GetSingle();
                    break;

                case 16003:
                    FlareCount = Reader.GetInteger();
                    break;

                case 16004:
                    FlareBalance = Reader.GetSingle();
                    break;

                case 16005:
                    FlareRadialInfluence = Reader.GetSingle();
                    break;

                case 16006:
                    FlareRadialInfluenceVariance = Reader.GetSingle();
                    break;

                case 16007:
                    FlareRadialExponent = Reader.GetSingle();
                    break;

                case 16008:
                    FlareDistance = Reader.GetSingle();
                    break;

                case 16009:
                    FlareDistanceVariance = Reader.GetSingle();
                    break;

                case 16010:
                    FlareLength = Reader.GetSingle();
                    break;

                case 16011:
                    FlareLengthVariance = Reader.GetSingle();
                    break;

                case 16012:
                    FlareLengthExponent = Reader.GetSingle();
                    break;

                case 26004:
                    Roughness = Reader.GetSingle();
                    break;

                case 26005:
                    LengthSegmentReduction = Reader.GetSingle();
                    break;

                case 26006:
                    RadialSegmentReduction = Reader.GetSingle();
                    break;

                case 26007:
                    ChildPruningPosition = Reader.GetSingle();
                    break;

                case 26008:
                    ChildPruningDepth = Reader.GetInteger();
                    break;

                case 26010:
                    ChildSnapProbability = Reader.GetSingle();
                    break;

                case 26011:
                    ChildSnapMinimumAngle = Reader.GetSingle();
                    break;

                case 26012:
                    ChildSnapLimitPerSection = Reader.GetInteger();
                    break;

                case 26013:
                    RadialSegmentProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26014:
                    NormalBlendProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26015:
                    RoughnessLengthFrequency = Reader.GetSingle();
                    break;

                case 26016:
                    RoughnessRadialFrequency = Reader.GetSingle();
                    break;

                case 26017:
                    RandomRoughness = Reader.GetSingle();
                    break;

                case 26018:
                    RoughnessProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26019:
                    ChildProbabilityProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26020:
                    NormalBlendStartProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26021:
                    TwistScale = Reader.GetSingle();
                    break;

                case 26022:
                    TwistProfile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                    break;

                case 26023:
                    IsTwistAlwaysForward = Reader.GetBoolean();
                    break;
            }
        }
    }
}
