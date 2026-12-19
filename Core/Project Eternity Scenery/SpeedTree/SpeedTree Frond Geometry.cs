using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Builds the fronds' vertices and strips as SpeedTreeRT's CFrondEngine::Compute (828913A0) does: ranks the fronds for the levels of detail,
    /// builds the vertices of the fronds kept at full detail, as crossed blades or as an extruded profile, then the strips of each level of detail.
    /// </summary>
    public sealed class SpeedTreeFrondGeometry
    {
        private const float BladeTurnDegrees = 180f;
        private const float MinimumTangentLength = 0.1f;
        private const float TexcoordLengthScale = 0.999f;
        private const float LastLodLimit = -1f;

        public readonly SpeedTreeIndexedGeometry Geometry;
        public readonly List<List<SpeedTreeFrond>> ListLodFrond;
        private readonly SpeedTreeFrondProfile Profile;

        public SpeedTreeFrondGeometry()
        {
            Geometry = new SpeedTreeIndexedGeometry(true);
            ListLodFrond = new List<List<SpeedTreeFrond>>();
            Profile = new SpeedTreeFrondProfile();
        }

        public void Compute(SpeedTreeFrondSettings Settings, List<SpeedTreeFrond> ListFrond, SpeedTreeRandom Random)
        {
            Geometry.Clear();
            SelectLodFronds(Settings, ListFrond, Random);
            Geometry.SetLodCount(Settings.LodCount);
            if (ListLodFrond.Count == 0)
            {
                return;
            }

            List<SpeedTreeFrond> ListFullDetailFrond = ListLodFrond[0];
            if (Settings.Shape == SpeedTreeFrondSettings.ExtrusionShape)
            {
                foreach (SpeedTreeFrond ActiveFrond in ListFullDetailFrond)
                {
                    CreateExtrusionVertices(Settings, ActiveFrond, Random);
                }

                for (int L = 0; L < ListLodFrond.Count; ++L)
                {
                    for (int F = 0; F < ListLodFrond[L].Count; ++F)
                    {
                        SpeedTreeFrond LodFrond = ListLodFrond[L][F];
                        LodFrond.ProfileVertexCount = ListFullDetailFrond[F].ProfileVertexCount;
                        CreateExtrusionStrip(Settings, L, ListFullDetailFrond[F].FirstVertexIndex, LodFrond);
                    }
                }
            }
            else
            {
                foreach (SpeedTreeFrond ActiveFrond in ListFullDetailFrond)
                {
                    CreateBladeVertices(Settings, ActiveFrond);
                }

                for (int L = 0; L < ListLodFrond.Count; ++L)
                {
                    for (int F = 0; F < ListLodFrond[L].Count; ++F)
                    {
                        CreateBladeStrips(Settings, L, ListFullDetailFrond[F].FirstVertexIndex, ListLodFrond[L][F]);
                    }
                }
            }
        }

        /// <summary>
        /// The fronds drawn at each level of detail (82890190). The largest fronds come first, then the others by a key that blends their size toward the square
        /// of the largest size by a random amount; each level keeps fronds from the front of that order until their sizes reach its share of the total size.
        /// </summary>
        private void SelectLodFronds(SpeedTreeFrondSettings Settings, List<SpeedTreeFrond> ListFrond, SpeedTreeRandom Random)
        {
            float TotalSize = 0f;
            float LargestSize = 0f;
            foreach (SpeedTreeFrond ActiveFrond in ListFrond)
            {
                TotalSize = ActiveFrond.RadiusScaledLength + TotalSize;
                if (ActiveFrond.RadiusScaledLength > LargestSize)
                {
                    LargestSize = ActiveFrond.RadiusScaledLength;
                }
            }

            float LargestSizeSquared = LargestSize * LargestSize;
            List<int> ListRankedFrond = new List<int>();
            List<int> ListKeptFrond = new List<int>();
            List<float> ListLodKey = new List<float>();
            for (int F = 0; F < ListFrond.Count; ++F)
            {
                ListRankedFrond.Add(F);
            }

            float KeptSizeThreshold = 1f - Settings.KeptSizeFraction;
            for (int F = 0; F < ListRankedFrond.Count; ++F)
            {
                SpeedTreeFrond RankedFrond = ListFrond[ListRankedFrond[F]];
                float FrondSize = RankedFrond.RadiusScaledLength;
                if (FrondSize > KeptSizeThreshold * LargestSize)
                {
                    ListKeptFrond.Add(ListRankedFrond[F]);
                    ListRankedFrond.RemoveAt(F);
                    --F;
                }
                else
                {
                    float Randomness = Random.GetUniform(0f, Settings.LodSizeRandomness);
                    RankedFrond.LodKey = (1f - Randomness) * FrondSize + Randomness * LargestSizeSquared;
                }
            }

            foreach (SpeedTreeFrond ActiveFrond in ListFrond)
            {
                ListLodKey.Add(ActiveFrond.LodKey);
            }

            SpeedTreeLodSort.Sort(ListRankedFrond, ListLodKey);
            SpeedTreeLodSort.Sort(ListKeptFrond, ListLodKey);
            foreach (int KeptFrond in ListKeptFrond)
            {
                ListRankedFrond.Insert(0, KeptFrond);
            }

            ListLodFrond.Clear();
            for (int L = 0; L < Settings.LodCount; ++L)
            {
                float SizeFraction = Settings.FirstLodSizeFraction;
                if (Settings.LodCount != 1)
                {
                    float LodPosition = Convert.ToSingle(L) / Convert.ToSingle(Settings.LodCount - 1);
                    SizeFraction = LodPosition * (Settings.LastLodSizeFraction - Settings.FirstLodSizeFraction) + Settings.FirstLodSizeFraction;
                }

                float TargetSize = SizeFraction * TotalSize;
                List<SpeedTreeFrond> ListNewLodFrond = new List<SpeedTreeFrond>();
                if (TargetSize > 0f)
                {
                    float LodSize = 0f;
                    while (ListNewLodFrond.Count < ListFrond.Count && LodSize <= TargetSize)
                    {
                        SpeedTreeFrond LodFrond = ListFrond[ListRankedFrond[ListNewLodFrond.Count]];
                        LodSize = LodFrond.RadiusScaledLength + LodSize;
                        ListNewLodFrond.Add(LodFrond);
                    }
                }

                ListLodFrond.Add(ListNewLodFrond);
            }
        }

        /// <summary>
        /// The vertices of a frond built as blades (8288BD38): BladeCount blades turned evenly over half a turn about the branch, each a pair of vertices
        /// at every section, the blade's width to either side. The texture runs across the blade in U and along it in V, V spaced by the length along the edges
        /// of the frond's first blade.
        /// </summary>
        private void CreateBladeVertices(SpeedTreeFrondSettings Settings, SpeedTreeFrond ActiveFrond)
        {
            ActiveFrond.FirstVertexIndex = Geometry.VertexCursor;
            ActiveFrond.ProfileVertexCount = 2;
            float BladeStep = BladeTurnDegrees / Convert.ToSingle(Settings.BladeCount);
            List<SpeedTreeFrondSection> ListSection = ActiveFrond.ListSection;
            int SectionCount = ListSection.Count;
            List<Vector3> ListSide = new List<Vector3>();
            List<float> ListEdgeLength = new List<float>();
            for (int B = 0; B < Settings.BladeCount; ++B)
            {
                int BladeStart = Geometry.VertexCursor;
                float BladeAngle = Convert.ToSingle(B) * BladeStep;
                ListSide.Clear();
                for (int S = 0; S < SectionCount; ++S)
                {
                    SpeedTreeMatrix3 SectionFrame = ListSection[S].Matrix;
                    if (S >= SectionCount - 1)
                    {
                        SectionFrame = ListSection[S - 1].Matrix;
                    }

                    SpeedTreeMatrix3 BladeFrame = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateXRotation(ActiveFrond.Angle + BladeAngle), SectionFrame);
                    ListSide.Add(BladeFrame.TransformRow(Vector3.UnitY));
                    Vector3 Normal = ListSection[S].Position - ListSection[0].Position;
                    if (S == 0)
                    {
                        Normal = ListSection[1].Position - ListSection[0].Position;
                    }

                    Normal = SpeedTreeVector.Normalize(Normal);
                    Vector3 FirstPosition;
                    Vector3 SecondPosition;
                    GetBladePositions(ListSection[S].Position, ListSide, S, SectionCount, ActiveFrond.Width, out FirstPosition, out SecondPosition);
                    float AlongFraction = Convert.ToSingle(S) / (Convert.ToSingle(SectionCount) - 1f);
                    AddBladeVertex(FirstPosition, new Vector2(1f, AlongFraction), Normal, ListSide[S], ListSection[S], ActiveFrond);
                    AddBladeVertex(SecondPosition, new Vector2(0f, AlongFraction), Normal, ListSide[S], ListSection[S], ActiveFrond);
                }

                if (SectionCount > 1)
                {
                    SetBladeAlongTexcoords(ActiveFrond, BladeStart, SectionCount, ListEdgeLength);
                }

                Geometry.VertexCursor = Geometry.VertexCursor + 2;
            }
        }

        /// <summary>
        /// The two vertices of a blade at section S, the blade's width to either side: at the first section along that section's side,
        /// at the last along the previous section's side, and in between halfway between the two.
        /// </summary>
        private static void GetBladePositions(Vector3 SectionPosition, List<Vector3> ListSide, int S, int SectionCount, float Width, out Vector3 FirstPosition,
            out Vector3 SecondPosition)
        {
            if (S == SectionCount - 1)
            {
                Vector3 PreviousOffset = ListSide[S - 1] * Width;
                FirstPosition = SectionPosition + PreviousOffset;
                SecondPosition = SectionPosition - PreviousOffset;
                return;
            }

            Vector3 Offset = ListSide[S] * Width;
            if (S > 0)
            {
                Vector3 PreviousOffset = ListSide[S - 1] * Width;
                FirstPosition = ((SectionPosition + Offset) + (SectionPosition + PreviousOffset)) * 0.5f;
                SecondPosition = ((SectionPosition - Offset) + (SectionPosition - PreviousOffset)) * 0.5f;
                return;
            }

            FirstPosition = SectionPosition + Offset;
            SecondPosition = SectionPosition - Offset;
        }

        /// <summary>
        /// One blade vertex: its tangent is the reverse of the normal crossed with the blade's side, or of the normal itself when that cross product is too short.
        /// </summary>
        private void AddBladeVertex(Vector3 Position, Vector2 Texcoord, Vector3 Normal, Vector3 Side, SpeedTreeFrondSection Section, SpeedTreeFrond ActiveFrond)
        {
            Geometry.AddPosition(Position);
            Geometry.SetBaseTexcoord(Texcoord, Convert.ToByte(ActiveFrond.TextureIndex));
            Geometry.AddNormal(Normal);
            Geometry.AddBinormal(Side);
            Vector3 Tangent = GetFrondTangent(Normal, Side, Normal);
            Geometry.AddTangent(SpeedTreeVector.Negate(Tangent));
            Geometry.AddPrimaryWind(Section.PrimaryWindWeight, Section.PrimaryWindIndex);
            Geometry.AddSecondaryWind(Section.SecondaryWindWeight, Section.SecondaryWindIndex);
            ++Geometry.VertexCursor;
        }

        /// <summary>
        /// Rewrites V on the blade's inner sections by the length along each edge, measured on the frond's first blade as the game does for every blade.
        /// </summary>
        private void SetBladeAlongTexcoords(SpeedTreeFrond ActiveFrond, int BladeStart, int SectionCount, List<float> ListEdgeLength)
        {
            List<Vector3> ListPosition = Geometry.ListPosition;
            List<Vector2> ListBaseTexcoord = Geometry.ListTexcoordLayer[0];
            int FirstVertexIndex = ActiveFrond.FirstVertexIndex;
            ListEdgeLength.Clear();
            float FirstEdgeLength = 0f;
            float SecondEdgeLength = 0f;
            for (int S = 0; S < SectionCount - 1; ++S)
            {
                int VertexIndex = FirstVertexIndex + 2 * S;
                FirstEdgeLength = SpeedTreeVector.GetApproximateDistance(ListPosition[VertexIndex], ListPosition[VertexIndex + 2]) + FirstEdgeLength;
                ListEdgeLength.Add(FirstEdgeLength);
                SecondEdgeLength = SpeedTreeVector.GetApproximateDistance(ListPosition[VertexIndex + 1], ListPosition[VertexIndex + 3]) + SecondEdgeLength;
                ListEdgeLength.Add(SecondEdgeLength);
            }

            Geometry.VertexCursor = BladeStart + 2;
            for (int S = 0; S < SectionCount - 2; ++S)
            {
                int VertexIndex = FirstVertexIndex + 2 + 2 * S;
                float FirstAlong = (ListEdgeLength[2 * S] / FirstEdgeLength) * TexcoordLengthScale;
                Geometry.SetBaseTexcoord(new Vector2(ListBaseTexcoord[VertexIndex].X, FirstAlong), Convert.ToByte(ActiveFrond.TextureIndex));
                ++Geometry.VertexCursor;
                float SecondAlong = (ListEdgeLength[2 * S + 1] / SecondEdgeLength) * TexcoordLengthScale;
                Geometry.SetBaseTexcoord(new Vector2(ListBaseTexcoord[VertexIndex + 1].X, SecondAlong), Convert.ToByte(ActiveFrond.TextureIndex));
                ++Geometry.VertexCursor;
            }
        }

        /// <summary>
        /// One strip per blade at level of detail Lod (8288DD80), running up both edges of the blade.
        /// </summary>
        private void CreateBladeStrips(SpeedTreeFrondSettings Settings, int Lod, int FirstVertexIndex, SpeedTreeFrond LodFrond)
        {
            int BladeVertexCount = LodFrond.ListSection.Count * 2;
            List<int> ListStripIndex = new List<int>();
            for (int B = 0; B < Settings.BladeCount; ++B)
            {
                ListStripIndex.Clear();
                for (int V = 0; V < BladeVertexCount; ++V)
                {
                    ListStripIndex.Add(FirstVertexIndex + BladeVertexCount * B + V);
                }

                Geometry.AddStrip(Lod, ListStripIndex);
                SetLodLimits(ListStripIndex, Lod, Settings.LodCount);
            }
        }

        /// <summary>
        /// The vertices of a frond built as an extrusion (82890908): the profile placed at every section in the frame halfway between that section's and the previous one's,
        /// turned by the frond's angle. U runs across the profile, V along the frond by the length each profile point travels.
        /// </summary>
        private void CreateExtrusionVertices(SpeedTreeFrondSettings Settings, SpeedTreeFrond ActiveFrond, SpeedTreeRandom Random)
        {
            Profile.Compute(Settings.Profile, Settings.ProfileSegmentCount, ActiveFrond.Width, Random);
            int ProfileVertexCount = Profile.ListPoint.Count;
            ActiveFrond.ProfileVertexCount = ProfileVertexCount;
            ActiveFrond.FirstVertexIndex = Geometry.VertexCursor;
            List<SpeedTreeFrondSection> ListSection = ActiveFrond.ListSection;
            int SectionCount = ListSection.Count;
            SpeedTreeMatrix3 FrondRotation = SpeedTreeMatrix3.CreateXRotation(ActiveFrond.Angle);
            for (int S = 0; S < SectionCount; ++S)
            {
                float AlongFraction = Convert.ToSingle(S) / (Convert.ToSingle(SectionCount) - 1f);
                SpeedTreeFrondSection ActiveSection = ListSection[S];
                SpeedTreeMatrix3 SectionFrame = SpeedTreeMatrix3.Multiply(FrondRotation, ActiveSection.Matrix);
                SpeedTreeMatrix3 PreviousFrame = SectionFrame;
                if (S > 0)
                {
                    PreviousFrame = SpeedTreeMatrix3.Multiply(FrondRotation, ListSection[S - 1].Matrix);
                }

                for (int P = 0; P < ProfileVertexCount; ++P)
                {
                    float AcrossFraction = Convert.ToSingle(P) / (Convert.ToSingle(ProfileVertexCount) - 1f);
                    Vector3 Offset = GetBlendedDirection(Profile.ListPoint[P], SectionFrame, PreviousFrame);
                    Geometry.AddPosition(ActiveSection.Position + Offset);
                    Geometry.SetBaseTexcoord(new Vector2(AcrossFraction, AlongFraction), Convert.ToByte(ActiveFrond.TextureIndex));
                    Vector3 Normal = SpeedTreeVector.Normalize(GetBlendedDirection(Profile.ListNormal[P], SectionFrame, PreviousFrame));
                    Vector3 Binormal = SpeedTreeVector.Normalize(GetBlendedDirection(Profile.ListBinormal[P], SectionFrame, PreviousFrame));
                    Geometry.AddNormal(Normal);
                    Geometry.AddBinormal(Binormal);
                    Geometry.AddTangent(GetFrondTangent(Binormal, Normal, Normal));
                    Geometry.AddPrimaryWind(ActiveSection.PrimaryWindWeight, ActiveSection.PrimaryWindIndex);
                    Geometry.AddSecondaryWind(ActiveSection.SecondaryWindWeight, ActiveSection.SecondaryWindIndex);
                    ++Geometry.VertexCursor;
                }
            }

            if (ProfileVertexCount != 0)
            {
                SetExtrusionAlongTexcoords(ActiveFrond, SectionCount);
            }
        }

        /// <summary>
        /// Rewrites V on every section after the first by the length the profile point has travelled along the frond.
        /// </summary>
        private void SetExtrusionAlongTexcoords(SpeedTreeFrond ActiveFrond, int SectionCount)
        {
            List<Vector3> ListPosition = Geometry.ListPosition;
            List<Vector2> ListBaseTexcoord = Geometry.ListTexcoordLayer[0];
            int ProfileVertexCount = ActiveFrond.ProfileVertexCount;
            int FirstVertexIndex = ActiveFrond.FirstVertexIndex;
            List<List<float>> ListPointLength = new List<List<float>>();
            List<float> ListTotalLength = new List<float>();
            for (int P = 0; P < ProfileVertexCount; ++P)
            {
                List<float> ListLength = new List<float>();
                float TravelledLength = 0f;
                if (SectionCount != 0)
                {
                    ListLength.Add(0f);
                }

                for (int S = 1; S < SectionCount; ++S)
                {
                    int VertexIndex = ProfileVertexCount * S + FirstVertexIndex + P;
                    float StretchLength = SpeedTreeVector.GetApproximateDistance(ListPosition[VertexIndex], ListPosition[VertexIndex - ProfileVertexCount]);
                    TravelledLength = StretchLength + TravelledLength;
                    ListLength.Add(TravelledLength);
                }

                ListPointLength.Add(ListLength);
                ListTotalLength.Add(TravelledLength);
            }

            for (int P = 0; P < ProfileVertexCount; ++P)
            {
                for (int S = 1; S < SectionCount; ++S)
                {
                    Geometry.VertexCursor = ProfileVertexCount * S + FirstVertexIndex + P;
                    float AcrossFraction = ListBaseTexcoord[Geometry.VertexCursor].X;
                    float AlongFraction = (ListPointLength[P][S] / ListTotalLength[P]) * TexcoordLengthScale;
                    Geometry.SetBaseTexcoord(new Vector2(AcrossFraction, AlongFraction), Convert.ToByte(ActiveFrond.TextureIndex));
                    ++Geometry.VertexCursor;
                }
            }
        }

        /// <summary>
        /// The strip of an extruded frond at level of detail Lod (8288C8B8): fewer rows along and columns across at lower detail, down to LowestLodLengthSegmentCount
        /// and LowestLodProfileSegmentCount segments, zigzagging row by row with a repeated index between rows.
        /// </summary>
        private void CreateExtrusionStrip(SpeedTreeFrondSettings Settings, int Lod, int FirstVertexIndex, SpeedTreeFrond LodFrond)
        {
            float DetailFraction = 1f;
            if (Settings.LodCount != 1)
            {
                DetailFraction = 1f - Convert.ToSingle(Lod) / (Convert.ToSingle(Settings.LodCount) - 1f);
            }

            float MinimumRowCount = Convert.ToSingle(Settings.LowestLodLengthSegmentCount + 1);
            float MinimumColumnCount = Convert.ToSingle(Settings.LowestLodProfileSegmentCount * 2 + 1);
            int SectionCount = LodFrond.ListSection.Count;
            int ProfileVertexCount = LodFrond.ProfileVertexCount;
            float SectionCountValue = Convert.ToSingle(SectionCount);
            float ProfileCountValue = Convert.ToSingle(ProfileVertexCount);
            int RowCount = Convert.ToInt32(Math.Truncate((SectionCountValue - MinimumRowCount) * DetailFraction + MinimumRowCount));
            int ColumnCount = Convert.ToInt32(Math.Truncate((ProfileCountValue - MinimumColumnCount) * DetailFraction + MinimumColumnCount));
            float RowStep = SectionCountValue / Convert.ToSingle(RowCount - 1);
            float ColumnStep = ProfileCountValue / Convert.ToSingle(ColumnCount - 1);
            List<int> ListStripIndex = new List<int>();
            for (int R = 0; R < RowCount - 1; ++R)
            {
                int LowSection = Convert.ToInt32(Math.Truncate(Convert.ToSingle(R) * RowStep));
                int HighSection = Convert.ToInt32(Math.Truncate(Convert.ToSingle(R + 1) * RowStep));
                if (R == RowCount - 2 || HighSection > SectionCount - 1)
                {
                    HighSection = SectionCount - 1;
                }

                int RowStart = FirstVertexIndex + ProfileVertexCount * LowSection;
                int RowOffset = ProfileVertexCount * (HighSection - LowSection);
                if (R % 2 == 0)
                {
                    for (int C = 0; C < ColumnCount; ++C)
                    {
                        int Column = GetExtrusionColumn(C, ColumnCount, ColumnStep, ProfileVertexCount);
                        ListStripIndex.Add(RowStart + Column);
                        ListStripIndex.Add(RowStart + Column + RowOffset);
                    }
                }
                else
                {
                    for (int C = ColumnCount - 1; C >= 0; --C)
                    {
                        int Column = GetExtrusionColumn(C, ColumnCount, ColumnStep, ProfileVertexCount);
                        ListStripIndex.Add(RowStart + Column);
                        ListStripIndex.Add(RowStart + Column + RowOffset);
                    }
                }

                if (R < RowCount - 2)
                {
                    ListStripIndex.Add(ListStripIndex[ListStripIndex.Count - 1]);
                }
            }

            Geometry.AddStrip(Lod, ListStripIndex);
            SetLodLimits(ListStripIndex, Lod, Settings.LodCount);
        }

        private static int GetExtrusionColumn(int C, int ColumnCount, float ColumnStep, int ProfileVertexCount)
        {
            int Column = Convert.ToInt32(Math.Truncate(Convert.ToSingle(C) * ColumnStep));
            if (C == ColumnCount - 1)
            {
                Column = ProfileVertexCount - 1;
            }

            // Compared as unsigned 32-bit values, as the game does: a negative column is past the end, and with no profile vertex nothing is.
            if ((Column & 0xFFFFFFFFL) > ((ProfileVertexCount - 1) & 0xFFFFFFFFL))
            {
                Column = ProfileVertexCount - 1;
            }

            return Column;
        }

        /// <summary>
        /// Marks the vertices of a strip with the detail they are drawn down to: one minus the next level's share of the levels, or -1 at the last level.
        /// </summary>
        private void SetLodLimits(List<int> ListStripIndex, int Lod, int LodCount)
        {
            float LodLimit = LastLodLimit;
            if (Lod != LodCount - 1)
            {
                LodLimit = 1f - Convert.ToSingle(Lod + 1) / Convert.ToSingle(LodCount);
            }

            foreach (int VertexIndex in ListStripIndex)
            {
                Geometry.ListLodLimit[VertexIndex] = LodLimit;
            }
        }

        /// <summary>
        /// Direction transformed by Frame and by PreviousFrame, averaged.
        /// </summary>
        private static Vector3 GetBlendedDirection(Vector3 Direction, SpeedTreeMatrix3 Frame, SpeedTreeMatrix3 PreviousFrame)
        {
            Vector3 FrameDirection = Frame.TransformRow(Direction);
            Vector3 PreviousDirection = PreviousFrame.TransformRow(Direction);
            return (FrameDirection + PreviousDirection) * 0.5f;
        }

        /// <summary>
        /// Left crossed with Right and normalized, or Fallback when the cross product's approximate length is under 0.1.
        /// </summary>
        private static Vector3 GetFrondTangent(Vector3 Left, Vector3 Right, Vector3 Fallback)
        {
            Vector3 Tangent = SpeedTreeVector.Cross(Left, Right);
            float TangentLength = SpeedTreeVector.GetApproximateSquareRoot(SpeedTreeVector.Dot(Tangent, Tangent));
            if (TangentLength >= MinimumTangentLength)
            {
                return SpeedTreeVector.Normalize(Tangent);
            }

            return Fallback;
        }
    }
}
