using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the solid body of a climber is at that moment of its motion.
    public sealed class ClimbPlace
    {
        public readonly float Seconds;
        public Vector3 Place;

        public ClimbPlace(float Seconds, Vector3 Place)
        {
            this.Seconds = Seconds;
            this.Place = Place;
        }
    }
}
