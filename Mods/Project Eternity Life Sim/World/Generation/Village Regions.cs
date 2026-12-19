using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Splits the map between the village themes. The Tavern region is centered on the market town. Each other region the settings
    // keep is centered on the village farthest from the centers already chosen. A site belongs to the region whose center is nearest
    // once each distance is divided by that region's scale, so a larger scale pushes its borders outward.
    public sealed class VillageRegions
    {
        readonly List<Vector2> ListCenters;
        readonly List<VillageTheme> ListThemes;
        readonly List<float> ListScales;

        public VillageRegions(List<Vector2> ListTowns, int TavernTown, GenerationSettings Settings)
        {
            ListCenters = new List<Vector2>();
            ListThemes = new List<VillageTheme>();
            ListScales = new List<float>();
            if (ListTowns.Count == 0)
            {
                return;
            }

            AddRegion(ListTowns[TavernTown], VillageTheme.Tavern, Settings);
            if (Settings.HasAbandonedRegion && ListCenters.Count < ListTowns.Count)
            {
                AddRegion(GetFarthestTown(ListTowns), VillageTheme.Abandoned, Settings);
            }
            if (Settings.HasDemonicRegion && ListCenters.Count < ListTowns.Count)
            {
                AddRegion(GetFarthestTown(ListTowns), VillageTheme.Demonic, Settings);
            }
        }

        void AddRegion(Vector2 Center, VillageTheme Theme, GenerationSettings Settings)
        {
            ListCenters.Add(Center);
            ListThemes.Add(Theme);
            ListScales.Add(Settings.GetRegionScale(Theme));
        }

        // The village whose nearest region center is the farthest away.
        Vector2 GetFarthestTown(List<Vector2> ListTowns)
        {
            float Widest = 0f;
            Vector2 Farthest = ListTowns[0];
            foreach (Vector2 Town in ListTowns)
            {
                float Distance = float.MaxValue;
                foreach (Vector2 Center in ListCenters)
                {
                    Distance = System.Math.Min(Distance, Vector2.DistanceSquared(Town, Center));
                }
                if (Distance > Widest)
                {
                    Widest = Distance;
                    Farthest = Town;
                }
            }
            return Farthest;
        }

        public VillageTheme At(Vector2 Site)
        {
            VillageTheme Region = VillageTheme.Tavern;
            float Nearest = float.MaxValue;
            for (int C = 0; C < ListCenters.Count; C++)
            {
                float Distance = Vector2.DistanceSquared(Site, ListCenters[C]) / (ListScales[C] * ListScales[C]);
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    Region = ListThemes[C];
                }
            }
            return Region;
        }
    }
}
