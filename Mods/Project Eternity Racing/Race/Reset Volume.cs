using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A volume of the scenery that puts the ships that enter it back on the track, a node with a PE_race_volume of type reset and autoReset set,
    /// as the native FIResetVolume with m_bAutoReset. Its convex pieces are the shapes of the volume's brush.
    /// </summary>
    public class ResetVolume
    {
        public readonly List<TriggerHull> ListHull;
        /// <summary>
        /// Ships whose hull touches the volume, so that each is reset once when it enters.
        /// </summary>
        public readonly List<Vehicule> ListShipTouching;

        public ResetVolume(List<TriggerHull> ListHull)
        {
            this.ListHull = ListHull;

            ListShipTouching = new List<Vehicule>();
        }
    }
}
