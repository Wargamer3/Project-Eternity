using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The box around a grown tree, as Compute ends (8286AC58): the vertices the first level of the branches and fronds draws (82886208), and each leaf
    /// of the first level grown by its texture's reach along the three axes (82883038). BillboardWidth is twice the farthest horizontal corner of the box
    /// from the trunk; the billboards are that wide and as tall as the box's top. Distances use the game's fast square root.
    /// </summary>
    public sealed class SpeedTreeBoundingBox
    {
        private const float BillboardWidthScale = 2f;

        public Vector3 Minimum;
        public Vector3 Maximum;
        public float BillboardWidth;

        public SpeedTreeBoundingBox()
        {
            Minimum = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Maximum = new Vector3(-float.MaxValue, -float.MaxValue, -float.MaxValue);
        }

        public void Compute(SpeedTreeGrowth Growth)
        {
            Minimum = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Maximum = new Vector3(-float.MaxValue, -float.MaxValue, -float.MaxValue);
            AddDrawnVertices(Growth.BranchGeometry);
            AddLeaves(Growth);
            AddDrawnVertices(Growth.FrondGeometry.Geometry);

            float FarthestDistance = SpeedTreeVector.GetApproximateSquareRoot(Minimum.Y * Minimum.Y + Minimum.X * Minimum.X);
            float CornerDistance = SpeedTreeVector.GetApproximateSquareRoot(Minimum.X * Minimum.X + Maximum.Y * Maximum.Y);
            if (FarthestDistance <= CornerDistance)
            {
                FarthestDistance = CornerDistance;
            }

            CornerDistance = SpeedTreeVector.GetApproximateSquareRoot(Maximum.X * Maximum.X + Minimum.Y * Minimum.Y);
            if (FarthestDistance <= CornerDistance)
            {
                FarthestDistance = CornerDistance;
            }

            CornerDistance = SpeedTreeVector.GetApproximateSquareRoot(Maximum.X * Maximum.X + Maximum.Y * Maximum.Y);
            if (FarthestDistance <= CornerDistance)
            {
                FarthestDistance = CornerDistance;
            }

            BillboardWidth = FarthestDistance * BillboardWidthScale;
        }

        private void AddPoint(Vector3 Point)
        {
            Minimum = Vector3.Min(Minimum, Point);
            Maximum = Vector3.Max(Maximum, Point);
        }

        /// <summary>
        /// Every vertex the first level's strips use (82886208).
        /// </summary>
        private void AddDrawnVertices(SpeedTreeIndexedGeometry Geometry)
        {
            if (Geometry.ListLod.Count == 0)
            {
                return;
            }

            SpeedTreeGeometryLod FirstLod = Geometry.ListLod[0];
            for (int S = 0; S < FirstLod.ListStripLength.Count; ++S)
            {
                int StripStart = FirstLod.ListStripStart[S];
                for (int I = StripStart; I < StripStart + FirstLod.ListStripLength[S]; ++I)
                {
                    AddPoint(Geometry.ListPosition[FirstLod.ListStripIndex[I]]);
                }
            }
        }

        /// <summary>
        /// Each leaf of the first level, moved by its texture's reach forward and back along X, Y and Z (82883038).
        /// </summary>
        private void AddLeaves(SpeedTreeGrowth Growth)
        {
            List<float> ListTextureReach = GetTextureReaches(Growth.Definition);
            if (Growth.LeafGeometry.ListLod.Count == 0)
            {
                return;
            }

            foreach (SpeedTreeLeaf ActiveLeaf in Growth.LeafGeometry.ListLod[0].ListLeaf)
            {
                float Reach = ListTextureReach[ActiveLeaf.TextureIndex / 2];
                Vector3 Center = ActiveLeaf.Position;
                AddPoint(new Vector3(Center.X + Reach, Center.Y, Center.Z));
                AddPoint(new Vector3(Center.X - Reach, Center.Y, Center.Z));
                AddPoint(new Vector3(Center.X, Center.Y + Reach, Center.Z));
                AddPoint(new Vector3(Center.X, Center.Y - Reach, Center.Z));
                AddPoint(new Vector3(Center.X, Center.Y, Center.Z + Reach));
                AddPoint(new Vector3(Center.X, Center.Y, Center.Z - Reach));
            }
        }

        /// <summary>
        /// How far each leaf texture reaches from a leaf's center (82883038): for a card, its farthest corner from the origin it is placed around;
        /// for a mesh, its farthest vertex times the card's larger side; zero for a mesh the tree lacks.
        /// </summary>
        private static List<float> GetTextureReaches(SpeedTreeDefinition Definition)
        {
            List<float> ListTextureReach = new List<float>();
            foreach (SpeedTreeLeafTexture ActiveTexture in Definition.Leaf.ListTexture)
            {
                Vector2 PlacementSize = ActiveTexture.GetPlacementSize(Definition.Size);
                if (ActiveTexture.IsMeshLeaf)
                {
                    ListTextureReach.Add(GetMeshReach(Definition, ActiveTexture, PlacementSize));
                }
                else
                {
                    ListTextureReach.Add(GetCardReach(ActiveTexture.Origin, PlacementSize));
                }
            }

            return ListTextureReach;
        }

        private static float GetMeshReach(SpeedTreeDefinition Definition, SpeedTreeLeafTexture ActiveTexture, Vector2 PlacementSize)
        {
            float Reach = 0f;
            if (!Definition.HasLeafMesh(ActiveTexture.MeshIndex))
            {
                return Reach;
            }

            float LargestSide = PlacementSize.Y;
            if (PlacementSize.X > PlacementSize.Y)
            {
                LargestSide = PlacementSize.X;
            }

            foreach (SpeedTreeLeafMeshVertex ActiveVertex in Definition.ListLeafMesh[ActiveTexture.MeshIndex].ListVertex)
            {
                Vector3 Position = ActiveVertex.Position;
                float Distance = SpeedTreeVector.GetApproximateSquareRoot(Position.X * Position.X + Position.Y * Position.Y + Position.Z * Position.Z) * LargestSide;
                if (Distance > Reach)
                {
                    Reach = Distance;
                }
            }

            return Reach;
        }

        /// <summary>
        /// The farthest corner of a card from its origin, the corners in the game's order: the origin's own corner, then across X, both, and across Y.
        /// </summary>
        private static float GetCardReach(Vector3 Origin, Vector2 PlacementSize)
        {
            float Depth = 0f - 0f;
            float OriginY = PlacementSize.Y * Origin.Y;
            float OriginX = Origin.X * PlacementSize.X;
            float Below = 0f - OriginY;
            float Left = 0f - OriginX;
            float Above = PlacementSize.Y - OriginY;
            float Right = PlacementSize.X - OriginX;
            float Reach = 0f;
            float Distance = SpeedTreeVector.GetApproximateSquareRoot(Below * Below + Left * Left + Depth * Depth);
            if (Distance > Reach)
            {
                Reach = Distance;
            }

            Distance = SpeedTreeVector.GetApproximateSquareRoot(Below * Below + Right * Right + Depth * Depth);
            if (Distance > Reach)
            {
                Reach = Distance;
            }

            Distance = SpeedTreeVector.GetApproximateSquareRoot(Above * Above + Right * Right + Depth * Depth);
            if (Distance > Reach)
            {
                Reach = Distance;
            }

            Distance = SpeedTreeVector.GetApproximateSquareRoot(Above * Above + Left * Left + Depth * Depth);
            if (Distance > Reach)
            {
                Reach = Distance;
            }

            return Reach;
        }
    }
}
