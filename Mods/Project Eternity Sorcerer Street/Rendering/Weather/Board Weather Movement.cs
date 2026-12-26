using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// How far one kind of particle has been carried since the start of the match, in squares.
    /// </summary>
    public class BoardWeatherMovement
    {
        // A multiple of the sizes of the boxes of the shader, in squares.
        private const float LongestTravel = 1440f;

        // In squares per second.
        public Vector3 Velocity;
        public Vector3 Traveled;

        public void Update(float ElapsedSeconds, Vector3 Velocity)
        {
            this.Velocity = Velocity;
            Vector3 NextTraveled = Traveled + Velocity * ElapsedSeconds;
            Traveled = new Vector3(NextTraveled.X % LongestTravel, NextTraveled.Y % LongestTravel, NextTraveled.Z % LongestTravel);
        }
    }
}
