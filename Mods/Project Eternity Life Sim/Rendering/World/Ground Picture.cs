using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the game keeps of the picture of a ground out of the graphics card: its color as a whole and its relief.
    public sealed class GroundPicture
    {
        private const int ReliefSide = 256;
        // Where the height is among the bytes of a texel.
        private const int HeightByte = 3;

        public readonly string Name;
        // Its layer in the arrays of GroundPictures.
        public readonly int Layer;
        public readonly Vector3 AverageColor;
        private readonly byte[] ArrayHeight;
        private readonly float MeanHeight;

        public GroundPicture(string Name, int Layer, PicturePixels Colors, PicturePixels Surfaces)
        {
            this.Name = Name;
            this.Layer = Layer;
            byte[] ArrayAverage = Colors.ListLevel[Colors.ListLevel.Count - 1];
            AverageColor = new Color(ArrayAverage[0], ArrayAverage[1], ArrayAverage[2]).ToVector3();
            byte[] ArraySurface = Surfaces.ListLevel[Surfaces.GetLevel(ReliefSide)];
            ArrayHeight = new byte[ReliefSide * ReliefSide];
            double HeightSum = 0d;
            for (int H = 0; H < ArrayHeight.Length; H++)
            {
                ArrayHeight[H] = ArraySurface[H * PicturePixels.BytesPerTexel + HeightByte];
                HeightSum += ArrayHeight[H];
            }

            MeanHeight = (float)(HeightSum / (ArrayHeight.Length * 255d));
        }

        // How far a place of the picture stands over its mean height, or under it. Place is in repeats of the picture.
        public float GetRelief(Vector2 Place)
        {
            float X = (Place.X - System.MathF.Floor(Place.X)) * ReliefSide - 0.5f;
            float Y = (Place.Y - System.MathF.Floor(Place.Y)) * ReliefSide - 0.5f;
            int Column = (int)System.MathF.Floor(X);
            int Row = (int)System.MathF.Floor(Y);
            float North = MathHelper.Lerp(GetHeight(Column, Row), GetHeight(Column + 1, Row), X - Column);
            float South = MathHelper.Lerp(GetHeight(Column, Row + 1), GetHeight(Column + 1, Row + 1), X - Column);
            return MathHelper.Lerp(North, South, Y - Row) / 255f - MeanHeight;
        }

        private float GetHeight(int Column, int Row)
        {
            return ArrayHeight[((Row + ReliefSide) % ReliefSide) * ReliefSide + (Column + ReliefSide) % ReliefSide];
        }
    }
}
