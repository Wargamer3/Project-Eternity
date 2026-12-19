using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The color of each of a ship model's paints: drawn from the ship's color for a racing ship, fixed reds for the vampire.
    /// </summary>
    public static class ShipPaintColors
    {
        /// <summary>
        /// Shares of white mixed into the ship's color for the trim, and of black for the nacelles.
        /// </summary>
        private const float TrimWhiteShare = 0.55f;
        private const float NacelleBlackShare = 0.5f;

        public static Color GetPartColor(ShipModelPart.Paints PartPaint, Color ShipColor)
        {
            switch (PartPaint)
            {
                case ShipModelPart.Paints.Body:
                    return ShipColor;

                case ShipModelPart.Paints.Trim:
                    return Color.Lerp(ShipColor, Color.White, TrimWhiteShare);

                case ShipModelPart.Paints.Canopy:
                    return new Color(20, 45, 70);

                default:
                    return Color.Lerp(ShipColor, Color.Black, NacelleBlackShare);
            }
        }

        public static Color GetVampirePartColor(ShipModelPart.Paints PartPaint)
        {
            switch (PartPaint)
            {
                case ShipModelPart.Paints.Body:
                    return new Color(70, 0, 15);

                case ShipModelPart.Paints.Trim:
                    return Color.Crimson;

                case ShipModelPart.Paints.Canopy:
                    return new Color(90, 0, 0);

                default:
                    return new Color(30, 0, 5);
            }
        }
    }
}
