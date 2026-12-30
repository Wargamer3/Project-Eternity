namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One kind of building the generator wants to put up, being looked at.
    public class VillageHouseTrial
    {
        public readonly string HouseName;
        // What is wrong with its doors, stairs and beds. Empty when nothing is.
        public readonly string WayFault;
        public readonly BuildingInspection Inspection;

        public VillageHouseTrial(string HouseName, string WayFault, BuildingInspection Inspection)
        {
            this.HouseName = HouseName;
            this.WayFault = WayFault;
            this.Inspection = Inspection;
        }

        public string GetFault()
        {
            if (WayFault.Length > 0)
            {
                return WayFault;
            }

            if (Inspection.LacksRoof())
            {
                return "rooms have no roof above them";
            }

            return Inspection.GetFault();
        }
    }
}
