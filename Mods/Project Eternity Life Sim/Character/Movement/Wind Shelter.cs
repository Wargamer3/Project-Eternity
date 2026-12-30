using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Whether a roof keeps the wind away from a character. It only changes by walking or by building, so a look now and then is enough.
    /// </summary>
    public sealed class WindShelter
    {
        private const float SecondsBetweenLooks = 0.5f;
        // A step long enough to come out from under a roof, in world units.
        private const float StepLength = 16f;

        private MapInfo LastMap;
        private Vector3 LastPlace;
        private float SecondsLeft;
        private bool IsSheltered;

        public bool IsUnderRoof(PlayerCharacter Who, float Seconds)
        {
            SecondsLeft -= Seconds;
            MapInfo Map = Who.SharedMapContex.CurrentMapInfo;
            if (SecondsLeft <= 0f || Map != LastMap || Vector3.DistanceSquared(Who.Position, LastPlace) > StepLength * StepLength)
            {
                SecondsLeft = SecondsBetweenLooks;
                LastMap = Map;
                LastPlace = Who.Position;
                IsSheltered = Climate.Roof(Who);
            }

            return IsSheltered;
        }
    }
}
