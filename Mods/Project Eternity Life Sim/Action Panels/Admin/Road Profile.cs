using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named road preset for the Draw road and Edit road brushes: its surface, its tile theme and whether new bends curve.
    sealed class RoadProfile
    {
        public static readonly List<RoadProfile> ListProfiles;

        public readonly string Name;
        public readonly bool Paved;
        public readonly VillageTheme Theme;
        public readonly bool Curved;

        static RoadProfile()
        {
            ListProfiles = new List<RoadProfile>();
            ListProfiles.Add(new RoadProfile("Village lane", false, VillageTheme.Tavern, true));
            ListProfiles.Add(new RoadProfile("Stone street", true, VillageTheme.Tavern, true));
            ListProfiles.Add(new RoadProfile("Straight street", true, VillageTheme.Tavern, false));
            ListProfiles.Add(new RoadProfile("Old track", false, VillageTheme.Abandoned, true));
            ListProfiles.Add(new RoadProfile("Demonic road", false, VillageTheme.Demonic, true));
        }

        RoadProfile(string Name, bool Paved, VillageTheme Theme, bool Curved)
        {
            this.Name = Name;
            this.Paved = Paved;
            this.Theme = Theme;
            this.Curved = Curved;
        }
    }
}
