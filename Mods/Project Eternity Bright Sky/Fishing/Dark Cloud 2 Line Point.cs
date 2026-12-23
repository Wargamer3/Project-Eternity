using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A weight of Dark Cloud 2's rod, line and tackle (FISH_POINT): where it is, where it was before the tick and what it moves a tick.
    /// </summary>
    public class DarkCloud2LinePoint
    {
        public Vector3 Position;
        public Vector3 OldPosition;
        public Vector3 Velocity;

        public DarkCloud2LinePoint()
        {
            Place(Vector3.Zero);
        }

        /// <summary>
        /// The point set still at a place.
        /// </summary>
        public void Place(Vector3 NewPosition)
        {
            Position = NewPosition;
            OldPosition = NewPosition;
            Velocity = Vector3.Zero;
        }

        /// <summary>
        /// BindPosition: brings two points back to a distance of each other; the first moves by what Share leaves, the second by Share.
        /// </summary>
        public static void Bind(DarkCloud2LinePoint First, DarkCloud2LinePoint Second, float Length, float Share)
        {
            Vector3 Difference = First.Position - Second.Position;
            float Distance = Difference.Length();
            if (Distance <= 0f)
            {
                return;
            }

            float Excess = Distance - Length;
            First.Position -= Difference * ((1f - Share) * Excess / Distance);
            Second.Position += Difference * (Share * Excess / Distance);
        }
    }
}
