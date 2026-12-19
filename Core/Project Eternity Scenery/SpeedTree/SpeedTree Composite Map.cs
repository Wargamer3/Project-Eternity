using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Where each leaf, billboard and frond texture sits in the tree's composite texture (block 10000, 82867620): four corners in texture coordinates each.
    /// The billboard corners are stored with V negated as the game's texture flip has the loader do; the others are kept as read
    /// and flipped where the geometry uses them.
    /// </summary>
    public sealed class SpeedTreeCompositeMap
    {
        public const int CornerCount = 4;

        public readonly List<Vector2[]> ListLeafRegion;
        public readonly List<Vector2[]> ListBillboardRegion;
        public readonly List<Vector2[]> ListFrondRegion;
        public string Name;

        public SpeedTreeCompositeMap()
        {
            ListLeafRegion = new List<Vector2[]>();
            ListBillboardRegion = new List<Vector2[]>();
            ListFrondRegion = new List<Vector2[]>();
            Name = string.Empty;
        }

        /// <summary>
        /// Reads the tokens between 10000 and 10001: the leaf (10002), billboard (10003) and frond (10004) regions and the composite texture's name (10005).
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 10001)
            {
                switch (Token)
                {
                    case 10002:
                        ReadRegions(Reader, ListLeafRegion, false);
                        break;

                    case 10003:
                        ReadRegions(Reader, ListBillboardRegion, true);
                        break;

                    case 10004:
                        ReadRegions(Reader, ListFrondRegion, false);
                        break;

                    case 10005:
                        Name = Reader.GetString();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }

        private static void ReadRegions(SpeedTreeTokenReader Reader, List<Vector2[]> ListRegion, bool IsVFlipped)
        {
            ListRegion.Clear();
            int RegionCount = Reader.GetInteger();
            for (int R = 0; R < RegionCount; ++R)
            {
                Vector2[] ArrayCorner = new Vector2[CornerCount];
                for (int C = 0; C < CornerCount; ++C)
                {
                    float U = Reader.GetSingle();
                    float V = Reader.GetSingle();
                    if (IsVFlipped)
                    {
                        V = -V;
                    }

                    ArrayCorner[C] = new Vector2(U, V);
                }

                ListRegion.Add(ArrayCorner);
            }
        }
    }
}
