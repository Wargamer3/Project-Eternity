using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What makes the garden of the Moon Flower Palace whole again (AnalyzeMoonFlower): where its parts stand from its fountain, or from the middle of the
    /// ground while the fountain is not near it.
    /// </summary>
    public class MoonFlowerAnalysis
        : VillageAnalysis
    {
        private const float FountainDistance = 300f;
        private const float LineDistance = 50f;
        private const float NearColumnDistance = 150f;
        private const float FarColumnDistance = 250f;
        private const float StairsDistance = 100f;
        private const float StairsRiverDistance = 50f;

        private const int WantedPalaceRoadCount = 8;
        private const int WantedColumnCount = 16;
        private const int WantedRoadCount = 4;
        private const int WantedRiverStairsCount = 2;
        private const int WantedFlowerBedCount = 2;
        private const int WantedTreeCount = 2;

        /// <summary>
        /// The sides of the fountain: the X axis goes east and the Z axis goes south.
        /// </summary>
        private const int West = -1;
        private const int East = 1;
        private const int North = -1;
        private const int South = 1;

        /// <summary>
        /// No condition stands for a request.
        /// </summary>
        private static readonly int[] ArrayConditionRequest = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };

        public MoonFlowerAnalysis(string Text)
            : base(Text, VillagePlace.MoonPalaceNumber, ArrayConditionRequest)
        {
        }

        protected override void UpdateConditions(VillageMap Map, StoryEventPlayer StoryEvents)
        {
            Vector3 Center = Vector3.Zero;
            ListCondition[0].IsMet = false;
            List<VillagePlacedPart> ListFountain = Map.GetPlacedParts(VillagePart.PalaceFountain);
            if (ListFountain.Count > 0 && ListFountain[0].Position.Length() < FountainDistance)
            {
                Center = ListFountain[0].Position;
                ListCondition[0].IsMet = true;
            }

            ListCondition[1].IsMet = GetColumnLineCount(Map, VillagePart.PalaceRoad, Center, 0f, LineDistance) >= WantedPalaceRoadCount;
            ListCondition[2].IsMet = GetColumnLineCount(Map, VillagePart.MoonColumn, Center, NearColumnDistance, FarColumnDistance) >= WantedColumnCount;
            int RoadCount = 0;
            foreach (VillagePlacedPart ActiveRoad in Map.GetPlacedParts(VillagePart.GardenRoad))
            {
                if (Math.Abs(ActiveRoad.Position.Z - Center.Z) < LineDistance)
                {
                    ++RoadCount;
                }
            }

            ListCondition[3].IsMet = RoadCount >= WantedRoadCount;
            UpdateStairs(Map, Center);
            ListCondition[6].IsMet = GetCornerCount(Map, VillagePart.FlowerBed, Center, West, North) >= WantedFlowerBedCount;
            ListCondition[7].IsMet = GetCornerCount(Map, VillagePart.PalaceStairs, Center, East, North) > 0;
            ListCondition[8].IsMet = GetCornerCount(Map, VillagePart.SilverBench, Center, East, North) > 0;
            ListCondition[9].IsMet = GetCornerCount(Map, VillagePart.SorrowHall, Center, West, South) > 0;
            ListCondition[10].IsMet = GetCornerCount(Map, VillagePart.StardustPond, Center, East, South) > 0;
            ListCondition[11].IsMet = Map.GetPlacedCount(VillagePart.CamelliaTree) >= WantedTreeCount;
        }

        /// <summary>
        /// The stairs on both sides of the fountain, and those with a river beside them.
        /// </summary>
        private void UpdateStairs(VillageMap Map, Vector3 Center)
        {
            bool HasWestStairs = false;
            bool HasEastStairs = false;
            int RiverStairsCount = 0;
            foreach (VillagePlacedPart ActiveStairs in Map.GetPlacedParts(VillagePart.StarlightStairs))
            {
                Vector3 Offset = ActiveStairs.Position - Center;
                if (Math.Abs(Offset.Z) <= StairsDistance)
                {
                    HasWestStairs = HasWestStairs || Offset.X < -LineDistance;
                    HasEastStairs = HasEastStairs || Offset.X > LineDistance;
                }

                if (Map.River.GetCellCount(ActiveStairs.Position, StairsRiverDistance) > 0)
                {
                    ++RiverStairsCount;
                }
            }

            ListCondition[4].IsMet = HasWestStairs && HasEastStairs;
            ListCondition[5].IsMet = RiverStairsCount >= WantedRiverStairsCount;
        }

        /// <summary>
        /// How many of a part stand on the lines beside the fountain, both of them between the two distances.
        /// </summary>
        private static int GetColumnLineCount(VillageMap Map, int PartNumber, Vector3 Center, float NearDistance, float FarDistance)
        {
            int PartCount = 0;
            foreach (VillagePlacedPart ActivePart in Map.GetPlacedParts(PartNumber))
            {
                float Distance = Math.Abs(ActivePart.Position.X - Center.X);
                if (Distance >= NearDistance && Distance <= FarDistance)
                {
                    ++PartCount;
                }
            }

            return PartCount;
        }

        /// <summary>
        /// How many of a part stand in a corner of the garden, seen from the fountain.
        /// </summary>
        private static int GetCornerCount(VillageMap Map, int PartNumber, Vector3 Center, int SideX, int SideZ)
        {
            int PartCount = 0;
            foreach (VillagePlacedPart ActivePart in Map.GetPlacedParts(PartNumber))
            {
                Vector3 Offset = ActivePart.Position - Center;
                if (Offset.X * SideX >= LineDistance && Offset.Z * SideZ >= LineDistance)
                {
                    ++PartCount;
                }
            }

            return PartCount;
        }
    }
}
