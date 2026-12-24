using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// One of the many things a layer of an effect gives birth to: a petal, a spark, an after-image. Its curves are around the layer and start when it is born; null for those it doesn't have.
    /// </summary>
    public sealed class StageVfxCopy
    {
        public readonly float Start;
        // 0 when it lives as long as its layer says.
        public readonly float Life;
        public readonly StageVfxCurve Place;
        public readonly StageVfxCurve Turn;
        public readonly StageVfxCurve Size;
        public readonly StageVfxCurve Color;
        // Where a spark comes from.
        public readonly StageVfxCurve Tail;
        // How far it went from where it was born, beside its layer.
        public readonly StageVfxCurve Moved;
        // The first picture it shows, for an animated drawing.
        public readonly float FirstPicture;
        // Where it was born, and what chance adds to the numbers of the layer for this one.
        public readonly Vector3 AddedPlace;
        public readonly Vector3 AddedTurn;
        public readonly Vector3 AddedSize;
        public readonly Vector2 AddedPicturePlace;
        public readonly Vector2 AddedPictureSize;
        // What carried the effect when it was born, for what no longer follows it: its three axes, then its place.
        public readonly Matrix Carrier;
        public readonly bool HasCarrier;

        public StageVfxCopy(JsonNode Settings)
        {
            Start = Settings["Start"].GetValue<float>();
            if (Settings["Life"] != null)
            {
                Life = Settings["Life"].GetValue<float>();
            }

            Place = StageVfxCurve.Read(Settings, "Place", 3);
            Turn = StageVfxCurve.Read(Settings, "Turn", 3);
            Size = StageVfxCurve.Read(Settings, "Size", 3);
            Color = StageVfxCurve.Read(Settings, "Colour", 4);
            Tail = StageVfxCurve.Read(Settings, "Tail", 3);
            Moved = StageVfxCurve.Read(Settings, "Moved", 3);
            if (Settings["FirstPicture"] != null)
            {
                FirstPicture = Settings["FirstPicture"].GetValue<float>();
            }

            AddedPlace = ReadAdded(Settings, "AddedPlace");
            AddedTurn = ReadAdded(Settings, "AddedTurn");
            AddedSize = ReadAdded(Settings, "AddedSize");
            Vector3 PicturePlace = ReadAdded(Settings, "AddedPicturePlace");
            Vector3 PictureSize = ReadAdded(Settings, "AddedPictureSize");
            AddedPicturePlace = new Vector2(PicturePlace.X, PicturePlace.Y);
            AddedPictureSize = new Vector2(PictureSize.X, PictureSize.Y);
            if (Settings["Carrier"] != null)
            {
                float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings["Carrier"]);
                HasCarrier = true;
                Carrier = new Matrix(
                    ArrayNumber[0], ArrayNumber[1], ArrayNumber[2], 0,
                    ArrayNumber[3], ArrayNumber[4], ArrayNumber[5], 0,
                    ArrayNumber[6], ArrayNumber[7], ArrayNumber[8], 0,
                    ArrayNumber[9], ArrayNumber[10], ArrayNumber[11], 1);
            }
        }

        /// <summary>
        /// How far from the place of the layer it is.
        /// </summary>
        public Vector3 GetAddedPlace(float Age)
        {
            if (Moved == null)
            {
                return AddedPlace;
            }

            return AddedPlace + Moved.GetVector(Age);
        }

        private static Vector3 ReadAdded(JsonNode Settings, string Name)
        {
            if (Settings[Name] == null)
            {
                return Vector3.Zero;
            }

            float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings[Name]);
            float Third = 0;
            if (ArrayNumber.Length > 2)
            {
                Third = ArrayNumber[2];
            }

            return new Vector3(ArrayNumber[0], ArrayNumber[1], Third);
        }
    }
}
