using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A wall of a placed house that lamps and chimneys hang on (CEditParts::GetWallPlane): its middle and its normal in the house's space, and how far
    /// it reaches from its middle, across and up.
    /// </summary>
    public class VillageWall
    {
        public readonly Vector3 Normal;
        public readonly Vector3 Center;
        public readonly float Left;
        public readonly float Right;
        public readonly float Bottom;
        public readonly float Top;

        public VillageWall(VillageArea Walls, int WallNumber)
        {
            Vector3 Sum = Vector3.Zero;
            Vector3 Minimum = Vector3.Zero;
            Vector3 Maximum = Vector3.Zero;
            int CornerCount = 0;
            for (int T = 0; T < Walls.TriangleCount; ++T)
            {
                if (Walls.ListWall[T] != WallNumber)
                {
                    continue;
                }

                for (int C = T * 3; C < T * 3 + 3; ++C)
                {
                    if (CornerCount == 0)
                    {
                        Normal = Walls.ListNormal[T];
                        Minimum = Walls.ListCorner[C];
                        Maximum = Walls.ListCorner[C];
                    }

                    Minimum = Vector3.Min(Minimum, Walls.ListCorner[C]);
                    Maximum = Vector3.Max(Maximum, Walls.ListCorner[C]);
                    Sum += Walls.ListCorner[C];
                    ++CornerCount;
                }
            }

            Center = Sum / CornerCount;
            Bottom = Minimum.Y - Center.Y;
            Top = Maximum.Y - Center.Y;
            Left = -GetFlatDistance(Minimum, Center);
            Right = GetFlatDistance(Maximum, Center);
        }

        private static float GetFlatDistance(Vector3 A, Vector3 B)
        {
            return new Vector2(A.X - B.X, A.Z - B.Z).Length();
        }

        /// <summary>
        /// The wall's own axes: across it, up it and out of it.
        /// </summary>
        public Matrix GetBasis()
        {
            Vector3 Across = Vector3.Cross(Vector3.Up, Normal);
            Vector3 Upward = Vector3.Cross(Normal, Across);
            Matrix Basis = Matrix.Identity;
            Basis.Right = Across;
            Basis.Up = Upward;
            Basis.Backward = Normal;
            Basis.Translation = Center;
            return Basis;
        }
    }
}
