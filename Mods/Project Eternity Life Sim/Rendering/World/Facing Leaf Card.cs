using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One leaf card of the Low tree setting: its center, its corners at their authored size, and its triangles. A merged card keeps
    // the corners of the first card of its pair, as SpeedTree's merged leaf is a copy of its pair's first leaf.
    public sealed class FacingLeafCard
    {
        public Vector3 Center;
        // The corners, whose Corner holds the authored offset from Center. The level that draws the card scales it.
        public readonly List<FacingLeafVertex> ListVertex;
        // Three entries of ListVertex per triangle.
        public readonly List<int> ListTriangleIndex;
        // The card's larger side, along the texture's u or v.
        public float Side;
        public float MeanOcclusion;

        public FacingLeafCard(Vector3 Center)
        {
            this.Center = Center;
            ListVertex = new List<FacingLeafVertex>();
            ListTriangleIndex = new List<int>();
        }

        // The card SpeedTree's merge makes from a pair: this card's corners, halfway between the two centers, with the mean of their
        // occlusions.
        public FacingLeafCard GetMerged(FacingLeafCard SecondCard)
        {
            FacingLeafCard MergedCard = new FacingLeafCard((Center + SecondCard.Center) * 0.5f);
            MergedCard.Side = Side;
            MergedCard.ListTriangleIndex.AddRange(ListTriangleIndex);
            float OcclusionSum = 0f;
            foreach (FacingLeafVertex SourceVertex in ListVertex)
            {
                FacingLeafVertex MergedVertex = SourceVertex;
                MergedVertex.Occlusion = (SourceVertex.Occlusion + SecondCard.MeanOcclusion) * 0.5f;
                OcclusionSum += MergedVertex.Occlusion;
                MergedCard.ListVertex.Add(MergedVertex);
            }

            MergedCard.MeanOcclusion = OcclusionSum / ListVertex.Count;
            return MergedCard;
        }
    }
}
