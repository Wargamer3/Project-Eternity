using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Which branches a tree grows as fronds (SpeedTreeRT's frond engine, CSpeedTreeRT + 0x64): from FrondLevel on, a branch becomes a frond, a branch or nothing
    /// depending on its position on an ancestor, and its blade textures.
    /// A frond is built either as crossed blades or as a profile curve extruded along its branch, and its levels of detail drop the smaller fronds
    /// and, for extrusions, segments along and across.
    /// </summary>
    public sealed class SpeedTreeFrondSettings
    {
        public const int BladeShape = 0;
        public const int ExtrusionShape = 1;

        private const string DefaultProfileText = "BezierSpline 0.0 1.0 0.0 { 3 0 0.00138887 0.337009 0.941501 0.132767 0.493215 0.998903 1 0.00102074 0.23702 1 -6.24607e-008 0.307222 -0.951638 0.126974 }";

        public int FrondLevel;
        public int Shape;
        public int BladeCount;
        public SpeedTreeBezierSpline Profile;
        public int ProfileSegmentCount;
        public int LodCount;
        public float FirstLodSizeFraction;
        public float LastLodSizeFraction;
        public float LodSizeRandomness;
        public float KeptSizeFraction;
        public int LowestLodLengthSegmentCount;
        public int LowestLodProfileSegmentCount;
        public bool IsEnabled;
        public readonly List<SpeedTreeFrondTexture> ListTexture;
        public float TypeThreshold;
        public int TypeDepth;
        public int TypeAboveThreshold;
        public int TypeBelowThreshold;
        public int SegmentCount;
        public bool IsSegmentCountOverridden;

        public SpeedTreeFrondSettings()
        {
            FrondLevel = 1;
            Shape = ExtrusionShape;
            BladeCount = 2;
            Profile = SpeedTreeBezierSpline.Parse(DefaultProfileText);
            ProfileSegmentCount = 4;
            LodCount = 4;
            FirstLodSizeFraction = 1f;
            LastLodSizeFraction = 0f;
            LodSizeRandomness = 0f;
            KeptSizeFraction = 0.05f;
            LowestLodLengthSegmentCount = 2;
            LowestLodProfileSegmentCount = 1;
            IsEnabled = false;
            ListTexture = new List<SpeedTreeFrondTexture>();
            TypeThreshold = 0f;
            TypeDepth = 0;
            TypeAboveThreshold = SpeedTreeBranch.FrondType;
            TypeBelowThreshold = SpeedTreeBranch.FrondType;
            SegmentCount = 1;
            IsSegmentCountOverridden = false;
        }

        /// <summary>
        /// Block 13000 (8288EE90), with the engine's defaults from its constructor (8288FE90). The textures come as 14000 to 14001 blocks after their count (13008).
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 13001)
            {
                switch (Token)
                {
                    case 13002:
                        FrondLevel = Reader.GetInteger();
                        break;

                    case 13003:
                        Shape = Reader.GetInteger();
                        break;

                    case 13004:
                        BladeCount = Reader.GetInteger();
                        break;

                    case 13005:
                        Profile = SpeedTreeBezierSpline.Parse(Reader.GetString());
                        break;

                    case 13006:
                        ProfileSegmentCount = Reader.GetInteger();
                        break;

                    case 13007:
                        IsEnabled = Reader.GetBoolean();
                        break;

                    case 14000:
                        SpeedTreeFrondTexture NewTexture = new SpeedTreeFrondTexture();
                        NewTexture.Read(Reader);
                        ListTexture.Add(NewTexture);
                        break;

                    case 13009:
                        LodCount = Reader.GetInteger();
                        break;

                    case 13010:
                        FirstLodSizeFraction = Reader.GetSingle();
                        break;

                    case 13011:
                        LastLodSizeFraction = Reader.GetSingle();
                        break;

                    case 13012:
                        LodSizeRandomness = Reader.GetSingle();
                        break;

                    case 13013:
                        KeptSizeFraction = Reader.GetSingle();
                        break;

                    case 14007:
                        LowestLodLengthSegmentCount = Reader.GetInteger();
                        break;

                    case 14008:
                        LowestLodProfileSegmentCount = Reader.GetInteger();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 25000 (8288A8D8): the position threshold that picks the branch type, how many ancestors up it is read, and the frond segment count override.
        /// </summary>
        public void ReadTypes(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 25001)
            {
                switch (Token)
                {
                    case 25002:
                        TypeThreshold = Reader.GetSingle();
                        break;

                    case 25003:
                        TypeDepth = Reader.GetInteger();
                        break;

                    case 25004:
                        TypeAboveThreshold = Reader.GetInteger();
                        break;

                    case 25005:
                        TypeBelowThreshold = Reader.GetInteger();
                        break;

                    case 25006:
                        SegmentCount = Reader.GetInteger();
                        break;

                    case 25007:
                        IsSegmentCountOverridden = Reader.GetBoolean();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }
    }
}
