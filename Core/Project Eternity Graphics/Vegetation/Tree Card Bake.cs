using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    // Builds a kitbashed tree's card levels from its full level. Each limb's leaf cards are cut into sprays no wider than a share of
    // the tree; each spray, with the small twigs inside it, is drawn from the side it spreads widest onto a quad through its middle,
    // and, on the first card level, from a crossing side onto a second quad when it is deep. The second card level cuts wider sprays
    // with a single quad each and coarser pictures. The pictures of both fill one atlas. The trunk and limbs come from the tree's own
    // lighter levels. The pictures keep the leaves' own colors and coverage: the leaf shader lights the quads as it lights the cards.
    public static class TreeCardBake
    {
        public const int CardLevelCount = 2;
        // Atlas texels along the tree's height on the first card level, before the atlas reaches its largest size.
        const float TexelsPerHeight = 1024f;
        const int SmallestAtlas = 256;
        const int LargestAtlas = 2048;
        // The share of the atlas the tiles may fill before it grows.
        const float FilledShare = 0.7f;
        // In heights of the tree: the widest a spray of the first card level may be before it splits, and the size under which a
        // limb's bark piece is a twig drawn into the spray around it. The second card level's sprays, texels and twigs are SecondScale
        // times as wide: its bark has fewer of the limbs, so its pictures carry more of them.
        const float LargestSpray = 0.16f;
        const float LargestTwig = 0.06f;
        const float SecondScale = 2f;
        // A spray keeps at least this many cards on each side of a split.
        const int FewestSprayCards = 6;
        // A spray at least this deep against its width gets a second quad across the first, on the first card level.
        const float CrossingDepth = 0.45f;
        // Samples along each side of a texel, and the texels left between tiles for the mip levels.
        const int Supersample = 2;
        const int Gutter = 4;
        // Dilation passes that carry the tiles' colors into their empty texels and the gutters, so filtering never reads black.
        const int DilationPasses = 6;
        // A source texel at least this opaque covers its sample, as the leaf shader's cut.
        const byte CoveredAlpha = 128;

        public static TreeCardLevels Bake(TreeAssembly Assembly, string MaterialSourcePath)
        {
            Dictionary<string, TreeCardImage> DicImageByMaterial = ReadImages(MaterialSourcePath);
            float TreeHeight = GetTreeHeight(Assembly);
            List<TreeBakePiece> ListLimbBark = new List<TreeBakePiece>();
            Dictionary<int, List<TreeBakePiece>> DicCardsByLimb = new Dictionary<int, List<TreeBakePiece>>();
            Dictionary<string, int> DicLeafTrianglesByMaterial = new Dictionary<string, int>();
            foreach (TreeBakePiece SourcePiece in Assembly.ListBakePieces)
            {
                if (SourcePiece.IsLeaf)
                {
                    int LeafTriangles;
                    DicLeafTrianglesByMaterial.TryGetValue(SourcePiece.MaterialName, out LeafTriangles);
                    DicLeafTrianglesByMaterial[SourcePiece.MaterialName] = LeafTriangles + SourcePiece.ArrayIndices.Length / 3;
                }

                if (!DicImageByMaterial.ContainsKey(SourcePiece.MaterialName))
                {
                    continue;
                }

                if (SourcePiece.IsLeaf)
                {
                    List<TreeBakePiece> ListLimbCards;
                    if (!DicCardsByLimb.TryGetValue(SourcePiece.Limb, out ListLimbCards))
                    {
                        ListLimbCards = new List<TreeBakePiece>();
                        DicCardsByLimb.Add(SourcePiece.Limb, ListLimbCards);
                    }
                    ListLimbCards.Add(SourcePiece);
                }
                else if (SourcePiece.Limb >= 0 && SourcePiece.GetSize() < LargestTwig * SecondScale * TreeHeight)
                {
                    ListLimbBark.Add(SourcePiece);
                }
            }

            List<TreeCardQuad> ListQuads = new List<TreeCardQuad>();
            List<TreeCardQuad>[] ArrayLevelQuads = new List<TreeCardQuad>[CardLevelCount];
            for (int L = 0; L < CardLevelCount; L++)
            {
                float LevelScale = 1f;
                if (L > 0)
                {
                    LevelScale = SecondScale;
                }

                ArrayLevelQuads[L] = new List<TreeCardQuad>();
                List<TreeCardSpray> ListSprays = new List<TreeCardSpray>();
                foreach (List<TreeBakePiece> ListLimbCards in DicCardsByLimb.Values)
                {
                    AddSprays(ListLimbCards, LargestSpray * LevelScale * TreeHeight, ListSprays);
                }

                foreach (TreeBakePiece Twig in ListLimbBark)
                {
                    if (Twig.GetSize() >= LargestTwig * LevelScale * TreeHeight)
                    {
                        continue;
                    }

                    TreeCardSpray NearestSpray = GetNearestSpray(ListSprays, Twig);
                    if (NearestSpray != null && Vector3.Distance(Twig.Center, NearestSpray.Frame.Middle) <= NearestSpray.Reach)
                    {
                        NearestSpray.ListPieces.Add(Twig);
                    }
                }

                foreach (TreeCardSpray Spray in ListSprays)
                {
                    Vector3[] ArrayAxes = Spray.Frame.ArrayAxes;
                    float[] ArrayHalfSizes = Spray.Frame.ArrayHalfSizes;
                    ArrayLevelQuads[L].Add(new TreeCardQuad(Spray, ArrayAxes[0], ArrayAxes[1], ArrayHalfSizes[0], ArrayHalfSizes[1], LevelScale));
                    if (L == 0 && ArrayHalfSizes[2] >= ArrayHalfSizes[1] * CrossingDepth)
                    {
                        ArrayLevelQuads[L].Add(new TreeCardQuad(Spray, ArrayAxes[0], ArrayAxes[2], ArrayHalfSizes[0], ArrayHalfSizes[2], LevelScale));
                    }
                }
                ListQuads.AddRange(ArrayLevelQuads[L]);
            }

            int AtlasSize = PackTiles(ListQuads, TreeHeight / TexelsPerHeight);
            byte[] ArrayAtlas = new byte[AtlasSize * AtlasSize * 4];
            bool[] ArrayFilled = new bool[AtlasSize * AtlasSize];
            foreach (TreeCardQuad Quad in ListQuads)
            {
                DrawQuad(Quad, DicImageByMaterial, ArrayAtlas, ArrayFilled, AtlasSize);
            }
            Dilate(ArrayAtlas, ArrayFilled, AtlasSize);

            string LeafMaterialName = "";
            int MostLeafTriangles = -1;
            foreach (KeyValuePair<string, int> LeafMaterial in DicLeafTrianglesByMaterial)
            {
                if (LeafMaterial.Value > MostLeafTriangles)
                {
                    MostLeafTriangles = LeafMaterial.Value;
                    LeafMaterialName = LeafMaterial.Key;
                }
            }
            string CardMaterialName = LeafMaterialName + " Cards";

            // The tree's own lighter levels give the trunk and limbs; their leaves give way to the quads.
            List<TreeMaterialMesh>[] ArrayLevelMeshes = new List<TreeMaterialMesh>[CardLevelCount];
            for (int L = 0; L < CardLevelCount; L++)
            {
                ArrayLevelMeshes[L] = new List<TreeMaterialMesh>();
                int BarkLevel = Math.Min(L + 1, Assembly.ArrayLevelMeshes.Length - 1);
                foreach (TreeMaterialMesh BarkMesh in Assembly.ArrayLevelMeshes[BarkLevel])
                {
                    if (!DicLeafTrianglesByMaterial.ContainsKey(BarkMesh.MaterialName))
                    {
                        ArrayLevelMeshes[L].Add(BarkMesh);
                    }
                }

                TreeMaterialMesh CardMesh = new TreeMaterialMesh(CardMaterialName);
                foreach (TreeCardQuad Quad in ArrayLevelQuads[L])
                {
                    AddQuad(CardMesh, Quad, AtlasSize);
                }
                ArrayLevelMeshes[L].Add(CardMesh);
            }

            byte[] ArrayAtlasPng;
            using (MemoryStream Stream = new MemoryStream())
            {
                Texture2D.EncodePng(ArrayAtlas, AtlasSize, AtlasSize, Stream);
                ArrayAtlasPng = Stream.ToArray();
            }
            return new TreeCardLevels(ArrayLevelMeshes, ArrayAtlasPng, LeafMaterialName, CardMaterialName);
        }

        // The base color image of every material of the glb that has one, by the material's name.
        static Dictionary<string, TreeCardImage> ReadImages(string MaterialSourcePath)
        {
            Dictionary<string, TreeCardImage> DicImageByMaterial = new Dictionary<string, TreeCardImage>();
            TreeGlbChunks Source = new TreeGlbChunks(MaterialSourcePath);
            Dictionary<int, TreeCardImage> DicImageByIndex = new Dictionary<int, TreeCardImage>();
            using (JsonDocument Document = JsonDocument.Parse(Source.ArrayJson))
            {
                JsonElement Root = Document.RootElement;
                foreach (JsonElement SourceMaterial in Root.GetProperty("materials").EnumerateArray())
                {
                    JsonElement MaterialName;
                    JsonElement Metallic;
                    JsonElement BaseColor;
                    if (!SourceMaterial.TryGetProperty("name", out MaterialName) || !SourceMaterial.TryGetProperty("pbrMetallicRoughness", out Metallic)
                        || !Metallic.TryGetProperty("baseColorTexture", out BaseColor) || DicImageByMaterial.ContainsKey(MaterialName.GetString()))
                    {
                        continue;
                    }

                    int ImageIndex = Root.GetProperty("textures")[BaseColor.GetProperty("index").GetInt32()].GetProperty("source").GetInt32();
                    TreeCardImage MaterialImage;
                    if (!DicImageByIndex.TryGetValue(ImageIndex, out MaterialImage))
                    {
                        JsonElement SourceView = Root.GetProperty("bufferViews")[Root.GetProperty("images")[ImageIndex].GetProperty("bufferView").GetInt32()];
                        int ByteOffset = 0;
                        JsonElement OffsetElement;
                        if (SourceView.TryGetProperty("byteOffset", out OffsetElement))
                        {
                            ByteOffset = OffsetElement.GetInt32();
                        }
                        byte[] ArrayEncoded = new byte[SourceView.GetProperty("byteLength").GetInt32()];
                        Array.Copy(Source.ArrayBinary, ByteOffset, ArrayEncoded, 0, ArrayEncoded.Length);
                        MaterialImage = new TreeCardImage(ArrayEncoded);
                        DicImageByIndex.Add(ImageIndex, MaterialImage);
                    }
                    DicImageByMaterial.Add(MaterialName.GetString(), MaterialImage);
                }
            }
            return DicImageByMaterial;
        }

        static float GetTreeHeight(TreeAssembly Assembly)
        {
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            foreach (TreeBakePiece SourcePiece in Assembly.ListBakePieces)
            {
                Lowest = Math.Min(Lowest, SourcePiece.Lowest.Y);
                Highest = Math.Max(Highest, SourcePiece.Highest.Y);
            }
            return Math.Max(Highest - Lowest, 0.0001f);
        }

        // Cuts the cards in two along the box's longest side, at the middle card, until each part is no wider than Widest.
        static void AddSprays(List<TreeBakePiece> ListCards, float Widest, List<TreeCardSpray> ListSprays)
        {
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (TreeBakePiece Card in ListCards)
            {
                Lowest = Vector3.Min(Lowest, Card.Lowest);
                Highest = Vector3.Max(Highest, Card.Highest);
            }

            Vector3 Size = Highest - Lowest;
            float Longest = Math.Max(Size.X, Math.Max(Size.Y, Size.Z));
            if (Longest <= Widest || ListCards.Count < FewestSprayCards * 2)
            {
                ListSprays.Add(new TreeCardSpray(ListCards));
                return;
            }

            Vector3 Axis = Vector3.UnitZ;
            if (Size.X >= Size.Y && Size.X >= Size.Z)
            {
                Axis = Vector3.UnitX;
            }
            else if (Size.Y >= Size.Z)
            {
                Axis = Vector3.UnitY;
            }

            float[] ArrayAlong = new float[ListCards.Count];
            TreeBakePiece[] ArrayCards = ListCards.ToArray();
            for (int C = 0; C < ArrayCards.Length; C++)
            {
                ArrayAlong[C] = Vector3.Dot(ArrayCards[C].Center, Axis);
            }
            Array.Sort(ArrayAlong, ArrayCards);
            int Half = ArrayCards.Length / 2;
            List<TreeBakePiece> ListFirst = new List<TreeBakePiece>();
            List<TreeBakePiece> ListSecond = new List<TreeBakePiece>();
            for (int C = 0; C < ArrayCards.Length; C++)
            {
                if (C < Half)
                {
                    ListFirst.Add(ArrayCards[C]);
                }
                else
                {
                    ListSecond.Add(ArrayCards[C]);
                }
            }
            AddSprays(ListFirst, Widest, ListSprays);
            AddSprays(ListSecond, Widest, ListSprays);
        }

        // The spray of the twig's own limb whose middle is nearest it, or null when its limb has none.
        static TreeCardSpray GetNearestSpray(List<TreeCardSpray> ListSprays, TreeBakePiece Twig)
        {
            TreeCardSpray NearestSpray = null;
            float NearestDistance = float.MaxValue;
            foreach (TreeCardSpray Spray in ListSprays)
            {
                if (Spray.Limb != Twig.Limb)
                {
                    continue;
                }

                float Distance = Vector3.Distance(Twig.Center, Spray.Frame.Middle);
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestSpray = Spray;
                }
            }
            return NearestSpray;
        }

        // Sizes every tile from the atlas's texel and lays them in shelves on the smallest atlas that holds them, coarsening the texel
        // when even the largest atlas does not. Returns the atlas's size.
        static int PackTiles(List<TreeCardQuad> ListQuads, float AtlasTexel)
        {
            float Texel = AtlasTexel;
            while (true)
            {
                long Area = 0;
                foreach (TreeCardQuad Quad in ListQuads)
                {
                    Quad.SetTexel(Texel);
                    Area += Convert.ToInt64(Quad.Width + Gutter) * (Quad.Height + Gutter);
                }

                int AtlasSize = SmallestAtlas;
                while (AtlasSize < LargestAtlas && Area > Convert.ToInt64(AtlasSize) * AtlasSize * FilledShare)
                {
                    AtlasSize *= 2;
                }

                if (Area <= Convert.ToInt64(AtlasSize) * AtlasSize * FilledShare && PlaceTiles(ListQuads, AtlasSize))
                {
                    return AtlasSize;
                }
                Texel *= 1.1f;
            }
        }

        // Shelves from the tallest tile down; false when they run past the atlas's bottom.
        static bool PlaceTiles(List<TreeCardQuad> ListQuads, int AtlasSize)
        {
            float[] ArrayTallness = new float[ListQuads.Count];
            TreeCardQuad[] ArrayQuads = ListQuads.ToArray();
            for (int Q = 0; Q < ArrayQuads.Length; Q++)
            {
                ArrayTallness[Q] = -ArrayQuads[Q].Height;
            }
            Array.Sort(ArrayTallness, ArrayQuads);

            int ShelfX = Gutter / 2;
            int ShelfY = Gutter / 2;
            int ShelfHeight = 0;
            foreach (TreeCardQuad Quad in ArrayQuads)
            {
                if (ShelfX + Quad.Width + Gutter / 2 > AtlasSize)
                {
                    ShelfX = Gutter / 2;
                    ShelfY += ShelfHeight + Gutter;
                    ShelfHeight = 0;
                }
                if (Quad.Width + Gutter > AtlasSize || ShelfY + Quad.Height + Gutter / 2 > AtlasSize)
                {
                    return false;
                }

                Quad.TileX = ShelfX;
                Quad.TileY = ShelfY;
                ShelfX += Quad.Width + Gutter;
                ShelfHeight = Math.Max(ShelfHeight, Quad.Height);
            }
            return true;
        }

        // Draws the spray's pieces onto the quad's tile, seen from the side its normal points to, Supersample samples along each side of
        // a texel. A sample keeps the nearest piece whose texel covers it; a tile texel takes its samples' mean color, and as its alpha
        // twice their share covered, so leaves narrower than a texel still pass the leaf shader's cut.
        static void DrawQuad(TreeCardQuad Quad, Dictionary<string, TreeCardImage> DicImageByMaterial, byte[] ArrayAtlas, bool[] ArrayFilled, int AtlasSize)
        {
            int SampleWidth = Quad.Width * Supersample;
            int SampleHeight = Quad.Height * Supersample;
            float SampleTexel = Quad.Texel / Supersample;
            float[] ArrayDepth = new float[SampleWidth * SampleHeight];
            Color[] ArraySample = new Color[SampleWidth * SampleHeight];
            for (int D = 0; D < ArrayDepth.Length; D++)
            {
                ArrayDepth[D] = float.MinValue;
            }

            foreach (TreeBakePiece SprayPiece in Quad.Spray.ListPieces)
            {
                TreeCardImage PieceImage = DicImageByMaterial[SprayPiece.MaterialName];
                Vector3[] ArrayProjected = new Vector3[SprayPiece.ArrayPositions.Length];
                for (int P = 0; P < ArrayProjected.Length; P++)
                {
                    Vector3 Offset = SprayPiece.ArrayPositions[P] - Quad.Corner;
                    ArrayProjected[P] = new Vector3(Vector3.Dot(Offset, Quad.AxisU) / SampleTexel, Vector3.Dot(Offset, Quad.AxisV) / SampleTexel, Vector3.Dot(Offset, Quad.Normal));
                }

                for (int I = 0; I + 2 < SprayPiece.ArrayIndices.Length; I += 3)
                {
                    int First = SprayPiece.ArrayIndices[I];
                    int Second = SprayPiece.ArrayIndices[I + 1];
                    int Third = SprayPiece.ArrayIndices[I + 2];
                    DrawTriangle(ArrayProjected[First], ArrayProjected[Second], ArrayProjected[Third], SprayPiece.ArrayTexcoords[First], SprayPiece.ArrayTexcoords[Second],
                        SprayPiece.ArrayTexcoords[Third], PieceImage, ArrayDepth, ArraySample, SampleWidth, SampleHeight);
                }
            }

            int SampleCount = Supersample * Supersample;
            for (int Y = 0; Y < Quad.Height; Y++)
            {
                for (int X = 0; X < Quad.Width; X++)
                {
                    int Covered = 0;
                    int Red = 0;
                    int Green = 0;
                    int Blue = 0;
                    for (int SY = 0; SY < Supersample; SY++)
                    {
                        for (int SX = 0; SX < Supersample; SX++)
                        {
                            int Sample = (Y * Supersample + SY) * SampleWidth + X * Supersample + SX;
                            if (ArrayDepth[Sample] > float.MinValue)
                            {
                                Covered++;
                                Red += ArraySample[Sample].R;
                                Green += ArraySample[Sample].G;
                                Blue += ArraySample[Sample].B;
                            }
                        }
                    }

                    if (Covered == 0)
                    {
                        continue;
                    }

                    int AtlasTexel = (Quad.TileY + Y) * AtlasSize + Quad.TileX + X;
                    ArrayAtlas[AtlasTexel * 4] = Convert.ToByte(Red / Covered);
                    ArrayAtlas[AtlasTexel * 4 + 1] = Convert.ToByte(Green / Covered);
                    ArrayAtlas[AtlasTexel * 4 + 2] = Convert.ToByte(Blue / Covered);
                    ArrayAtlas[AtlasTexel * 4 + 3] = Convert.ToByte(Math.Min(255, Covered * 510 / SampleCount));
                    ArrayFilled[AtlasTexel] = true;
                }
            }
        }

        // Fills the samples inside the triangle whose image texel covers them, nearer ones over farther ones. Positions are in samples
        // across the tile, with their depth toward the viewer in Z.
        static void DrawTriangle(Vector3 First, Vector3 Second, Vector3 Third, Vector2 FirstUv, Vector2 SecondUv, Vector2 ThirdUv, TreeCardImage PieceImage, float[] ArrayDepth,
            Color[] ArraySample, int SampleWidth, int SampleHeight)
        {
            float Area = GetEdge(First, Second, Third.X, Third.Y);
            if (Math.Abs(Area) < 1e-8f)
            {
                return;
            }

            int Left = Math.Max(0, Convert.ToInt32(Math.Floor(Math.Min(First.X, Math.Min(Second.X, Third.X)))));
            int Right = Math.Min(SampleWidth - 1, Convert.ToInt32(Math.Ceiling(Math.Max(First.X, Math.Max(Second.X, Third.X)))));
            int Top = Math.Max(0, Convert.ToInt32(Math.Floor(Math.Min(First.Y, Math.Min(Second.Y, Third.Y)))));
            int Bottom = Math.Min(SampleHeight - 1, Convert.ToInt32(Math.Ceiling(Math.Max(First.Y, Math.Max(Second.Y, Third.Y)))));
            for (int Y = Top; Y <= Bottom; Y++)
            {
                float SampleY = Y + 0.5f;
                for (int X = Left; X <= Right; X++)
                {
                    float SampleX = X + 0.5f;
                    float FirstWeight = GetEdge(Second, Third, SampleX, SampleY) / Area;
                    float SecondWeight = GetEdge(Third, First, SampleX, SampleY) / Area;
                    float ThirdWeight = GetEdge(First, Second, SampleX, SampleY) / Area;
                    if (FirstWeight < 0f || SecondWeight < 0f || ThirdWeight < 0f)
                    {
                        continue;
                    }

                    int Sample = Y * SampleWidth + X;
                    float Depth = First.Z * FirstWeight + Second.Z * SecondWeight + Third.Z * ThirdWeight;
                    if (Depth <= ArrayDepth[Sample])
                    {
                        continue;
                    }

                    Color SourceTexel = PieceImage.GetTexel(FirstUv * FirstWeight + SecondUv * SecondWeight + ThirdUv * ThirdWeight);
                    if (SourceTexel.A < CoveredAlpha)
                    {
                        continue;
                    }

                    ArrayDepth[Sample] = Depth;
                    ArraySample[Sample] = SourceTexel;
                }
            }
        }

        // Twice the signed area of the triangle Start, End, (X, Y).
        static float GetEdge(Vector3 Start, Vector3 End, float X, float Y)
        {
            return (End.X - Start.X) * (Y - Start.Y) - (End.Y - Start.Y) * (X - Start.X);
        }

        // Gives each empty texel the mean color of its filled neighbors, a ring per pass, leaving its alpha at zero.
        static void Dilate(byte[] ArrayAtlas, bool[] ArrayFilled, int AtlasSize)
        {
            bool[] ArrayFilledBefore = new bool[ArrayFilled.Length];
            for (int P = 0; P < DilationPasses; P++)
            {
                Array.Copy(ArrayFilled, ArrayFilledBefore, ArrayFilled.Length);
                for (int Y = 0; Y < AtlasSize; Y++)
                {
                    for (int X = 0; X < AtlasSize; X++)
                    {
                        int Texel = Y * AtlasSize + X;
                        if (ArrayFilledBefore[Texel])
                        {
                            continue;
                        }

                        int Count = 0;
                        int Red = 0;
                        int Green = 0;
                        int Blue = 0;
                        for (int N = 0; N < 4; N++)
                        {
                            int NeighborX = X;
                            int NeighborY = Y;
                            if (N == 0)
                            {
                                NeighborX--;
                            }
                            else if (N == 1)
                            {
                                NeighborX++;
                            }
                            else if (N == 2)
                            {
                                NeighborY--;
                            }
                            else
                            {
                                NeighborY++;
                            }

                            if (NeighborX < 0 || NeighborY < 0 || NeighborX >= AtlasSize || NeighborY >= AtlasSize)
                            {
                                continue;
                            }

                            int Neighbor = NeighborY * AtlasSize + NeighborX;
                            if (!ArrayFilledBefore[Neighbor])
                            {
                                continue;
                            }

                            Count++;
                            Red += ArrayAtlas[Neighbor * 4];
                            Green += ArrayAtlas[Neighbor * 4 + 1];
                            Blue += ArrayAtlas[Neighbor * 4 + 2];
                        }

                        if (Count == 0)
                        {
                            continue;
                        }

                        ArrayAtlas[Texel * 4] = Convert.ToByte(Red / Count);
                        ArrayAtlas[Texel * 4 + 1] = Convert.ToByte(Green / Count);
                        ArrayAtlas[Texel * 4 + 2] = Convert.ToByte(Blue / Count);
                        ArrayFilled[Texel] = true;
                    }
                }
            }
        }

        // The quad's four corners on its tile. The whole quad sways with its limb; its picture does not flutter.
        static void AddQuad(TreeMaterialMesh Target, TreeCardQuad Quad, int AtlasSize)
        {
            Vector3 Across = Quad.AxisU * (Quad.Width * Quad.Texel);
            Vector3 Down = Quad.AxisV * (Quad.Height * Quad.Texel);
            Vector3[] ArrayCorners = new Vector3[] { Quad.Corner, Quad.Corner + Across, Quad.Corner + Across + Down, Quad.Corner + Down };
            float Left = Convert.ToSingle(Quad.TileX) / AtlasSize;
            float Right = Convert.ToSingle(Quad.TileX + Quad.Width) / AtlasSize;
            float Top = Convert.ToSingle(Quad.TileY) / AtlasSize;
            float Bottom = Convert.ToSingle(Quad.TileY + Quad.Height) / AtlasSize;
            Vector2[] ArrayUv = new Vector2[] { new Vector2(Left, Top), new Vector2(Right, Top), new Vector2(Right, Bottom), new Vector2(Left, Bottom) };
            int FirstVertex = Target.ListPositions.Count;
            for (int C = 0; C < 4; C++)
            {
                Target.ListPositions.Add(ArrayCorners[C]);
                Target.ListNormals.Add(Quad.Normal);
                Target.ListTexcoords.Add(ArrayUv[C]);
                Vector4 Wind = new Vector4(0f, Quad.Spray.LimbPhase, 0f, 0f);
                if (Quad.Spray.Limb >= 0)
                {
                    Wind.X = Vector3.Distance(ArrayCorners[C], Quad.Spray.LimbAttach);
                }
                Target.ListWind.Add(Wind);
            }
            Target.ListIndices.Add(FirstVertex);
            Target.ListIndices.Add(FirstVertex + 1);
            Target.ListIndices.Add(FirstVertex + 2);
            Target.ListIndices.Add(FirstVertex);
            Target.ListIndices.Add(FirstVertex + 2);
            Target.ListIndices.Add(FirstVertex + 3);
        }
    }
}
