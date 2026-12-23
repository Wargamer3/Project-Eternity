using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The one body of the ship world that nothing collides with, set once the body exists. The time attack's ghost is held in place by the ghost's
    /// own poses, and must not push the ship it races against.
    /// </summary>
    public class ShipIgnoredBody
    {
        private bool HasIgnoredBody;
        private BodyHandle ActiveIgnoredBody;

        public ShipIgnoredBody()
        {
            HasIgnoredBody = false;
        }

        public void SetIgnoredBody(BodyHandle IgnoredBody)
        {
            ActiveIgnoredBody = IgnoredBody;
            HasIgnoredBody = true;
        }

        public bool IsIgnored(CollidableReference Collidable)
        {
            return HasIgnoredBody && Collidable.Mobility != CollidableMobility.Static && Collidable.BodyHandle.Value == ActiveIgnoredBody.Value;
        }
    }
}
