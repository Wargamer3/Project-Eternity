using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    // A scanned tree split into the parts a kitbash moves: the trunk with its roots, and the limbs that grow from it.
    // Each bark piece hangs from the nearest thicker piece, so limbs that touch stay apart and every chain ends at the trunk.
    public sealed class TreePartSource
    {
        const int TrunkSamples = 33;
        // In heights of the tree: how far above the foot a piece can start and still be the trunk, and how low a root stays.
        const float TrunkStart = 0.15f;
        const float RootTop = 0.12f;
        // Half the height of the slice of trunk used to find its center at a height, in heights of the tree.
        const float TrunkSlice = 0.024f;

        public readonly string FilePath;
        public readonly string Name;
        // The image of its bark, shared by the trees whose limbs can trade places.
        public readonly string SpeciesKey;
        public readonly int LevelCount;
        public readonly float FootY;
        public readonly float Height;
        public readonly float TrunkLow;
        public readonly float TrunkTop;
        readonly Vector3[] ArrayTrunkCenters;
        readonly float[] ArrayTrunkRadii;
        // The trunk, its roots and the cards nearest to them, at each detail level.
        public readonly List<TreeMeshPiece>[] ArrayTrunkLevels;
        public readonly List<TreeLimb> ListLimbs;

        public TreePartSource(string FilePath)
        {
            this.FilePath = FilePath;
            Name = Path.GetFileNameWithoutExtension(FilePath);
            SpeciesKey = GetBarkImageName(new TreeGlbChunks(FilePath).ArrayJson);
            ModelRoot Root = ModelRoot.Load(FilePath);
            List<List<TreeLevelPrimitive>> ListLevels = ReadLevels(FilePath, Root);
            LevelCount = ListLevels.Count;
            ArrayTrunkLevels = new List<TreeMeshPiece>[LevelCount];
            for (int L = 0; L < LevelCount; L++)
            {
                ArrayTrunkLevels[L] = new List<TreeMeshPiece>();
            }
            ListLimbs = new List<TreeLimb>();
            ArrayTrunkCenters = new Vector3[TrunkSamples];
            ArrayTrunkRadii = new float[TrunkSamples];

            List<TreeMeshPiece> ListWood = new List<TreeMeshPiece>();
            List<TreeMeshPiece> ListCards = new List<TreeMeshPiece>();
            FootY = float.MaxValue;
            float TopY = float.MinValue;
            foreach (TreeLevelPrimitive LevelPrimitive in ListLevels[0])
            {
                foreach (TreeMeshPiece ConnectedPiece in LevelPrimitive.GetConnectedPieces())
                {
                    if (ConnectedPiece.IsLeaf)
                    {
                        ListCards.Add(ConnectedPiece);
                    }
                    else
                    {
                        ListWood.Add(ConnectedPiece);
                    }
                }
                foreach (Vector3 Position in LevelPrimitive.ArrayPositions)
                {
                    FootY = Math.Min(FootY, Position.Y);
                    TopY = Math.Max(TopY, Position.Y);
                }
            }
            Height = TopY - FootY;

            int TrunkPiece = GetTrunkPiece(ListWood);
            TrunkLow = GetLowest(ListWood[TrunkPiece]);
            TrunkTop = GetHighest(ListWood[TrunkPiece]);
            SampleTrunk(ListWood[TrunkPiece]);

            // The limb each bark piece belongs to, -1 for the trunk and its roots.
            int[] ArrayPieceLimbs = SplitLimbs(ListWood, TrunkPiece);
            List<Vector3> ListWoodPoints = new List<Vector3>();
            List<int> ListWoodOwners = new List<int>();
            for (int P = 0; P < ListWood.Count; P++)
            {
                AddPiece(ListWood[P], ArrayPieceLimbs[P], 0);
                foreach (Vector3 Position in ListWood[P].ArrayPositions)
                {
                    ListWoodPoints.Add(Position);
                    ListWoodOwners.Add(ArrayPieceLimbs[P]);
                }
            }

            TreePointGrid WoodGrid = new TreePointGrid(ListWoodPoints, ListWoodOwners);
            List<Vector3> ListLevelZeroPoints = new List<Vector3>(ListWoodPoints);
            List<int> ListLevelZeroOwners = new List<int>(ListWoodOwners);
            foreach (TreeMeshPiece Card in ListCards)
            {
                int CardLimb = WoodGrid.GetNearestOwner(Card.Center);
                AddPiece(Card, CardLimb, 0);
                foreach (Vector3 Position in Card.ArrayPositions)
                {
                    ListLevelZeroPoints.Add(Position);
                    ListLevelZeroOwners.Add(CardLimb);
                }
            }

            // A lower level follows the first: its cards go whole to the nearest part, its bark triangle by triangle, as it is often one welded mesh.
            TreePointGrid LevelZeroGrid = new TreePointGrid(ListLevelZeroPoints, ListLevelZeroOwners);
            for (int L = 1; L < LevelCount; L++)
            {
                foreach (TreeLevelPrimitive LevelPrimitive in ListLevels[L])
                {
                    if (LevelPrimitive.IsLeaf)
                    {
                        foreach (TreeMeshPiece Card in LevelPrimitive.GetConnectedPieces())
                        {
                            AddPiece(Card, LevelZeroGrid.GetNearestOwner(Card.Center), L);
                        }
                        continue;
                    }

                    Dictionary<int, List<int>> DicTrianglesByLimb = new Dictionary<int, List<int>>();
                    for (int T = 0; T < LevelPrimitive.TriangleCount; T++)
                    {
                        int TriangleLimb = LevelZeroGrid.GetNearestOwner(LevelPrimitive.GetTriangleCenter(T));
                        List<int> ListTriangles;
                        if (!DicTrianglesByLimb.TryGetValue(TriangleLimb, out ListTriangles))
                        {
                            ListTriangles = new List<int>();
                            DicTrianglesByLimb.Add(TriangleLimb, ListTriangles);
                        }
                        ListTriangles.Add(T);
                    }
                    foreach (KeyValuePair<int, List<int>> LimbTriangles in DicTrianglesByLimb)
                    {
                        AddPiece(LevelPrimitive.GetPiece(LimbTriangles.Value), LimbTriangles.Key, L);
                    }
                }
            }
        }

        static List<List<TreeLevelPrimitive>> ReadLevels(string FilePath, ModelRoot Root)
        {
            List<List<int>> ListLevelNodes = new List<List<int>>();
            Dictionary<int, GltfAuthoredLod> DicDetails = new Dictionary<int, GltfAuthoredLod>();
            GltfAuthoredLod.Read(FilePath, Root, Root.DefaultScene, DicDetails);
            foreach (GltfAuthoredLod Detail in DicDetails.Values)
            {
                foreach (int LevelNode in Detail.Nodes)
                {
                    List<int> ListNodes = new List<int>();
                    ListNodes.Add(LevelNode);
                    ListLevelNodes.Add(ListNodes);
                }
                break;
            }

            if (ListLevelNodes.Count == 0)
            {
                List<int> ListNodes = new List<int>();
                foreach (Node SceneNode in Node.Flatten(Root.DefaultScene))
                {
                    if (SceneNode.Mesh != null)
                    {
                        ListNodes.Add(SceneNode.LogicalIndex);
                    }
                }
                ListLevelNodes.Add(ListNodes);
            }

            List<List<TreeLevelPrimitive>> ListLevels = new List<List<TreeLevelPrimitive>>();
            foreach (List<int> ListNodes in ListLevelNodes)
            {
                List<TreeLevelPrimitive> ListPrimitives = new List<TreeLevelPrimitive>();
                foreach (int NodeIndex in ListNodes)
                {
                    Node LevelNode = Root.LogicalNodes[NodeIndex];
                    System.Numerics.Matrix4x4 Source = LevelNode.WorldMatrix;
                    Matrix World = new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                        Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
                    foreach (MeshPrimitive Primitive in LevelNode.Mesh.Primitives)
                    {
                        ListPrimitives.Add(new TreeLevelPrimitive(Primitive, World));
                    }
                }
                ListLevels.Add(ListPrimitives);
            }
            return ListLevels;
        }

        // The base color image of the first opaque material.
        static string GetBarkImageName(byte[] ArrayJson)
        {
            using (JsonDocument Document = JsonDocument.Parse(ArrayJson))
            {
                JsonElement Root = Document.RootElement;
                foreach (JsonElement SourceMaterial in Root.GetProperty("materials").EnumerateArray())
                {
                    JsonElement AlphaMode;
                    if (SourceMaterial.TryGetProperty("alphaMode", out AlphaMode) && AlphaMode.GetString() == "BLEND")
                    {
                        continue;
                    }

                    JsonElement Metallic;
                    JsonElement BaseColor;
                    if (!SourceMaterial.TryGetProperty("pbrMetallicRoughness", out Metallic) || !Metallic.TryGetProperty("baseColorTexture", out BaseColor))
                    {
                        continue;
                    }

                    int TextureIndex = BaseColor.GetProperty("index").GetInt32();
                    int ImageIndex = Root.GetProperty("textures")[TextureIndex].GetProperty("source").GetInt32();
                    JsonElement SourceImage = Root.GetProperty("images")[ImageIndex];
                    JsonElement ImageName;
                    if (SourceImage.TryGetProperty("name", out ImageName))
                    {
                        return ImageName.GetString();
                    }
                    return "Image " + ImageIndex;
                }
            }
            return "";
        }

        // The grounded piece that climbs the highest.
        int GetTrunkPiece(List<TreeMeshPiece> ListWood)
        {
            float LowestFoot = float.MaxValue;
            foreach (TreeMeshPiece WoodPiece in ListWood)
            {
                LowestFoot = Math.Min(LowestFoot, GetLowest(WoodPiece));
            }

            int TrunkPiece = 0;
            float LongestClimb = float.MinValue;
            for (int P = 0; P < ListWood.Count; P++)
            {
                float Low = GetLowest(ListWood[P]);
                float Climb = GetHighest(ListWood[P]) - Low;
                if (Low <= LowestFoot + TrunkStart * Height && Climb > LongestClimb)
                {
                    LongestClimb = Climb;
                    TrunkPiece = P;
                }
            }
            return TrunkPiece;
        }

        void SampleTrunk(TreeMeshPiece Trunk)
        {
            float Slice = TrunkSlice * Height;
            for (int S = 0; S < TrunkSamples; S++)
            {
                float SampleY = TrunkLow + (TrunkTop - TrunkLow) * S / (TrunkSamples - 1);
                List<Vector3> ListSlice = new List<Vector3>();
                foreach (Vector3 Position in Trunk.ArrayPositions)
                {
                    if (Math.Abs(Position.Y - SampleY) <= Slice)
                    {
                        ListSlice.Add(Position);
                    }
                }
                if (ListSlice.Count < 3)
                {
                    float[] ArrayGaps = new float[Trunk.ArrayPositions.Length];
                    Vector3[] ArrayNearest = new Vector3[Trunk.ArrayPositions.Length];
                    for (int V = 0; V < ArrayGaps.Length; V++)
                    {
                        ArrayGaps[V] = Math.Abs(Trunk.ArrayPositions[V].Y - SampleY);
                        ArrayNearest[V] = Trunk.ArrayPositions[V];
                    }
                    Array.Sort(ArrayGaps, ArrayNearest);
                    ListSlice.Clear();
                    for (int V = 0; V < Math.Min(6, ArrayNearest.Length); V++)
                    {
                        ListSlice.Add(ArrayNearest[V]);
                    }
                }

                Vector3 Sum = Vector3.Zero;
                foreach (Vector3 Position in ListSlice)
                {
                    Sum += Position;
                }
                Vector3 Center = Sum / ListSlice.Count;
                Center.Y = SampleY;
                float[] ArrayReach = new float[ListSlice.Count];
                for (int V = 0; V < ListSlice.Count; V++)
                {
                    ArrayReach[V] = GetHorizontalDistance(ListSlice[V], Center);
                }
                ArrayTrunkCenters[S] = Center;
                ArrayTrunkRadii[S] = Math.Max(GetMedian(ArrayReach), 0.002f * Height);
            }
        }

        // Each piece hangs from the thicker piece nearest to its inner end; the limb of a piece is the trunk's child it hangs from.
        int[] SplitLimbs(List<TreeMeshPiece> ListWood, int TrunkPiece)
        {
            int Count = ListWood.Count;
            double[] ArrayThickness = new double[Count];
            Vector3[] ArrayBases = new Vector3[Count];
            bool[] ArrayHeld = new bool[Count];
            for (int P = 0; P < Count; P++)
            {
                ArrayHeld[P] = P == TrunkPiece || GetHighest(ListWood[P]) < FootY + RootTop * Height;
                ArrayBases[P] = GetInnerEnd(ListWood[P], out ArrayThickness[P]);
                if (P == TrunkPiece)
                {
                    ArrayThickness[P] = double.MaxValue;
                }
                else if (ArrayHeld[P])
                {
                    ArrayThickness[P] = 1e9 - P;
                }
            }

            int[] ArrayOrder = new int[Count];
            double[] ArrayKeys = new double[Count];
            for (int P = 0; P < Count; P++)
            {
                ArrayOrder[P] = P;
                ArrayKeys[P] = -ArrayThickness[P];
            }
            Array.Sort(ArrayKeys, ArrayOrder);
            int[] ArrayRanks = new int[Count];
            for (int R = 0; R < Count; R++)
            {
                ArrayRanks[ArrayOrder[R]] = R;
            }

            int[] ArrayParents = new int[Count];
            for (int R = 0; R < Count; R++)
            {
                int Child = ArrayOrder[R];
                ArrayParents[Child] = -1;
                if (ArrayHeld[Child])
                {
                    continue;
                }

                float BestDistance = float.MaxValue;
                for (int P = 0; P < Count; P++)
                {
                    if (ArrayRanks[P] >= R)
                    {
                        continue;
                    }

                    foreach (Vector3 Position in ListWood[P].ArrayPositions)
                    {
                        float Distance = Vector3.DistanceSquared(Position, ArrayBases[Child]);
                        if (Distance < BestDistance)
                        {
                            BestDistance = Distance;
                            ArrayParents[Child] = P;
                        }
                    }
                }
            }

            int[] ArrayPieceLimbs = new int[Count];
            Dictionary<int, int> DicLimbByFirstPiece = new Dictionary<int, int>();
            for (int P = 0; P < Count; P++)
            {
                ArrayPieceLimbs[P] = -1;
                if (ArrayHeld[P])
                {
                    continue;
                }

                int FirstPiece = P;
                while (!ArrayHeld[ArrayParents[FirstPiece]])
                {
                    FirstPiece = ArrayParents[FirstPiece];
                }

                int Limb;
                if (!DicLimbByFirstPiece.TryGetValue(FirstPiece, out Limb))
                {
                    Limb = ListLimbs.Count;
                    DicLimbByFirstPiece.Add(FirstPiece, Limb);
                    ListLimbs.Add(new TreeLimb(ArrayBases[FirstPiece], Convert.ToSingle(ArrayThickness[FirstPiece]), LevelCount));
                }
                ArrayPieceLimbs[P] = Limb;
            }
            return ArrayPieceLimbs;
        }

        // The end of the piece's long axis nearest to the trunk, and how far its vertices sit from that axis.
        Vector3 GetInnerEnd(TreeMeshPiece WoodPiece, out double Thickness)
        {
            Vector3 Center = WoodPiece.Center;
            float XX = 0f;
            float XY = 0f;
            float XZ = 0f;
            float YY = 0f;
            float YZ = 0f;
            float ZZ = 0f;
            foreach (Vector3 Position in WoodPiece.ArrayPositions)
            {
                Vector3 Offset = Position - Center;
                XX += Offset.X * Offset.X;
                XY += Offset.X * Offset.Y;
                XZ += Offset.X * Offset.Z;
                YY += Offset.Y * Offset.Y;
                YZ += Offset.Y * Offset.Z;
                ZZ += Offset.Z * Offset.Z;
            }

            Vector3 Axis = new Vector3(XX, XY, XZ);
            if (YY > XX && YY >= ZZ)
            {
                Axis = new Vector3(XY, YY, YZ);
            }
            else if (ZZ > XX && ZZ > YY)
            {
                Axis = new Vector3(XZ, YZ, ZZ);
            }
            if (Axis.LengthSquared() < 1e-20f)
            {
                Axis = Vector3.UnitY;
            }
            Axis.Normalize();
            for (int I = 0; I < 40; I++)
            {
                Vector3 Next = new Vector3(XX * Axis.X + XY * Axis.Y + XZ * Axis.Z, XY * Axis.X + YY * Axis.Y + YZ * Axis.Z, XZ * Axis.X + YZ * Axis.Y + ZZ * Axis.Z);
                if (Next.LengthSquared() < 1e-20f)
                {
                    break;
                }
                Axis = Vector3.Normalize(Next);
            }

            float Least = float.MaxValue;
            float Most = float.MinValue;
            float[] ArrayOffsets = new float[WoodPiece.ArrayPositions.Length];
            for (int V = 0; V < ArrayOffsets.Length; V++)
            {
                Vector3 Offset = WoodPiece.ArrayPositions[V] - Center;
                float Along = Vector3.Dot(Offset, Axis);
                Least = Math.Min(Least, Along);
                Most = Math.Max(Most, Along);
                ArrayOffsets[V] = (Offset - Along * Axis).Length();
            }
            Thickness = GetMedian(ArrayOffsets);

            Vector3 FirstEnd = Center + Least * Axis;
            Vector3 SecondEnd = Center + Most * Axis;
            if (GetHorizontalDistance(FirstEnd, GetTrunkCenter(FirstEnd.Y)) <= GetHorizontalDistance(SecondEnd, GetTrunkCenter(SecondEnd.Y)))
            {
                return FirstEnd;
            }
            return SecondEnd;
        }

        void AddPiece(TreeMeshPiece Piece, int Limb, int Level)
        {
            if (Limb < 0)
            {
                ArrayTrunkLevels[Level].Add(Piece);
            }
            else
            {
                ListLimbs[Limb].ArrayLevelPieces[Level].Add(Piece);
            }
        }

        // The middle of the trunk at a height, between the samples taken when the tree was read.
        public Vector3 GetTrunkCenter(float Y)
        {
            float Place = GetSamplePlace(Y);
            int Below = Convert.ToInt32(MathF.Floor(Place));
            int Above = Math.Min(Below + 1, TrunkSamples - 1);
            Vector3 Center = Vector3.Lerp(ArrayTrunkCenters[Below], ArrayTrunkCenters[Above], Place - Below);
            Center.Y = Y;
            return Center;
        }

        public float GetTrunkRadius(float Y)
        {
            float Place = GetSamplePlace(Y);
            int Below = Convert.ToInt32(MathF.Floor(Place));
            int Above = Math.Min(Below + 1, TrunkSamples - 1);
            return MathHelper.Lerp(ArrayTrunkRadii[Below], ArrayTrunkRadii[Above], Place - Below);
        }

        float GetSamplePlace(float Y)
        {
            float Span = Math.Max(TrunkTop - TrunkLow, 0.0001f);
            return Math.Clamp((Y - TrunkLow) / Span, 0f, 1f) * (TrunkSamples - 1);
        }

        static float GetLowest(TreeMeshPiece Piece)
        {
            float Lowest = float.MaxValue;
            foreach (Vector3 Position in Piece.ArrayPositions)
            {
                Lowest = Math.Min(Lowest, Position.Y);
            }
            return Lowest;
        }

        static float GetHighest(TreeMeshPiece Piece)
        {
            float Highest = float.MinValue;
            foreach (Vector3 Position in Piece.ArrayPositions)
            {
                Highest = Math.Max(Highest, Position.Y);
            }
            return Highest;
        }

        static float GetHorizontalDistance(Vector3 First, Vector3 Second)
        {
            return new Vector2(First.X - Second.X, First.Z - Second.Z).Length();
        }

        // Sorts the values in place.
        static float GetMedian(float[] ArrayValues)
        {
            if (ArrayValues.Length == 0)
            {
                return 0f;
            }
            Array.Sort(ArrayValues);
            return ArrayValues[ArrayValues.Length / 2];
        }
    }
}
