using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The settings of a tree read from its SPT, as SpeedTreeRT's LoadTree reads them (0x8286e300).
    /// Blocks the port does not use yet (leaf meshes, lighting, LOD distances, collision) are read past.
    /// </summary>
    public sealed class SpeedTreeDefinition
    {
        public const string Signature = "__IdvSpt_02_";

        private const int BlendedLodTransitionMode = 1;
        private const int SmoothLodTransitionMode = 2;
        private const float SmoothBillboardTransition = 0.5f;

        public int Seed;
        public float Size;
        public float SizeVariance;
        public readonly List<SpeedTreeBranchLevel> ListBranchLevel;
        public readonly SpeedTreeBranchLevel ExtraLevel;
        public int ExtraLevelIndex;
        public float ExtraChildPositionMinimum;
        public float ExtraChildPositionMaximum;
        public float ExtraChildFrequency;
        public int BranchLodCount;
        public float FirstBranchLodSizeFraction;
        public float LastBranchLodSizeFraction;
        public float BranchLodSizeRandomness;
        public float KeptBranchSizeFraction;
        public int LeafLodCount;
        public float LeafLodPairDropChance;
        public float LeafLodSizeIncrease;
        public int WindLevel;
        public bool IsSecondWindWeightFaded;
        public int FlareSeed;
        public bool IsGroundClampEnabled;
        public float GroundHeight;
        public int GroundClampFirstLevel;
        public float GroundClampExponent;
        public float GroundClampScale;
        public int FirstGeometryLevel;
        public float RootRotation;

        /// <summary>
        /// How the levels of detail blend (9002); the game turns 2 into 1 with a billboard transition of one half after loading.
        /// </summary>
        public int LodTransitionMode;

        /// <summary>
        /// The share of the level-of-detail range over which the billboards fade in (9003, tree +0x24, 828656A8).
        /// </summary>
        public float LodTransitionRange;

        /// <summary>
        /// The exponent of the fade between two neighboring 360-degree billboard images (9004, tree +0x28, 82863DD8).
        /// </summary>
        public float BillboardFadeExponent;

        /// <summary>
        /// The share of a billboard image's angle that stays fully drawn before it fades (16014, tree +0x30, 82863DD8).
        /// </summary>
        public float BillboardTransition;

        /// <summary>
        /// What the billboard fade takes off the angle share before scaling it (75005, tree +0xF0, 82863DD8).
        /// </summary>
        public float BillboardFadeOffset;

        /// <summary>
        /// How much the leaves rock about Z and rustle about X by the wind's leaf angles (21000 and 21001, tree's wind +0x3C and +0x40);
        /// the game hands them to its leaf shaders as LeafAngleScalars (825EF998).
        /// </summary>
        public float LeafRockScalar;
        public float LeafRustleScalar;
        public readonly SpeedTreeLeafSettings Leaf;
        public readonly SpeedTreeWindSettings Wind;
        public readonly SpeedTreeFrondSettings Frond;
        public readonly SpeedTreeCompositeMap CompositeMap;
        public readonly List<SpeedTreeLeafMesh> ListLeafMesh;

        public SpeedTreeDefinition()
        {
            ListBranchLevel = new List<SpeedTreeBranchLevel>();
            ExtraLevel = new SpeedTreeBranchLevel();
            Leaf = new SpeedTreeLeafSettings();
            Wind = new SpeedTreeWindSettings();
            Frond = new SpeedTreeFrondSettings();
            CompositeMap = new SpeedTreeCompositeMap();
            ListLeafMesh = new List<SpeedTreeLeafMesh>();
        }

        /// <summary>
        /// Reads a whole SPT stream: the header blocks up to 1001, then the tree blocks until the end of the data.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            Reader.GetToken();
            Reader.GetString();

            int Token = Reader.GetToken();
            while (Token != 1001)
            {
                switch (Token)
                {
                    case 1002:
                        ReadGeneral(Reader);
                        break;

                    case 1004:
                        Leaf.Read(Reader);
                        break;

                    case 1011:
                        Wind.Read(Reader);
                        break;
                }

                Token = Reader.GetToken();
            }

            while (Reader.HasMoreData)
            {
                Token = Reader.GetToken();
                switch (Token)
                {
                    case 9000:
                        ReadLod(Reader);
                        break;

                    case 10000:
                        CompositeMap.Read(Reader);
                        break;

                    case 11000:
                        ReadWindLevel(Reader);
                        break;

                    case 13000:
                        Frond.Read(Reader);
                        break;

                    case 15000:
                        ReadLevelSettings(Reader, 2);
                        break;

                    case 16000:
                        ReadLevelSettings(Reader, 11);
                        break;

                    case 16013:
                        FlareSeed = Reader.GetInteger();
                        break;

                    case 16014:
                        BillboardTransition = Reader.GetSingle();
                        break;

                    case 75005:
                        BillboardFadeOffset = Reader.GetSingle();
                        break;

                    case 21000:
                        LeafRockScalar = Reader.GetSingle();
                        break;

                    case 21001:
                        LeafRustleScalar = Reader.GetSingle();
                        break;

                    case 22000:
                        IsSecondWindWeightFaded = Reader.GetBoolean();
                        break;

                    case 23000:
                        ReadLevelSettings(Reader, 2);
                        break;

                    case 25000:
                        Frond.ReadTypes(Reader);
                        break;

                    case 26000:
                        ReadLevelBlocks(Reader);
                        break;

                    case 27000:
                        ReadGroundClamp(Reader);
                        break;

                    case 28000:
                        Leaf.ReadNormals(Reader);
                        break;

                    case 29000:
                        ReadFirstGeometryLevel(Reader);
                        break;

                    case 40000:
                        ReadExtraLevel(Reader);
                        break;

                    case 50000:
                        ReadTextureLayers(Reader);
                        break;

                    case 71000:
                        ReadLeafMeshes(Reader);
                        break;

                    case 72000:
                        Leaf.ReadMeshSettings(Reader);
                        break;

                    case 74000:
                        ReadRootRotation(Reader);
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }
            }

            foreach (SpeedTreeBranchLevel ActiveLevel in ListBranchLevel)
            {
                ActiveLevel.FillMissingProfiles();
            }

            ExtraLevel.FillMissingProfiles();
            if (LodTransitionMode == SmoothLodTransitionMode)
            {
                BillboardTransition = SmoothBillboardTransition;
                LodTransitionMode = BlendedLodTransitionMode;
            }
        }

        /// <summary>
        /// The general block (828804B8): seed, size and the branch levels' own blocks.
        /// </summary>
        private void ReadGeneral(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 1003)
            {
                switch (Token)
                {
                    case 2005:
                        Seed = Reader.GetInteger();
                        break;

                    case 2006:
                        Size = Reader.GetSingle();
                        break;

                    case 2007:
                        SizeVariance = Reader.GetSingle();
                        break;

                    case 1014:
                        ReadBranchLevels(Reader);
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// The level count, then each level's block from 1016 to 1017, then 1015 (8287EC10).
        /// </summary>
        private void ReadBranchLevels(SpeedTreeTokenReader Reader)
        {
            int LevelCount = Reader.GetInteger();
            for (int L = 0; L < LevelCount; ++L)
            {
                SpeedTreeBranchLevel NewLevel = new SpeedTreeBranchLevel();
                Reader.GetToken();
                NewLevel.ReadDefinition(Reader);
                ListBranchLevel.Add(NewLevel);
            }

            Reader.GetToken();
        }

        /// <summary>
        /// Blocks 15000, 16000 and 23000 (8287A8C0, 8287AAF8, 8287B278): the same settings in a fixed order, once per level, then the end token.
        /// </summary>
        private void ReadLevelSettings(SpeedTreeTokenReader Reader, int SettingCount)
        {
            foreach (SpeedTreeBranchLevel ActiveLevel in ListBranchLevel)
            {
                for (int S = 0; S < SettingCount; ++S)
                {
                    int Token = Reader.GetToken();
                    ActiveLevel.ReadSetting(Token, Reader);
                }
            }

            Reader.GetToken();
        }

        /// <summary>
        /// Block 26000 (8287B5F8): one sub-block per level, each from 26002 to 26003, then the end token.
        /// </summary>
        private void ReadLevelBlocks(SpeedTreeTokenReader Reader)
        {
            foreach (SpeedTreeBranchLevel ActiveLevel in ListBranchLevel)
            {
                Reader.GetToken();
                int Token = Reader.GetToken();
                while (Token != 26003)
                {
                    ActiveLevel.ReadSetting(Token, Reader);
                    Token = Reader.GetToken();
                }
            }

            Reader.GetToken();
        }

        /// <summary>
        /// Block 50000 (8287BFC0): seven texture layers for each level, then seven for the extra level.
        /// </summary>
        private void ReadTextureLayers(SpeedTreeTokenReader Reader)
        {
            foreach (SpeedTreeBranchLevel ActiveLevel in ListBranchLevel)
            {
                ReadLevelTextureLayers(Reader, ActiveLevel);
            }

            ReadLevelTextureLayers(Reader, ExtraLevel);
            Reader.GetToken();
        }

        private static void ReadLevelTextureLayers(SpeedTreeTokenReader Reader, SpeedTreeBranchLevel ActiveLevel)
        {
            foreach (SpeedTreeTextureLayer ActiveLayer in ActiveLevel.ListTextureLayer)
            {
                Reader.GetToken();
                ActiveLayer.Read(Reader);
            }
        }

        /// <summary>
        /// Block 40000 (82897BB0): extra children of level ExtraLevelIndex, grown on the branches of the level before it with their own settings:
        /// the level block (40006, 828963E8) and the later settings (40007 to 40008, 82896668).
        /// </summary>
        private void ReadExtraLevel(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 40001)
            {
                switch (Token)
                {
                    case 40002:
                        ExtraLevelIndex = Reader.GetInteger();
                        break;

                    case 40003:
                        ExtraChildPositionMinimum = Reader.GetSingle();
                        break;

                    case 40004:
                        ExtraChildPositionMaximum = Reader.GetSingle();
                        break;

                    case 40005:
                        ExtraChildFrequency = Reader.GetSingle();
                        break;

                    case 40006:
                        Reader.GetToken();
                        ExtraLevel.ReadDefinition(Reader);
                        break;

                    case 40007:
                        int SettingToken = Reader.GetToken();
                        while (SettingToken != 40008)
                        {
                            ExtraLevel.ReadSetting(SettingToken, Reader);
                            SettingToken = Reader.GetToken();
                        }

                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 9000 (82867318) and its 9005 to 9006 part (8287A780): the number of branch levels of detail (9007), the share of the branches' total size
        /// drawn at the first (9012) and the last (9008) level, how much a random amount reorders the branches (9013),
        /// and the size, as a fraction below the largest, above which a branch is always drawn first (9014).
        /// Also the leaf levels of detail (9011), the chance a merged leaf pair is dropped (9010) and how much merged leaves grow per level (9009).
        /// The engine's constructor leaves them at 0.
        /// </summary>
        private void ReadLod(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 9001)
            {
                switch (Token)
                {
                    case 9002:
                        LodTransitionMode = Reader.GetInteger();
                        break;

                    case 9003:
                        LodTransitionRange = Reader.GetSingle();
                        break;

                    case 9004:
                        BillboardFadeExponent = Reader.GetSingle();
                        break;

                    case 9007:
                        BranchLodCount = Reader.GetInteger();
                        break;

                    case 9009:
                        LeafLodSizeIncrease = Reader.GetSingle();
                        break;

                    case 9010:
                        LeafLodPairDropChance = Reader.GetSingle();
                        break;

                    case 9011:
                        LeafLodCount = Reader.GetInteger();
                        break;

                    case 9008:
                        LastBranchLodSizeFraction = Reader.GetSingle();
                        break;

                    case 9012:
                        FirstBranchLodSizeFraction = Reader.GetSingle();
                        break;

                    case 9013:
                        BranchLodSizeRandomness = Reader.GetSingle();
                        break;

                    case 9014:
                        KeptBranchSizeFraction = Reader.GetSingle();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Whether the leaf mesh a leaf texture names exists (82879BE8).
        /// </summary>
        public bool HasLeafMesh(int MeshIndex)
        {
            return MeshIndex >= 0 && MeshIndex < ListLeafMesh.Count;
        }

        /// <summary>
        /// Block 71000 (8287F8A8): one 71002 to 71014 block for each leaf mesh, until 71015.
        /// </summary>
        private void ReadLeafMeshes(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 71015)
            {
                if (Token == 71002)
                {
                    SpeedTreeLeafMesh NewMesh = new SpeedTreeLeafMesh();
                    NewMesh.Read(Reader);
                    ListLeafMesh.Add(NewMesh);
                }
                else
                {
                    Reader.SkipSetting(Token);
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 11000 (828674E8): the level from which branches carry the wind weights (11002).
        /// </summary>
        private void ReadWindLevel(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 11001)
            {
                if (Token == 11002)
                {
                    WindLevel = Reader.GetInteger();
                }
                else
                {
                    Reader.SkipSetting(Token);
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 27000 (8287BCC8): branches of the levels from GroundClampFirstLevel that dip below GroundHeight are pulled back towards it.
        /// </summary>
        private void ReadGroundClamp(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 27001)
            {
                switch (Token)
                {
                    case 27002:
                        IsGroundClampEnabled = Reader.GetBoolean();
                        break;

                    case 27003:
                        GroundHeight = Reader.GetSingle();
                        break;

                    case 27004:
                        GroundClampFirstLevel = Reader.GetInteger();
                        break;

                    case 27005:
                        GroundClampExponent = Reader.GetSingle();
                        break;

                    case 27006:
                        GroundClampScale = Reader.GetSingle();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 29000 (8287BF18): the first level that is built as branch geometry (29002); the levels below only place it.
        /// </summary>
        private void ReadFirstGeometryLevel(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 29001)
            {
                if (Token == 29002)
                {
                    FirstGeometryLevel = Reader.GetInteger();
                }
                else
                {
                    Reader.SkipSetting(Token);
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 74000 (8287C6C0): the rotation of the trunk around Z, in degrees (74002).
        /// </summary>
        private void ReadRootRotation(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 74001)
            {
                if (Token == 74002)
                {
                    RootRotation = Reader.GetSingle();
                }
                else
                {
                    Reader.SkipSetting(Token);
                }

                Token = Reader.GetToken();
            }
        }
    }
}
