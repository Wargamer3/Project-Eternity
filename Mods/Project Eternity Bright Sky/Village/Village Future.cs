using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the future of a village needs (a GEO_ANALYZE block of geo1.cfg).
    /// </summary>
    public class VillageFuture
    {
        public readonly int VillageNumber;
        public readonly List<VillageCondition> ListCondition;
        public readonly List<VillageRequest> ListRequest;

        public VillageFuture(int VillageNumber)
        {
            this.VillageNumber = VillageNumber;
            ListCondition = new List<VillageCondition>();
            ListRequest = new List<VillageRequest>();
        }
    }
}
