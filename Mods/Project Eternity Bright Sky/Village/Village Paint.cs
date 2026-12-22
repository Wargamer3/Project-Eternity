using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The paints of the village's houses and fences (GetPenkiColor, emGetPenkiItemNo), by the number a placed part keeps.
    /// </summary>
    public class VillagePaint
    {
        /// <summary>
        /// The paints of the iron houses Veniccio's laboratories want, and those two of the townspeople want their house in.
        /// </summary>
        public const int Blue = 1;
        public const int Green = 3;
        public const int Purple = 5;
        public const int Pink = 6;

        /// <summary>
        /// The menu shows the paints brighter than the parts wear them.
        /// </summary>
        private const float SwatchLight = 1.6f;

        public static readonly VillagePaint[] ArrayPaint =
        {
            new VillagePaint(237, new Vector3(90.5f, 38.2f, 35f)),
            new VillagePaint(238, new Vector3(38.2f, 63.7f, 76.5f)),
            new VillagePaint(242, new Vector3(155f, 145f, 50.5f)),
            new VillagePaint(240, new Vector3(63.7f, 89.25f, 63.7f)),
            new VillagePaint(241, new Vector3(128.5f, 90.8f, 30f)),
            new VillagePaint(243, new Vector3(76.5f, 63.8f, 89f)),
            new VillagePaint(244, new Vector3(128f, 76f, 76f)),
            new VillagePaint(239, new Vector3(50f, 50f, 50f))
        };

        public readonly int ItemNumber;

        /// <summary>
        /// What the painted material multiplies its texture by.
        /// </summary>
        public readonly Vector3 Color;

        private VillagePaint(int ItemNumber, Vector3 Color)
        {
            this.ItemNumber = ItemNumber;
            this.Color = Color / 128f;
        }

        public Color GetSwatchColor()
        {
            return new Color(Vector3.Min(Color * SwatchLight, Vector3.One));
        }
    }
}
