using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The leaves of one level of detail as SpeedTreeRT hands them to the game (the 0x60-byte leaf level of CLeafGeometry, 82883BA0):
    /// the leaves, and one card for each texture choice and rocking group, in the order of the leaves' cluster index.
    /// </summary>
    public sealed class SpeedTreeLeafLod
    {
        private const float DimmingScale = 255f;

        public readonly int Lod;
        public readonly List<SpeedTreeLeaf> ListLeaf;
        public readonly List<SpeedTreeLeafCard> ListCard;
        private readonly int RockingGroupCount;

        public SpeedTreeLeafLod(int Lod, List<SpeedTreeLeaf> ListLeaf, int RockingGroupCount)
        {
            this.Lod = Lod;
            this.ListLeaf = ListLeaf;
            this.RockingGroupCount = RockingGroupCount;
            ListCard = new List<SpeedTreeLeafCard>();
        }

        /// <summary>
        /// The card a leaf is drawn with: its rocking group plus the rocking group count times its texture choice, kept to a byte as the game stores it.
        /// </summary>
        public int GetClusterIndex(SpeedTreeLeaf ActiveLeaf)
        {
            return (ActiveLeaf.RockingGroup + RockingGroupCount * ActiveLeaf.TextureIndex) & 0xff;
        }

        public SpeedTreeLeafCard GetCard(SpeedTreeLeaf ActiveLeaf)
        {
            return ListCard[GetClusterIndex(ActiveLeaf)];
        }

        /// <summary>
        /// How much the leaf is lit, from its dimming byte.
        /// </summary>
        public float GetDimming(SpeedTreeLeaf ActiveLeaf)
        {
            return Convert.ToSingle(Convert.ToDouble(ActiveLeaf.Dimming) / Convert.ToDouble(DimmingScale));
        }

        /// <summary>
        /// How much the leaf follows its primary wind matrix: one minus the weight it was placed with.
        /// </summary>
        public float GetPrimaryWindWeight(SpeedTreeLeaf ActiveLeaf)
        {
            return 1f - ActiveLeaf.PrimaryWindWeight;
        }

        public float GetSecondaryWindWeight(SpeedTreeLeaf ActiveLeaf)
        {
            return 1f - ActiveLeaf.SecondaryWindWeight;
        }

        public byte GetPrimaryWindMatrix(SpeedTreeLeaf ActiveLeaf)
        {
            return SpeedTreeIndexedGeometry.GetWindMatrix(ActiveLeaf.PrimaryWindIndex);
        }

        public byte GetSecondaryWindMatrix(SpeedTreeLeaf ActiveLeaf)
        {
            return SpeedTreeIndexedGeometry.GetWindMatrix(ActiveLeaf.SecondaryWindIndex);
        }
    }
}
