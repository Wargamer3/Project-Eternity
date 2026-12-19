using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A WATER_SURFACE line of a town map's mapinfo.cfg and its WATER_SHAKE lines (CommandWATER_SURFACE, CommandWATER_SHAKE): a grid of
    /// Rows by Columns cells from CornerA to CornerB, at Offset, that ripples (CWater) and bends what is behind it. A surface named before any
    /// part (PartNumber -1) follows the camera on its Follow axes.
    /// </summary>
    public class DungeonWaterSurfaceInfo
    {
        public const int MaximumRippleCount = 4;
        public const int NoPart = -1;

        public readonly string Name;
        public readonly int Rows;
        public readonly int Columns;
        public readonly Vector3 CornerA;
        public readonly Vector3 CornerB;
        public readonly Vector3 Offset;

        /// <summary>
        /// How fast a ripple spreads to the next cell (the wave equation's c), squared by Hamon.
        /// </summary>
        public readonly float WaveSpeed;

        /// <summary>
        /// How much of each cell's change since the last step is lost.
        /// </summary>
        public readonly float Damping;

        /// <summary>
        /// How high a cell's height lifts its vertex; 0 keeps the surface flat and only bends what shows through.
        /// </summary>
        public readonly float HeightScale;

        /// <summary>
        /// How many screen pixels a unit of slope shifts the picture seen through a vertex: across the 640 pixels and down the 224 rows of
        /// the field the game copies.
        /// </summary>
        public readonly float Distortion;

        /// <summary>
        /// The surface's colour, 128 leaving the picture as it is.
        /// </summary>
        public readonly Vector3 Color;

        public readonly bool[] ArrayFollow;
        public readonly int PartNumber;

        /// <summary>
        /// The WATER_SHAKE lines: X the row and Y the column pushed each frame (below 0 a random one), Z the push and W the largest random
        /// part added to it.
        /// </summary>
        public readonly List<Vector4> ListRipple;

        public DungeonWaterSurfaceInfo(string Name, int Rows, int Columns, Vector3 CornerA, Vector3 CornerB, Vector3 Offset, Vector4 RippleParameters,
            Vector3 Color, bool[] ArrayFollow, int PartNumber)
        {
            this.Name = Name;
            this.Rows = Rows;
            this.Columns = Columns;
            this.CornerA = CornerA;
            this.CornerB = CornerB;
            this.Offset = Offset;
            WaveSpeed = RippleParameters.X;
            Damping = RippleParameters.Y;
            HeightScale = RippleParameters.Z;
            Distortion = RippleParameters.W;
            this.Color = Color;
            this.ArrayFollow = ArrayFollow;
            this.PartNumber = PartNumber;
            ListRipple = new List<Vector4>();
        }

        /// <summary>
        /// A WATER_SHAKE line: the first free of the four slots, a slot being free while its push and random part are both 0.
        /// </summary>
        public void AddRipple(int Row, int Column, float Power, float Range)
        {
            if (ListRipple.Count >= MaximumRippleCount || (Power == 0f && Range == 0f))
            {
                return;
            }

            ListRipple.Add(new Vector4(Row, Column, Power, Range));
        }
    }
}
