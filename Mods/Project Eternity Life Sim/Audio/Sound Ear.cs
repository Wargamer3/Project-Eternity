using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the world is heard from: the eye of a player, in absolute space, as the picture and the game don't count from the same place.
    public sealed class SoundEar
    {
        private readonly Vector3 Place;
        private readonly Vector3 Right;

        public SoundEar(Matrix View)
        {
            Matrix Eye = Matrix.Invert(View);
            Place = WorldAnchor.Absolute(Eye.Translation);
            Right = Eye.Right;
        }

        public float GetDistance(Vector3 SoundPlace)
        {
            return Vector3.Distance(Place, SoundPlace);
        }

        // From -1 on the left to 1 on the right. What is closer than NearUnits is on no side.
        public float GetSide(Vector3 SoundPlace, float NearUnits)
        {
            return Vector3.Dot(SoundPlace - Place, Right) / Math.Max(NearUnits, GetDistance(SoundPlace));
        }
    }
}
