using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One leaf texture of a tree and how its leaves are placed (SpeedTreeRT's 100-byte leaf texture record, block 1007 to 1008 and its 7000 sub-block of 72000).
    /// Each texture gives two entries to the leaf choice, so a leaf's texture index divided by two selects its texture.
    /// </summary>
    public sealed class SpeedTreeLeafTexture
    {
        public bool IsBlossom;
        public Vector3 Color;
        public float ColorVariance;
        public string Name;
        public Vector3 Origin;
        public Vector3 Size;
        public Vector3 ScaledSize;
        public bool IsMeshLeaf;
        public int MeshIndex;
        public float MeshUpAlignment;
        public float MeshRandomRotation;

        public SpeedTreeLeafTexture()
        {
            Name = string.Empty;
        }

        /// <summary>
        /// Reads one texture's block, the tokens between 1007 and 1008.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 1008)
            {
                switch (Token)
                {
                    case 4000:
                        IsBlossom = Reader.GetBoolean();
                        break;

                    case 4001:
                        Color = ReadVector(Reader);
                        break;

                    case 4002:
                        ColorVariance = Reader.GetSingle();
                        break;

                    case 4003:
                        Name = Reader.GetString();
                        break;

                    case 4004:
                        Origin = ReadVector(Reader);
                        break;

                    case 4005:
                        Size = ReadVector(Reader);
                        break;

                    case 4006:
                        ScaledSize = ReadVector(Reader);
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// Reads the texture's leaf mesh settings, the tokens between 7000 and 7001 in block 72000.
        /// </summary>
        public void ReadMeshSettings(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 7001)
            {
                switch (Token)
                {
                    case 72001:
                        IsMeshLeaf = Reader.GetBoolean();
                        break;

                    case 72003:
                        MeshIndex = Reader.GetInteger();
                        break;

                    case 72005:
                        MeshUpAlignment = Reader.GetSingle();
                        break;

                    case 72006:
                        MeshRandomRotation = Reader.GetSingle();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        /// <summary>
        /// The width and height the leaves are placed with: Size scaled by the tree's size when that is positive, as SpeedTreeRT sets them when it grows the tree,
        /// otherwise ScaledSize as read.
        /// </summary>
        public Vector2 GetPlacementSize(float TreeSize)
        {
            if (TreeSize > 0f)
            {
                return new Vector2(Size.X * TreeSize, Size.Y * TreeSize);
            }

            return new Vector2(ScaledSize.X, ScaledSize.Y);
        }

        private static Vector3 ReadVector(SpeedTreeTokenReader Reader)
        {
            float X = Reader.GetSingle();
            float Y = Reader.GetSingle();
            float Z = Reader.GetSingle();
            return new Vector3(X, Y, Z);
        }
    }
}
