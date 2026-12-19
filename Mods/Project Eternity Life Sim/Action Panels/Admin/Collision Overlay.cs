using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The boxes that block a walking character near the focus: the solids of buildings, loose props and tree trunks.
    static class CollisionOverlay
    {
        const int MaximumBoxes = 1200;

        public static void Build(OverlayArea Area, OverlaySketch Sketch, List<string> ListLegend)
        {
            int Count = 0;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            foreach (Structure NearHouse in Area.ListHouses)
            {
                ListSolids.Clear();
                StructureWorld.Solids(NearHouse.Furniture, NearHouse.Buildings, Vector2.Zero, ListSolids);
                Count += AddSolids(Area, Sketch, ListSolids, OverlayArea.GetHouseOrigin(NearHouse), Color.Yellow, MaximumBoxes - Count);
            }
            foreach (MapInfo NearChunk in Area.ListChunks)
            {
                ListSolids.Clear();
                StructureWorld.Solids(NearChunk.LooseFurniture, NearChunk.LooseBuildings, Vector2.Zero, ListSolids);
                Count += AddSolids(Area, Sketch, ListSolids, ChunkOrigin.Shift(NearChunk), Color.Lime, MaximumBoxes - Count);
                if (!Area.OnlyFloor || Area.Floor == 0)
                {
                    ListSolids.Clear();
                    ForestScatter.Collect(NearChunk, ListSolids);
                    Count += AddSolids(Area, Sketch, ListSolids, ChunkOrigin.Shift(NearChunk), Color.ForestGreen, MaximumBoxes - Count);
                }
            }
            ListLegend.Add(Count + " blocking boxes within 32 m");
            ListLegend.Add("Yellow: buildings. Lime: loose props. Green: trunks.");
            if (Count >= MaximumBoxes)
            {
                ListLegend.Add("Only the first " + MaximumBoxes + " are drawn.");
            }
        }

        static int AddSolids(OverlayArea Area, OverlaySketch Sketch, List<BoxVolume> ListSolids, Vector3 RenderOrigin, Color Tint, int Room)
        {
            int Added = 0;
            foreach (BoxVolume Solid in ListSolids)
            {
                if (Added >= Room)
                {
                    break;
                }
                if (!Area.ShowsFloor(Solid.Floor) || !Area.IsNear(RenderOrigin + new Vector3(Solid.Position.X, 0f, Solid.Position.Y)))
                {
                    continue;
                }
                Sketch.AddBox(Solid, RenderOrigin, Tint);
                Added++;
            }
            return Added;
        }
    }
}
