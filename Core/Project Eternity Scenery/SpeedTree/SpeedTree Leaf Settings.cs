using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How a tree places its leaves (SpeedTreeRT's leaf engine at CTreeEngine + 0x84): blossoms, dimming toward the inside of the tree,
    /// leaves kept apart from each other, the normals of the leaf cards and the textures.
    /// </summary>
    public sealed class SpeedTreeLeafSettings
    {
        /// <summary>
        /// The number of rocking groups leaves are spread over, set by the engine's constructor; no SPT token changes it.
        /// </summary>
        public const int RockingGroupCount = 3;

        public const int CollisionModeNone = 0;
        public const int CollisionModeBranch = 1;
        public const int CollisionModeTree = 2;

        public bool IsDimmingEnabled;
        public float DimmingAmount;
        public int CollisionMode;
        public float CollisionScale;
        public float BlossomThreshold;
        public float BlossomProbability;
        public int BlossomDepth;
        public bool IsFourCornerNormals;
        public float CornerNormalAngle;
        public int NormalCenterDepth;
        public readonly List<SpeedTreeLeafTexture> ListTexture;

        public SpeedTreeLeafSettings()
        {
            ListTexture = new List<SpeedTreeLeafTexture>();
        }

        /// <summary>
        /// Reads the leaf block, the tokens between 1004 and 1005 (82892AD8). Block 3001 also sets NormalCenterDepth until block 28000 replaces it.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 1005)
            {
                switch (Token)
                {
                    case 1007:
                        SpeedTreeLeafTexture NewTexture = new SpeedTreeLeafTexture();
                        NewTexture.Read(Reader);
                        ListTexture.Add(NewTexture);
                        break;

                    case 3000:
                        BlossomThreshold = Reader.GetSingle();
                        break;

                    case 3001:
                        BlossomDepth = Reader.GetInteger();
                        NormalCenterDepth = BlossomDepth;
                        break;

                    case 3002:
                        BlossomProbability = Reader.GetSingle();
                        break;

                    case 3007:
                        CollisionScale = Reader.GetSingle();
                        break;

                    case 3008:
                        CollisionMode = Reader.GetInteger();
                        break;

                    case 3009:
                        IsDimmingEnabled = Reader.GetBoolean();
                        break;

                    case 3010:
                        DimmingAmount = Reader.GetSingle();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 28000 (8287BE08): four normals per leaf card instead of one, the angle between them, and the ancestor whose base the leaf normals point away from.
        /// </summary>
        public void ReadNormals(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 28001)
            {
                switch (Token)
                {
                    case 28002:
                        IsFourCornerNormals = Reader.GetBoolean();
                        break;

                    case 28003:
                        CornerNormalAngle = Reader.GetSingle();
                        break;

                    case 28004:
                        NormalCenterDepth = Reader.GetInteger();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Block 72000 (8287C420): one 7000 to 7001 sub-block for each texture, then 72004.
        /// </summary>
        public void ReadMeshSettings(SpeedTreeTokenReader Reader)
        {
            int TextureIndex = 0;
            int Token = Reader.GetToken();
            while (Token != 72004)
            {
                if (Token == 7000)
                {
                    ListTexture[TextureIndex].ReadMeshSettings(Reader);
                    ++TextureIndex;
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
