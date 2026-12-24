using System;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How the picture of an effect moves on its triangles: its place, its turn and its size, around the middle of the picture.
    /// </summary>
    public sealed class StageVfxPicturePlace
    {
        private readonly StageVfxCurve Place;
        private readonly StageVfxCurve Turn;
        private readonly StageVfxCurve Size;

        private Vector2 CurrentPlace;
        private Vector2 CurrentSize;
        private float Cosine;
        private float Sine;

        public StageVfxPicturePlace(JsonNode Curves)
        {
            Place = StageVfxCurve.Read(Curves[0], 2);
            Turn = StageVfxCurve.Read(Curves[1], 1);
            Size = StageVfxCurve.Read(Curves[2], 2);
        }

        public void Read(float Time)
        {
            Vector4 PlaceValue = Place.GetValue(Time);
            Vector4 SizeValue = Size.GetValue(Time);
            float Angle = Turn.GetValue(Time).X;
            CurrentPlace = new Vector2(PlaceValue.X, PlaceValue.Y);
            CurrentSize = new Vector2(SizeValue.X, SizeValue.Y);
            Cosine = MathF.Cos(Angle);
            Sine = MathF.Sin(Angle);
        }

        /// <summary>
        /// Adds what chance gives to the place and the size that were just read.
        /// </summary>
        public void Add(Vector2 AddedPlace, Vector2 AddedSize)
        {
            CurrentPlace += AddedPlace;
            CurrentSize += AddedSize;
        }

        public Vector2 Move(Vector2 Uv)
        {
            Vector2 FromMiddle = (Uv - new Vector2(0.5f)) * CurrentSize;
            return new Vector2(FromMiddle.X * Cosine - FromMiddle.Y * Sine, FromMiddle.X * Sine + FromMiddle.Y * Cosine) + CurrentPlace + new Vector2(0.5f);
        }
    }
}
