using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Grows a tree from its SpeedTreeDefinition as SpeedTreeRT's CTreeEngine::Compute (8287FEC0) does, and holds what the game keeps in globals while it grows:
    /// the random generators and table, the counters shared by every branch, the leaves and the fronds; then builds the branch and leaf levels of detail, the fronds' geometry (CFrondEngine::Compute) and the leaf cards, and moves the leaf and frond texture coordinates into the composite map.
    /// </summary>
    public sealed class SpeedTreeGrowth
    {
        private const int RandomTableSize = 1000;
        private const float StemAngle = 60f;
        private const double MinimumStemLength = 0.0001;
        private const float MinimumTangentLength = 0.5f;
        private const float LeafColorScale = 255f;

        public readonly SpeedTreeDefinition Definition;
        public readonly SpeedTreeRandom Random;
        public readonly SpeedTreeCrtRandom CrtRandom;
        public readonly float[] ArrayRandomTable;
        public float TreeSize;
        public int WindIndexCounter;
        public int RingTableCounter;
        public int ChildProbabilityCounter;
        public int LeafRotationCounter;
        public readonly List<int> ListLeafTextureChoice;
        public readonly List<int> ListBlossomTextureChoice;
        public readonly List<SpeedTreeLeaf> ListLeaf;
        public readonly List<SpeedTreeLeaf> ListBranchLeaf;
        public readonly List<SpeedTreeFrond> ListFrond;
        public readonly SpeedTreeIndexedGeometry BranchGeometry;
        public readonly SpeedTreeLeafReduction LeafReduction;
        public readonly SpeedTreeFrondGeometry FrondGeometry;
        public readonly SpeedTreeLeafGeometry LeafGeometry;
        public readonly SpeedTreeBoundingBox BoundingBox;
        public SpeedTreeBranch Root;

        public SpeedTreeGrowth(SpeedTreeDefinition Definition)
        {
            this.Definition = Definition;
            Random = new SpeedTreeRandom();
            CrtRandom = new SpeedTreeCrtRandom();
            ArrayRandomTable = new float[RandomTableSize];
            ListLeafTextureChoice = new List<int>();
            ListBlossomTextureChoice = new List<int>();
            ListLeaf = new List<SpeedTreeLeaf>();
            ListBranchLeaf = new List<SpeedTreeLeaf>();
            ListFrond = new List<SpeedTreeFrond>();
            BranchGeometry = new SpeedTreeIndexedGeometry(false);
            LeafReduction = new SpeedTreeLeafReduction();
            FrondGeometry = new SpeedTreeFrondGeometry();
            LeafGeometry = new SpeedTreeLeafGeometry();
            BoundingBox = new SpeedTreeBoundingBox();
        }

        /// <summary>
        /// Grows the tree with Seed, the SPT's own seed unless the game asks for another one.
        /// </summary>
        public void Compute(int Seed)
        {
            Random.Reseed(Seed);
            for (int T = 0; T < RandomTableSize; ++T)
            {
                ArrayRandomTable[T] = Random.GetUniform(0f, 1f);
            }

            Random.Reseed(Seed);
            TreeSize = Random.GetUniform(Definition.Size - Definition.SizeVariance, Definition.Size + Definition.SizeVariance);
            CrtRandom.Seed(Definition.FlareSeed);
            Random.Reseed(Seed);
            WindIndexCounter = Seed;
            RingTableCounter = 0;
            ChildProbabilityCounter = 0;
            BranchGeometry.Clear();
            BranchGeometry.SetLodCount(Definition.BranchLodCount & 0xffff);
            ListLeaf.Clear();
            ListBranchLeaf.Clear();
            ListFrond.Clear();
            SpeedTreeMatrix3 RootMatrix = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateZRotation(Definition.RootRotation), SpeedTreeMatrix3.Identity);
            Root = new SpeedTreeBranch(null);
            Root.Compute(this, TreeSize, 0f, 1f, 1f, -1f, Seed, 0, Vector3.Zero, RootMatrix, Vector3.UnitZ, Seed, Definition.FlareSeed, false);
            CreateBranchLods();
            LeafReduction.Compute(Definition, ListLeaf, Random);
            FrondGeometry.Compute(Definition.Frond, ListFrond, Random);
            LeafGeometry.Compute(Definition, LeafReduction, Random);
            List<Vector2[]> ListFrondRegion = Definition.CompositeMap.ListFrondRegion;
            for (int R = 0; R < ListFrondRegion.Count; ++R)
            {
                FrondGeometry.Geometry.MapBaseTexcoordsToRegion(Convert.ToByte(R & 0xFF), ListFrondRegion[R]);
            }

            LeafGeometry.PoseCards(Definition);
            BoundingBox.Compute(this);
        }

        /// <summary>
        /// The branches drawn at each level of detail and their strips (8287E760). The largest branches by RadiusLengthSum come first, then the others by a key
        /// that blends their size toward the largest size by a random amount; each level draws branches from the front of that order until their sizes reach its share
        /// of the total size. The first level's strips are rebuilt here, the order of the branches' strips following this ranking.
        /// </summary>
        private void CreateBranchLods()
        {
            List<SpeedTreeBranch> ListBranch = new List<SpeedTreeBranch>();
            if (BranchGeometry.ListPosition.Count != 0)
            {
                Root.AddBranchesInOrder(ListBranch);
            }

            float TotalSize = 0f;
            float LargestSize = 0f;
            foreach (SpeedTreeBranch ActiveBranch in ListBranch)
            {
                float BranchSize = ActiveBranch.RadiusLengthSum;
                if (!(BranchSize >= 0f))
                {
                    BranchSize = 0f;
                }

                TotalSize = BranchSize + TotalSize;
                if (BranchSize > LargestSize)
                {
                    LargestSize = BranchSize;
                }
            }

            List<int> ListRankedBranch = new List<int>();
            List<int> ListKeptBranch = new List<int>();
            List<float> ListLodKey = new List<float>();
            for (int B = 0; B < ListBranch.Count; ++B)
            {
                ListRankedBranch.Add(B);
            }

            float KeptSizeThreshold = 1f - Definition.KeptBranchSizeFraction;
            for (int B = 0; B < ListRankedBranch.Count; ++B)
            {
                SpeedTreeBranch RankedBranch = ListBranch[ListRankedBranch[B]];
                float BranchSize = RankedBranch.RadiusLengthSum;
                if (BranchSize > KeptSizeThreshold * LargestSize)
                {
                    ListKeptBranch.Add(ListRankedBranch[B]);
                    ListRankedBranch.RemoveAt(B);
                    --B;
                }
                else
                {
                    float Randomness = Random.GetUniform(0f, Definition.BranchLodSizeRandomness);
                    float LodKey = (1f - Randomness) * BranchSize + Randomness * LargestSize;
                    if (!(LodKey > 0f))
                    {
                        LodKey = 0f;
                    }

                    RankedBranch.LodKey = LodKey;
                }
            }

            foreach (SpeedTreeBranch ActiveBranch in ListBranch)
            {
                ListLodKey.Add(ActiveBranch.LodKey);
            }

            SpeedTreeLodSort.Sort(ListRankedBranch, ListLodKey);
            SpeedTreeLodSort.Sort(ListKeptBranch, ListLodKey);
            foreach (int KeptBranch in ListKeptBranch)
            {
                ListRankedBranch.Insert(0, KeptBranch);
            }

            int LodCount = Definition.BranchLodCount;
            for (int L = 0; L < LodCount; ++L)
            {
                if (L == 0)
                {
                    BranchGeometry.ClearLodStrips(0);
                }

                float SizeFraction = 1f;
                if (LodCount >= 2)
                {
                    float LodPosition = Convert.ToSingle(L) / Convert.ToSingle(LodCount - 1);
                    SizeFraction = LodPosition * (Definition.LastBranchLodSizeFraction - Definition.FirstBranchLodSizeFraction) + Definition.FirstBranchLodSizeFraction;
                }

                float TargetSize = SizeFraction * TotalSize;
                float LodSize = 0f;
                int LodBranchCount = 0;
                while (LodBranchCount < ListRankedBranch.Count && !(LodSize >= TargetSize))
                {
                    LodSize = ListBranch[ListRankedBranch[LodBranchCount]].RadiusLengthSum + LodSize;
                    ++LodBranchCount;
                }

                if (L == 0 && LodBranchCount == 0)
                {
                    BranchGeometry.SetEmptyStrip(0);
                }
                else
                {
                    for (int B = 0; B < LodBranchCount; ++B)
                    {
                        ListBranch[ListRankedBranch[B]].CreateLodStrip(BranchGeometry, L);
                    }
                }
            }
        }

        /// <summary>
        /// The texture choices of the leaves and of the blossoms (82874D80): each texture is listed twice, as 2 * index and 2 * index + 1.
        /// </summary>
        public void FillLeafTextureChoices()
        {
            ListLeafTextureChoice.Clear();
            ListBlossomTextureChoice.Clear();
            for (int T = 0; T < Definition.Leaf.ListTexture.Count; ++T)
            {
                if (Definition.Leaf.ListTexture[T].IsBlossom)
                {
                    ListBlossomTextureChoice.Add(T * 2);
                    ListBlossomTextureChoice.Add(T * 2 + 1);
                }
                else
                {
                    ListLeafTextureChoice.Add(T * 2);
                    ListLeafTextureChoice.Add(T * 2 + 1);
                }
            }
        }

        /// <summary>
        /// Starts the record of a branch grown as a frond (828912B8).
        /// </summary>
        public void StartFrond(int SectionCount)
        {
            ListFrond.Add(new SpeedTreeFrond(SectionCount));
        }

        /// <summary>
        /// Adds a section to the frond being grown (82889B60).
        /// </summary>
        public void AddFrondSection(SpeedTreeSection SourceSection, int PrimaryWindIndex, int SecondaryWindIndex)
        {
            SpeedTreeFrond ActiveFrond = ListFrond[ListFrond.Count - 1];
            ActiveFrond.ListSection.Add(new SpeedTreeFrondSection(SourceSection, PrimaryWindIndex, SecondaryWindIndex));
        }

        /// <summary>
        /// Finishes the frond being grown (82888DD8): its length along its sections, then a texture, the blade width and an angle,
        /// turned the other way on every other frond.
        /// </summary>
        public void FinishFrond(float BaseRadius)
        {
            SpeedTreeFrond ActiveFrond = ListFrond[ListFrond.Count - 1];
            float FrondLength = 0f;
            for (int S = 0; S < ActiveFrond.ListSection.Count - 1; ++S)
            {
                float StretchLength = SpeedTreeVector.GetApproximateDistance(ActiveFrond.ListSection[S].Position, ActiveFrond.ListSection[S + 1].Position);
                FrondLength = FrondLength + StretchLength;
            }

            ActiveFrond.Length = FrondLength;
            List<SpeedTreeFrondTexture> ListFrondTexture = Definition.Frond.ListTexture;
            if (ListFrondTexture.Count != 0)
            {
                uint TextureDraw = Convert.ToUInt32(Math.Truncate(Random.GetUniform(0f, 100000f)));
                ActiveFrond.TextureIndex = Convert.ToByte(TextureDraw % Convert.ToUInt32(ListFrondTexture.Count) & 0xFF);
                SpeedTreeFrondTexture FrondTexture = ListFrondTexture[ActiveFrond.TextureIndex];
                float BladeWidth = (FrondTexture.AspectRatio * FrondLength) * 0.5f;
                ActiveFrond.Width = FrondTexture.SizeScale * BladeWidth;
                float BladeAngle = Random.GetUniform(FrondTexture.MinimumAngle, FrondTexture.MaximumAngle);
                if ((ListFrond.Count & 1) == 1)
                {
                    BladeAngle = BladeAngle * -1f;
                }

                ActiveFrond.Angle = BladeAngle;
            }
            else
            {
                ActiveFrond.TextureIndex = 0;
                ActiveFrond.Angle = 0f;
                ActiveFrond.Width = FrondLength * 0.5f;
            }

            ActiveFrond.RadiusScaledLength = FrondLength * BaseRadius;
        }

        /// <summary>
        /// Places a leaf on a branch of the level before the last (82875E48): at the end of a short stem rolled at random around the branch and leaning 60 degrees
        /// from it, its normal pointing along the branch or away from the base of an ancestor.
        /// </summary>
        public void AddLeaf(SpeedTreeBranch HostBranch, int LeafLevel, float Size, float ParentPosition, float PrimaryWindWeight, float SecondaryWindWeight,
            Vector3 StemStart, SpeedTreeSection HostSection, int PrimaryWindIndex, int SecondaryWindIndex)
        {
            SpeedTreeBranchLevel LeafLevelInfo = Definition.ListBranchLevel[LeafLevel];
            float StemLength = (LeafLevelInfo.Length.Evaluate(ParentPosition, false, Random) * Size) / Convert.ToSingle(LeafLevelInfo.LengthSegmentCount);
            float Roll = Random.GetUniform(-180f, 180f);
            Vector3 RollAxis = HostSection.Matrix.TransformColumn(HostSection.Direction);
            SpeedTreeMatrix3 StemFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateAxisRotation(Roll, RollAxis), HostSection.Matrix);
            StemFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateYRotation(StemAngle), StemFrame);
            Vector3 StemDirection = StemFrame.TransformRow(Vector3.UnitX);
            Vector3 LeafPosition = StemStart + StemDirection * StemLength;
            Vector3 StemVector = SpeedTreeVector.Normalize(LeafPosition - StemStart);
            Vector3 LeafNormal = StemVector;
            if (HostBranch.ListSection.Count != 0)
            {
                int NormalCenterDepth = Definition.Leaf.NormalCenterDepth;
                if (NormalCenterDepth == 0)
                {
                    int NormalSectionIndex = Convert.ToInt32(Math.Truncate((Convert.ToDouble(HostBranch.ListSection.Count) - 1.0) * Convert.ToDouble(ParentPosition)));
                    LeafNormal = HostBranch.ListSection[NormalSectionIndex].Direction;
                }
                else
                {
                    Vector3 NormalCenter = HostBranch.ListSection[0].Position;
                    SpeedTreeBranch CenterBranch = HostBranch;
                    int WalkedLevelCount = 0;
                    while (WalkedLevelCount < NormalCenterDepth - 1)
                    {
                        CenterBranch = CenterBranch.Parent;
                        ++WalkedLevelCount;
                        if (CenterBranch == null)
                        {
                            break;
                        }
                    }

                    if (CenterBranch != null)
                    {
                        NormalCenter = CenterBranch.ListSection[0].Position;
                    }

                    LeafNormal = LeafPosition - NormalCenter;
                }
            }

            LeafNormal = SpeedTreeVector.Normalize(LeafNormal);
            CreateLeaf(HostBranch, ParentPosition, PrimaryWindWeight, SecondaryWindWeight, LeafPosition, StemVector, LeafNormal, PrimaryWindIndex, SecondaryWindIndex);
        }

        /// <summary>
        /// Creates the leaf at LeafPosition (82874F10) unless it would overlap another one: picks a blossom or leaf texture, dims it toward the inside of the tree,
        /// builds its frame from the normal, and gives each corner its normal and color.
        /// </summary>
        private void CreateLeaf(SpeedTreeBranch HostBranch, float ParentPosition, float PrimaryWindWeight, float SecondaryWindWeight, Vector3 LeafPosition, Vector3 StemVector,
            Vector3 LeafNormal, int PrimaryWindIndex, int SecondaryWindIndex)
        {
            SpeedTreeLeafSettings Leaf = Definition.Leaf;
            if (Leaf.ListTexture.Count == 0)
            {
                return;
            }

            bool IsBlossom = false;
            if (ListBlossomTextureChoice.Count != 0)
            {
                IsBlossom = IsBlossomPlaced(HostBranch, ParentPosition);
            }

            int TextureIndex;
            if (IsBlossom)
            {
                TextureIndex = GetTextureChoice(ListBlossomTextureChoice, 100000f);
            }
            else
            {
                if (ListLeafTextureChoice.Count == 0)
                {
                    return;
                }

                TextureIndex = GetTextureChoice(ListLeafTextureChoice, 1000000f);
            }

            SpeedTreeLeafTexture LeafTexture = Leaf.ListTexture[TextureIndex / 2];
            if (Leaf.CollisionMode == SpeedTreeLeafSettings.CollisionModeBranch && IsLeafOverlapping(LeafPosition, LeafTexture, ListBranchLeaf))
            {
                return;
            }

            if (Leaf.CollisionMode == SpeedTreeLeafSettings.CollisionModeTree && IsLeafOverlapping(LeafPosition, LeafTexture, ListLeaf))
            {
                return;
            }

            float Dimming = 1f;
            if (Leaf.IsDimmingEnabled)
            {
                float DimmingPosition = ParentPosition;
                SpeedTreeBranch Ancestor = HostBranch;
                int WalkedLevelCount = 0;
                while (Ancestor != null && WalkedLevelCount < Leaf.NormalCenterDepth)
                {
                    DimmingPosition = Ancestor.PositionOnParent * DimmingPosition;
                    Ancestor = Ancestor.Parent;
                    ++WalkedLevelCount;
                }

                Dimming = (1f - Leaf.DimmingAmount) * (1f - DimmingPosition) + DimmingPosition;
            }

            SpeedTreeLeaf NewLeaf = new SpeedTreeLeaf();
            int RockingDraw = Convert.ToInt32(Math.Truncate(Random.GetUniform(0f, 10000f)));
            NewLeaf.RockingGroup = RockingDraw % SpeedTreeLeafSettings.RockingGroupCount;
            NewLeaf.Dimming = Convert.ToInt32(Math.Truncate(Dimming * LeafColorScale)) & 0xFF;
            NewLeaf.Position = LeafPosition;
            NewLeaf.TextureIndex = TextureIndex;
            NewLeaf.PrimaryWindWeight = GetClampedPrimaryWindWeight(PrimaryWindWeight);
            NewLeaf.SecondaryWindWeight = GetClampedSecondaryWindWeight(SecondaryWindWeight);
            NewLeaf.PrimaryWindIndex = PrimaryWindIndex;
            NewLeaf.SecondaryWindIndex = SecondaryWindIndex;
            SetLeafFrame(NewLeaf, LeafTexture, StemVector, LeafNormal);
            float ColorOffset = Random.GetUniform(-LeafTexture.ColorVariance, LeafTexture.ColorVariance);
            Vector3 LeafColor = new Vector3(LeafTexture.Color.X + ColorOffset, LeafTexture.Color.Y + ColorOffset, LeafTexture.Color.Z + ColorOffset);
            for (int C = 0; C < SpeedTreeLeaf.CornerCount; ++C)
            {
                NewLeaf.ArrayCornerColor[C] = SpeedTreeLeaf.GetPackedColor(LeafColor, NewLeaf.Dimming);
            }

            ListLeaf.Add(NewLeaf);
            if (Leaf.CollisionMode == SpeedTreeLeafSettings.CollisionModeBranch)
            {
                ListBranchLeaf.Add(NewLeaf);
            }
        }

        /// <summary>
        /// One of ListChoice's texture choices, drawn from [0, DrawRange) when there is more than one.
        /// </summary>
        private int GetTextureChoice(List<int> ListChoice, float DrawRange)
        {
            int ChoiceIndex = 0;
            if (ListChoice.Count > 1)
            {
                uint ChoiceDraw = Convert.ToUInt32(Math.Truncate(Random.GetUniform(0f, DrawRange)));
                ChoiceIndex = Convert.ToInt32(ChoiceDraw % Convert.ToUInt32(ListChoice.Count));
            }

            return ListChoice[ChoiceIndex];
        }

        /// <summary>
        /// Whether a leaf becomes a blossom (828700F0): the position of the host branch, or of its ancestor BlossomDepth - 1 levels up, must be past the threshold
        /// (before it for a negative threshold), then a draw must fall within the blossom probability.
        /// </summary>
        private bool IsBlossomPlaced(SpeedTreeBranch HostBranch, float ParentPosition)
        {
            SpeedTreeLeafSettings Leaf = Definition.Leaf;
            float BlossomPosition = ParentPosition;
            if (Leaf.BlossomDepth != 0 && HostBranch != null)
            {
                SpeedTreeBranch Ancestor = HostBranch;
                int WalkedLevelCount = 1;
                while (Ancestor.Parent != null && WalkedLevelCount < Leaf.BlossomDepth)
                {
                    Ancestor = Ancestor.Parent;
                    ++WalkedLevelCount;
                }

                BlossomPosition = Ancestor.PositionOnParent;
            }

            if (Leaf.BlossomThreshold >= 0f)
            {
                if (!(BlossomPosition > Leaf.BlossomThreshold))
                {
                    return false;
                }
            }
            else if (!(BlossomPosition < -Leaf.BlossomThreshold))
            {
                return false;
            }

            float BlossomDraw = Random.GetUniform(0f, 1f);
            return BlossomDraw <= Leaf.BlossomProbability;
        }

        /// <summary>
        /// Whether a leaf at LeafPosition would fall within the collision reach of a leaf of ListPlacedLeaf on every axis (82870F20).
        /// </summary>
        private bool IsLeafOverlapping(Vector3 LeafPosition, SpeedTreeLeafTexture LeafTexture, List<SpeedTreeLeaf> ListPlacedLeaf)
        {
            Vector2 PlacementSize = LeafTexture.GetPlacementSize(Definition.Size);
            float LargestSide = PlacementSize.Y;
            if (PlacementSize.X > PlacementSize.Y)
            {
                LargestSide = PlacementSize.X;
            }

            float Reach = Definition.Leaf.CollisionScale * LargestSide;
            for (int L = ListPlacedLeaf.Count - 1; L >= 0; --L)
            {
                Vector3 PlacedPosition = ListPlacedLeaf[L].Position;
                bool IsWithinX = LeafPosition.X < PlacedPosition.X + Reach && LeafPosition.X > PlacedPosition.X - Reach;
                bool IsWithinY = LeafPosition.Y < PlacedPosition.Y + Reach && LeafPosition.Y > PlacedPosition.Y - Reach;
                bool IsWithinZ = LeafPosition.Z < PlacedPosition.Z + Reach && LeafPosition.Z > PlacedPosition.Z - Reach;
                if (IsWithinX && IsWithinY && IsWithinZ)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The leaf's normal, tangent and binormal: the normal leans toward the stem by the texture's color variance, mesh leaves turn up and around it,
        /// and with four corner normals each corner leans away from the card's center by the corner angle.
        /// </summary>
        private void SetLeafFrame(SpeedTreeLeaf NewLeaf, SpeedTreeLeafTexture LeafTexture, Vector3 StemVector, Vector3 LeafNormal)
        {
            SpeedTreeLeafSettings Leaf = Definition.Leaf;
            Vector3 Up = Vector3.UnitZ;
            Vector3 Normal = LeafNormal;
            if (Convert.ToDouble(SpeedTreeVector.GetApproximateSquareRoot(SpeedTreeVector.Dot(StemVector, StemVector))) >= MinimumStemLength)
            {
                Normal = LeafNormal + (StemVector - LeafNormal) * LeafTexture.ColorVariance;
            }

            Normal = SpeedTreeVector.Normalize(Normal);
            Vector3 CardNormal = Normal;
            if (LeafTexture.IsMeshLeaf)
            {
                Normal = SpeedTreeVector.Normalize(Normal + (Up - Normal) * LeafTexture.MeshUpAlignment);
            }

            Vector3 Tangent = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(Normal, Up));
            Vector3 Binormal = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(Tangent, Normal));
            if (SpeedTreeVector.GetApproximateSquareRoot(SpeedTreeVector.Dot(Tangent, Tangent)) < MinimumTangentLength)
            {
                Binormal = SpeedTreeVector.Normalize(new Vector3(-CardNormal.X, -CardNormal.Y, 0f));
                Tangent = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(Normal, Binormal));
            }

            if (LeafTexture.IsMeshLeaf && LeafTexture.MeshRandomRotation != 0f)
            {
                SpeedTreeMatrix3 MeshFrame = CreateRowMatrix(Tangent, Binormal, Normal);
                int TableIndex = LeafRotationCounter % RandomTableSize;
                ++LeafRotationCounter;
                float MeshAngle = ((ArrayRandomTable[TableIndex] * 2f) * LeafTexture.MeshRandomRotation) - LeafTexture.MeshRandomRotation;
                MeshFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateZRotation(MeshAngle), MeshFrame);
                Tangent = new Vector3(MeshFrame.M11, MeshFrame.M12, MeshFrame.M13);
                Binormal = new Vector3(MeshFrame.M21, MeshFrame.M22, MeshFrame.M23);
                Normal = new Vector3(MeshFrame.M31, MeshFrame.M32, MeshFrame.M33);
            }

            if (!Leaf.IsFourCornerNormals || LeafTexture.IsMeshLeaf)
            {
                for (int C = 0; C < SpeedTreeLeaf.CornerCount; ++C)
                {
                    NewLeaf.ArrayCornerNormal[C] = Normal;
                    NewLeaf.ArrayCornerTangent[C] = Tangent;
                    NewLeaf.ArrayCornerBinormal[C] = Binormal;
                }

                return;
            }

            SpeedTreeMatrix3 CardFrame = CreateRowMatrix(Tangent, Binormal, Normal);
            float CornerAngle = Leaf.CornerNormalAngle;
            float CornerBlend = CornerAngle / 100f;
            Vector3 Down = new Vector3(0f, 0f, -1f);
            SetCornerFrame(NewLeaf, 0, CardFrame, -CornerAngle, Up, CornerBlend);
            SetCornerFrame(NewLeaf, 1, CardFrame, CornerAngle, Up, CornerBlend);
            SetCornerFrame(NewLeaf, 2, CardFrame, CornerAngle, Down, CornerBlend);
            SetCornerFrame(NewLeaf, 3, CardFrame, -CornerAngle, Down, CornerBlend);
        }

        /// <summary>
        /// One corner's frame: the card's normal turned about its binormal by CornerAngle, blended toward Target by CornerBlend.
        /// </summary>
        private static void SetCornerFrame(SpeedTreeLeaf NewLeaf, int Corner, SpeedTreeMatrix3 CardFrame, float CornerAngle, Vector3 Target, float CornerBlend)
        {
            SpeedTreeMatrix3 CornerFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateYRotation(CornerAngle), CardFrame);
            Vector3 CornerAxis = CornerFrame.TransformRow(Vector3.UnitZ);
            Vector3 CornerNormal = SpeedTreeVector.Normalize(CornerAxis + (Target - CornerAxis) * CornerBlend);
            Vector3 CornerTangent = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(CornerNormal, Vector3.UnitZ));
            NewLeaf.ArrayCornerNormal[Corner] = CornerNormal;
            NewLeaf.ArrayCornerTangent[Corner] = CornerTangent;
            NewLeaf.ArrayCornerBinormal[Corner] = SpeedTreeVector.Normalize(SpeedTreeVector.Cross(CornerTangent, CornerNormal));
        }

        private static SpeedTreeMatrix3 CreateRowMatrix(Vector3 FirstRow, Vector3 SecondRow, Vector3 ThirdRow)
        {
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = FirstRow.X;
            Result.M12 = FirstRow.Y;
            Result.M13 = FirstRow.Z;
            Result.M21 = SecondRow.X;
            Result.M22 = SecondRow.Y;
            Result.M23 = SecondRow.Z;
            Result.M31 = ThirdRow.X;
            Result.M32 = ThirdRow.Y;
            Result.M33 = ThirdRow.Z;
            return Result;
        }

        private static float GetClampedPrimaryWindWeight(float WindWeight)
        {
            float Clamped = WindWeight;
            if (!(Clamped < 1f))
            {
                Clamped = 1f;
            }

            if (!(Clamped > 0f))
            {
                Clamped = 0f;
            }

            return Clamped;
        }

        private static float GetClampedSecondaryWindWeight(float WindWeight)
        {
            float Clamped = 1f;
            if (WindWeight < 1f)
            {
                Clamped = WindWeight;
            }

            if (Clamped > 0f)
            {
                return Clamped;
            }

            return 0f;
        }
    }
}
