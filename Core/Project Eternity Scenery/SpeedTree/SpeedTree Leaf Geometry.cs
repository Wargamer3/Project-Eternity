using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The leaf cards of every level of detail (CLeafGeometry::Init, 82884708): each level's leaves from the leaf reduction,
    /// and its cards grown by the level times the leaf size increase. The cards of a texture choice share its texture coordinates, which the composite map
    /// moves into the texture's region (82881508), and each card copies the choice's leaf mesh. The game then fetches each level once (82881868),
    /// which tilts every card and mesh by its rocking.
    /// </summary>
    public sealed class SpeedTreeLeafGeometry
    {
        private const float PivotMirrorEdge = 1f;

        /// <summary>
        /// What V, and the far U and V of the default corners, are multiplied by with the texture flip the game turns on (82891B68, 82881508).
        /// </summary>
        private const float TextureFlipScale = -1f;

        /// <summary>
        /// The range of the rocking values drawn for each rocking group (82891B68).
        /// </summary>
        private const float RockingValueRange = 10000f;

        /// <summary>
        /// The angle offsets the cards rock by (0x82F87B88): a card takes the entry at its rocking group count times its texture choice, modulo 30,
        /// and the entry as far from the end.
        /// </summary>
        private static readonly float[] ArrayAngleOffset;

        public readonly List<SpeedTreeLeafLod> ListLod;
        public readonly List<float> ListRockingValue;
        private readonly List<Vector2[]> ListChoiceTexcoord;
        private readonly List<SpeedTreeLeafCardMesh> ListChoiceMesh;

        static SpeedTreeLeafGeometry()
        {
            ArrayAngleOffset = new float[] { 6f, -10f, 16f, -8f, 2f, -18f, -14f, 0f, -4f, 10f, -6f, 8f, 4f, -2f, 14f, -12f, 14f, -16f, 4f, -18f, 13f, 9f, 17f, -9f, 3f, -7f, -15f, 7f, -5f, 15f };
        }

        public SpeedTreeLeafGeometry()
        {
            ListLod = new List<SpeedTreeLeafLod>();
            ListRockingValue = new List<float>();
            ListChoiceTexcoord = new List<Vector2[]>();
            ListChoiceMesh = new List<SpeedTreeLeafCardMesh>();
        }

        /// <summary>
        /// Draws a rocking value in [0, 10000) for each rocking group after the fronds are built (82891B68), then builds the levels.
        /// </summary>
        public void Compute(SpeedTreeDefinition Definition, SpeedTreeLeafReduction LeafReduction, SpeedTreeRandom Random)
        {
            ListRockingValue.Clear();
            for (int R = 0; R < SpeedTreeLeafSettings.RockingGroupCount; ++R)
            {
                ListRockingValue.Add(Random.GetUniform(0f, RockingValueRange));
            }

            CreateChoiceTexcoords(Definition);
            CreateChoiceMeshes(Definition);
            ListLod.Clear();
            for (int L = 0; L < LeafReduction.ListLodLeaf.Count; ++L)
            {
                SpeedTreeLeafLod NewLod = new SpeedTreeLeafLod(L, LeafReduction.ListLodLeaf[L], SpeedTreeLeafSettings.RockingGroupCount);
                AddCards(Definition, NewLod);
                ListLod.Add(NewLod);
            }
        }

        /// <summary>
        /// The texture coordinates of each texture choice's corners: (0, 0) to (-1, -1) with the texture flip (82891B68), or, for the textures the composite map
        /// places, the region's corners with V flipped, the second choice swapping the U of the first and second corners and of the third and fourth (82881508).
        /// </summary>
        private void CreateChoiceTexcoords(SpeedTreeDefinition Definition)
        {
            ListChoiceTexcoord.Clear();
            int TextureCount = Definition.Leaf.ListTexture.Count;
            for (int C = 0; C < TextureCount * 2; ++C)
            {
                float Far = TextureFlipScale;
                ListChoiceTexcoord.Add(new Vector2[] { new Vector2(0f, Far), new Vector2(Far, Far), new Vector2(Far, 0f), new Vector2(0f, 0f) });
            }

            List<Vector2[]> ListRegion = Definition.CompositeMap.ListLeafRegion;
            for (int R = 0; R < ListRegion.Count && R < TextureCount; ++R)
            {
                Vector2[] ArrayRegionCorner = ListRegion[R];
                float FirstV = ArrayRegionCorner[0].Y * TextureFlipScale;
                float SecondV = TextureFlipScale * ArrayRegionCorner[1].Y;
                float ThirdV = ArrayRegionCorner[2].Y * TextureFlipScale;
                float FourthV = ArrayRegionCorner[3].Y * TextureFlipScale;
                ListChoiceTexcoord[R * 2] = new Vector2[] { new Vector2(ArrayRegionCorner[0].X, FirstV), new Vector2(ArrayRegionCorner[1].X, SecondV),
                    new Vector2(ArrayRegionCorner[2].X, ThirdV), new Vector2(ArrayRegionCorner[3].X, FourthV) };
                ListChoiceTexcoord[R * 2 + 1] = new Vector2[] { new Vector2(ArrayRegionCorner[1].X, FirstV), new Vector2(ArrayRegionCorner[0].X, SecondV),
                    new Vector2(ArrayRegionCorner[3].X, ThirdV), new Vector2(ArrayRegionCorner[2].X, FourthV) };
            }
        }

        /// <summary>
        /// The leaf mesh of each texture choice whose texture draws an existing mesh (82883708): grown by the larger side of the texture,
        /// its texture coordinates moved into the choice's corners when the composite map places the texture (82881508). Other choices get none.
        /// </summary>
        private void CreateChoiceMeshes(SpeedTreeDefinition Definition)
        {
            ListChoiceMesh.Clear();
            List<SpeedTreeLeafTexture> ListTexture = Definition.Leaf.ListTexture;
            for (int C = 0; C < ListTexture.Count * 2; ++C)
            {
                SpeedTreeLeafTexture LeafTexture = ListTexture[C / 2];
                if (!LeafTexture.IsMeshLeaf || !Definition.HasLeafMesh(LeafTexture.MeshIndex))
                {
                    ListChoiceMesh.Add(null);
                    continue;
                }

                Vector2 PlacementSize = LeafTexture.GetPlacementSize(Definition.Size);
                float LargestSide = PlacementSize.X;
                if (PlacementSize.X <= PlacementSize.Y)
                {
                    LargestSide = PlacementSize.Y;
                }

                SpeedTreeLeafCardMesh NewMesh = new SpeedTreeLeafCardMesh(Definition.ListLeafMesh[LeafTexture.MeshIndex], LargestSide);
                if (C / 2 < Definition.CompositeMap.ListLeafRegion.Count)
                {
                    NewMesh.MapTexcoordsToCard(ListChoiceTexcoord[C], C % 2 == 1);
                }

                ListChoiceMesh.Add(NewMesh);
            }
        }

        /// <summary>
        /// Tilts the cards of every level as the game fetches them (82881868, once per level): each card's four corners, the texture's size grown by the level
        /// around its origin, mirrored for the second choice of each texture, are turned by the card's angle offsets about Z then Y and by its rocking about X;
        /// a card's mesh is grown by the larger side of the card and turned by its rocking alone. The rocking phase is the card's rocking value times its choice plus one.
        /// </summary>
        public void PoseCards(SpeedTreeDefinition Definition)
        {
            SpeedTreeLeafRocking Rocking = new SpeedTreeLeafRocking(Definition.Wind);
            int RockingGroupCount = SpeedTreeLeafSettings.RockingGroupCount;
            List<SpeedTreeLeafTexture> ListTexture = Definition.Leaf.ListTexture;
            foreach (SpeedTreeLeafLod ActiveLod in ListLod)
            {
                float SizeScale = GetSizeScale(Definition, ActiveLod.Lod);
                for (int C = 0; C < ListTexture.Count * 2; ++C)
                {
                    SpeedTreeLeafTexture LeafTexture = ListTexture[C / 2];
                    Vector2 PlacementSize = LeafTexture.GetPlacementSize(Definition.Size);
                    float OriginX = LeafTexture.Origin.X;
                    if (C % 2 == 1)
                    {
                        OriginX = PivotMirrorEdge - OriginX;
                    }

                    float OriginY = LeafTexture.Origin.Y;
                    float Right = ((PivotMirrorEdge - OriginX) * SizeScale) * PlacementSize.X;
                    float Left = -((PlacementSize.X * OriginX) * SizeScale);
                    float Top = ((PivotMirrorEdge - OriginY) * SizeScale) * PlacementSize.Y;
                    float Bottom = -((PlacementSize.Y * OriginY) * SizeScale);
                    for (int R = 0; R < RockingGroupCount; ++R)
                    {
                        int CardIndex = RockingGroupCount * C + R;
                        float Tilt = Rocking.GetAngle(ListRockingValue[R] * Convert.ToSingle(C + 1));
                        SpeedTreeMatrix3 CardRotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateZRotation(ArrayAngleOffset[CardIndex]), SpeedTreeMatrix3.Identity);
                        CardRotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateYRotation(ArrayAngleOffset[ArrayAngleOffset.Length - 1 - CardIndex]), CardRotation);
                        CardRotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateXRotation(Tilt), CardRotation);
                        SpeedTreeLeafCard ActiveCard = ActiveLod.ListCard[CardIndex];
                        ActiveCard.ArrayCorner[0] = CardRotation.TransformRow(new Vector3(0f, Right, Top));
                        ActiveCard.ArrayCorner[1] = CardRotation.TransformRow(new Vector3(0f, Left, Top));
                        ActiveCard.ArrayCorner[2] = CardRotation.TransformRow(new Vector3(0f, Left, Bottom));
                        ActiveCard.ArrayCorner[3] = CardRotation.TransformRow(new Vector3(0f, Right, Bottom));
                        if (ActiveCard.HasMesh)
                        {
                            float LargestSide = ActiveCard.Height;
                            if (ActiveCard.Width > ActiveCard.Height)
                            {
                                LargestSide = ActiveCard.Width;
                            }

                            SpeedTreeMatrix3 MeshRotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateXRotation(Tilt), SpeedTreeMatrix3.Identity);
                            ActiveCard.Mesh.Pose(Definition.ListLeafMesh[LeafTexture.MeshIndex], LargestSide, MeshRotation);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// How much a level grows its cards: one plus the level times the leaf size increase, or one for the first level.
        /// </summary>
        private static float GetSizeScale(SpeedTreeDefinition Definition, int Lod)
        {
            if (Lod > 0)
            {
                return Convert.ToSingle(Convert.ToDouble(Lod) * Convert.ToDouble(Definition.LeafLodSizeIncrease)) + 1f;
            }

            return 1f;
        }

        /// <summary>
        /// The cards of a level (82883708): for each texture choice, two per texture, and each rocking group, the texture's size grown by the level,
        /// its origin as the pivot, mirrored across the card for the first choice of each texture, the angle offsets of the choice, and its own copy of the choice's mesh.
        /// </summary>
        private void AddCards(SpeedTreeDefinition Definition, SpeedTreeLeafLod ActiveLod)
        {
            float SizeScale = GetSizeScale(Definition, ActiveLod.Lod);
            int RockingGroupCount = SpeedTreeLeafSettings.RockingGroupCount;
            List<SpeedTreeLeafTexture> ListTexture = Definition.Leaf.ListTexture;
            for (int C = 0; C < ListTexture.Count * 2; ++C)
            {
                SpeedTreeLeafTexture LeafTexture = ListTexture[C / 2];
                Vector2 PlacementSize = LeafTexture.GetPlacementSize(Definition.Size);
                float PivotX = LeafTexture.Origin.X;
                if (C % 2 == 0)
                {
                    PivotX = PivotMirrorEdge - PivotX;
                }

                int AngleIndex = (RockingGroupCount * C) % ArrayAngleOffset.Length;
                float FirstAngleOffset = ArrayAngleOffset[AngleIndex];
                float SecondAngleOffset = ArrayAngleOffset[ArrayAngleOffset.Length - 1 - AngleIndex];
                SpeedTreeLeafCardMesh ChoiceMesh = ListChoiceMesh[C];
                bool HasMesh = ChoiceMesh != null;
                for (int R = 0; R < RockingGroupCount; ++R)
                {
                    SpeedTreeLeafCardMesh CardMesh = null;
                    if (HasMesh)
                    {
                        CardMesh = new SpeedTreeLeafCardMesh(ChoiceMesh);
                    }

                    SpeedTreeLeafCard NewCard = new SpeedTreeLeafCard(PlacementSize.X * SizeScale, PlacementSize.Y * SizeScale, PivotX, LeafTexture.Origin.Y, FirstAngleOffset, SecondAngleOffset,
                        ListChoiceTexcoord[C], HasMesh, CardMesh);
                    ActiveLod.ListCard.Add(NewCard);
                }
            }
        }
    }
}
