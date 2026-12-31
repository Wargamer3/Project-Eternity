using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named road preset for the Draw road and Edit road brushes: its surface, its tile theme and whether new bends curve.
    sealed class RoadProfile
    {
        public static readonly List<RoadProfile> ListProfiles;

        public readonly string Name;
        public readonly bool Paved;
        public readonly bool Rutted;
        public readonly VillageTheme Theme;
        public readonly bool Curved;

        static RoadProfile()
        {
            ListProfiles = new List<RoadProfile>();
            ListProfiles.Add(new RoadProfile("Village lane", false, false, VillageTheme.Tavern, true));
            ListProfiles.Add(new RoadProfile("Stone street", true, false, VillageTheme.Tavern, true));
            ListProfiles.Add(new RoadProfile("Straight street", true, false, VillageTheme.Tavern, false));
            ListProfiles.Add(new RoadProfile("Old track", false, false, VillageTheme.Abandoned, true));
            ListProfiles.Add(new RoadProfile("Cart track", false, true, VillageTheme.Tavern, true));
            ListProfiles.Add(new RoadProfile("Demonic road", false, false, VillageTheme.Demonic, true));
        }

        RoadProfile(string Name, bool Paved, bool Rutted, VillageTheme Theme, bool Curved)
        {
            this.Name = Name;
            this.Paved = Paved;
            this.Rutted = Rutted;
            this.Theme = Theme;
            this.Curved = Curved;
        }
    }
}
