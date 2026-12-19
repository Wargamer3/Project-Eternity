using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class DungeonSconce
    {
        public Vector3 Mount;
        public Vector3 Flame;
        public float Angle;

        public DungeonSconce(Vector3 Mount, Vector3 Flame, float Angle)
        {
            this.Mount = Mount;
            this.Flame = Flame;
            this.Angle = Angle;
        }
    }

    // Wall candles follow the cell layout and the floor's visual seed, so drawing and the light bake place the same flames.
    public static class DungeonSconces
    {
        public const float Reach = DungeonView.Cell * 4f;

        static readonly int[] ArrayStepX;
        static readonly int[] ArrayStepY;
        static readonly float[] ArrayAngle;

        static DungeonSconces()
        {
            ArrayStepX = new int[] { 0, 0, 1, -1 };
            ArrayStepY = new int[] { -1, 1, 0, 0 };
            ArrayAngle = new float[] { 0f, MathHelper.Pi, MathHelper.PiOver2, -MathHelper.PiOver2 };
        }


        public static void AddCellSconces(DungeonFloor Floor, DungeonCell Cell, List<DungeonSconce> ListSconce)
        {
            if (Cell.Role == DungeonRole.Door || Cell.Role == DungeonRole.Step || Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                return;
            }

            bool North = Floor.IsSolid(Cell.X, Cell.Y - 1);
            bool South = Floor.IsSolid(Cell.X, Cell.Y + 1);
            bool East = Floor.IsSolid(Cell.X + 1, Cell.Y);
            bool West = Floor.IsSolid(Cell.X - 1, Cell.Y);
            bool Corridor = (North && South && !East && !West) || (East && West && !North && !South);
            bool[] ArraySide = new bool[] { North, South, East, West };
            int Hash = Floor.VisualHash(Cell.X, Cell.Y);
            int Every;
            if (Corridor)
            {
                Every = 4;
            }
            else
            {
                Every = 3;
            }

            for (int S = 0; S < 4; S++)
            {
                if (!ArraySide[S])
                {
                    continue;
                }

                int Lane = Hash + S * 17;
                if (Lane % Every != 0)
                {
                    continue;
                }

                Vector3 Edge = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(ArrayStepX[S] * DungeonView.Cell * 0.5f, 0f, ArrayStepY[S] * DungeonView.Cell * 0.5f);
                Vector3 Inward = new Vector3(-ArrayStepX[S], 0f, -ArrayStepY[S]);
                Vector3 Along = new Vector3(-ArrayStepY[S], 0f, ArrayStepX[S]);
                int SideX = -ArrayStepY[S];
                int SideZ = ArrayStepX[S];
                float Slide;
                if (Floor.IsSolid(Cell.X + SideX, Cell.Y + SideZ) && !Floor.IsSolid(Cell.X - SideX, Cell.Y - SideZ))
                {
                    Slide = -8f;
                }
                else if (Floor.IsSolid(Cell.X - SideX, Cell.Y - SideZ) && !Floor.IsSolid(Cell.X + SideX, Cell.Y + SideZ))
                {
                    Slide = 8f;
                }
                else
                {
                    Slide = (Lane % 3 - 1) * 5f;
                }

                Vector3 Mount = Edge + Inward * 8f + Along * Slide + new Vector3(0f, 16f, 0f);
                Vector3 Flame = Mount + new Vector3(0f, 12.5f, 0f) + Inward * 1.5f;
                ListSconce.Add(new DungeonSconce(Mount, Flame, ArrayAngle[S]));
            }
        }
    }
}
