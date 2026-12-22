using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// PIECE_MATERIAL: the colour one material of a piece's frame has in place of its own, and which of the part's paints replaces it.
    /// </summary>
    public class GridPieceMaterial
    {
        /// <summary>
        /// The paint of a colour that never changes.
        /// </summary>
        public const int NoPaintSlot = -1;

        /// <summary>
        /// What the name of the material made for the frame has after the original's.
        /// </summary>
        private const string NameMark = "@paint:";

        public readonly string FrameName;
        public readonly int MaterialNumber;
        public readonly Vector3 Color;
        public readonly int PaintSlot;

        public GridPieceMaterial(string FrameName, int MaterialNumber, Vector3 Color, int PaintSlot)
        {
            this.FrameName = FrameName;
            this.MaterialNumber = MaterialNumber;
            this.Color = Color;
            this.PaintSlot = PaintSlot;
        }

        public static string GetNameEnd(string FrameName, int MaterialNumber)
        {
            return NameMark + FrameName + ":" + MaterialNumber + "@";
        }

        public bool IsMaterial(string MaterialName)
        {
            return MaterialName.Contains(GetNameEnd(FrameName, MaterialNumber));
        }
    }
}
