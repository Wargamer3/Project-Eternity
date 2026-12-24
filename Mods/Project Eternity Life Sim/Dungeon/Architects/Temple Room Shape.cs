using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the corners of a temple's room are cut: how many cells each row loses at both ends, from the top row or the bottom one toward the middle. The walls then go
    // straight over the steps the cells make, so the same cut gives slanted walls or a round room.
    public sealed class TempleRoomShape
    {
        // One cut per size, from a single cell to five rows. Each row's step goes from flat to steep, as a circle does.
        static readonly int[][] ArrayRoundCut = new int[][]
        {
            new int[] { },
            new int[] { 1 },
            new int[] { 2, 1 },
            new int[] { 3, 1, 1 },
            new int[] { 4, 2, 1, 1 },
            new int[] { 5, 3, 2, 1, 1 },
        };

        // The way in is two cells wide and stands in the middle of a side.
        const int DoorCells = 2;

        readonly int[] ArrayRowCut;

        TempleRoomShape(int[] ArrayRowCut)
        {
            this.ArrayRowCut = ArrayRowCut;
        }

        public static TempleRoomShape CreateSquare()
        {
            return new TempleRoomShape(ArrayRoundCut[0]);
        }

        // Round, or oval when the room is longer than it is wide.
        public static TempleRoomShape CreateRound(Rectangle Room)
        {
            return new TempleRoomShape(ArrayRoundCut[Math.Min(GetLargestCut(Room), ArrayRoundCut.Length - 1)]);
        }

        // Eight sides of about the same length.
        public static TempleRoomShape CreateOctagon(Rectangle Room)
        {
            float SideShare = 1f / (2f + MathF.Sqrt(2f));
            return CreateSlanted(Math.Min(GetLargestCut(Room), Convert.ToInt32(MathF.Round(Math.Min(Room.Width, Room.Height) * SideShare))));
        }

        // A square standing on its corner, as far as the ways in leave it.
        public static TempleRoomShape CreateDiamond(Rectangle Room)
        {
            return CreateSlanted(GetLargestCut(Room));
        }

        static TempleRoomShape CreateSlanted(int CutCells)
        {
            int[] ArrayRowCut = new int[CutCells];
            for (int R = 0; R < CutCells; R++)
            {
                ArrayRowCut[R] = CutCells - R;
            }

            return new TempleRoomShape(ArrayRowCut);
        }

        static int GetLargestCut(Rectangle Room)
        {
            return (Math.Min(Room.Width, Room.Height) - DoorCells) / 2;
        }

        public bool Contains(Rectangle Room, int X, int Y)
        {
            int Column = Math.Min(X - Room.Left, Room.Right - 1 - X);
            int Row = Math.Min(Y - Room.Top, Room.Bottom - 1 - Y);
            return Column >= 0 && Row >= 0 && (Row >= ArrayRowCut.Length || Column >= ArrayRowCut[Row]);
        }
    }
}
