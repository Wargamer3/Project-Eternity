namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the residents who ride the train sit: their car, their seat in it and how far from the middle (_GET_NPC_TRAIN_ETC), and the place of
    /// each seat (_GET_TRAIN_NPC_POS). The guest car of Ixion has its floor at 0.
    /// </summary>
    public static class TrainSeats
    {
        private const float GuestCarFloor = 55f;

        private static readonly int[][] ArrayRowOfResident = new int[][]
        {
            new int[] { 1, 1, 39 },
            new int[] { 1, 0, 45 },
            new int[] { 1, 2, 45 },
            new int[] { 1, 3, 45 },
            new int[] { 3, 5, 45 },
            new int[] { 1, 5, 45 },
            new int[] { 1, 6, 45 },
            new int[] { 1, 7, 45 },
            new int[] { 1, 8, 45 },
            new int[] { 2, 0, 45 },
            new int[] { 2, 1, 45 },
            new int[] { 2, 2, 45 },
            new int[] { 2, 3, 45 },
            new int[] { 2, 4, 45 },
            new int[] { 2, 5, 39 },
            new int[] { 2, 6, 45 },
            new int[] { 2, 7, 45 },
            new int[] { 3, 0, 45 },
            new int[] { 3, 1, 45 },
            new int[] { 3, 2, 45 },
            new int[] { 3, 3, 45 },
            new int[] { 3, 4, 45 },
            new int[] { 1, 4, 45 },
            new int[] { 3, 6, 45 },
            new int[] { 3, 7, 45 },
        };

        private static readonly float[][] ArraySeat = new float[][]
        {
            new float[] { -40f, 60f, 1.57f },
            new float[] { 40f, 60f, -1.57f },
            new float[] { -40f, -60f, 1.57f },
            new float[] { 40f, -60f, -1.57f },
            new float[] { -40f, 115f, 1.57f },
            new float[] { 40f, 115f, -1.57f },
            new float[] { -40f, -115f, 1.57f },
            new float[] { 40f, -115f, -1.57f },
            new float[] { -40f, 170f, 1.57f },
            new float[] { 40f, 170f, -1.57f },
            new float[] { -40f, -170f, 1.57f },
            new float[] { 40f, -170f, -1.57f },
        };

        /// <summary>
        /// A value of a resident, counted from 1: 0 for the car, 1 for the seat, 2 for the distance from the middle.
        /// </summary>
        public static int GetResidentValue(int Resident, int Column)
        {
            return ArrayRowOfResident[Resident - 1][Column];
        }

        public static bool IsSeat(int Seat)
        {
            return Seat >= 0 && Seat < ArraySeat.Length;
        }

        /// <summary>
        /// The seat's X, Y, Z and the angle its resident faces.
        /// </summary>
        public static float[] GetSeat(int Seat, bool IsIxion)
        {
            float SeatHeight = GuestCarFloor;
            if (IsIxion)
            {
                SeatHeight = 0f;
            }

            return new float[] { ArraySeat[Seat][0], SeatHeight, ArraySeat[Seat][1], ArraySeat[Seat][2] };
        }
    }
}
