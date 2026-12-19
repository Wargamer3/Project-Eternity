using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The detail level each piece drew at in the last frame, as a dot on it, and the buildings drawn as something other than their
    // pieces, such as a proxy or a horizon mass, with that name. Read from the render costs, which count while the overlay is shown.
    static class ActiveLodOverlay
    {
        public static void Draw(CustomSpriteBatch Batch, EditorRing Ring, OverlayArea Area, RenderCostFrame Costs)
        {
            DrawnPieceLods Drawn = Costs.PieceLods.Drawn;
            for (int P = 0; P < Drawn.ListShownPoints.Count; P++)
            {
                if (Area.IsNear(Drawn.ListShownPoints[P]))
                {
                    Ring.DrawDot(Batch, Drawn.ListShownPoints[P], 5, GetLevelColor(Drawn.ListShownLevels[P]));
                }
            }
            foreach (RenderCostGroup DrawnGroup in Costs.ListShownGroups)
            {
                if (DrawnGroup.House == null || DrawnGroup.Representation == "Pieces")
                {
                    continue;
                }
                Vector3 Point = new Vector3(DrawnGroup.WorldPoint.X, DrawnGroup.WorldPoint.Z, DrawnGroup.WorldPoint.Y);
                Ring.DrawLabel(Batch, Point, DrawnGroup.Representation, Color.Violet);
            }
        }

        public static void AddLegend(List<string> ListLegend, RenderCostFrame Costs)
        {
            ListLegend.Add(Costs.PieceLods.Drawn.ListShownPoints.Count + " pieces drawn last frame");
            ListLegend.Add("Green LOD0, yellow LOD1, orange LOD2, red LOD3+.");
            ListLegend.Add("Grey hidden by its LODs, magenta box fallback.");
            ListLegend.Add("Violet labels: buildings drawn as proxies or masses.");
        }

        static Color GetLevelColor(int Level)
        {
            switch (Level)
            {
                case DrawnPieceLods.BoxLevel:
                    return Color.Magenta;

                case DrawnPieceLods.HiddenLevel:
                    return Color.Gray;

                case 0:
                    return Color.LightGreen;

                case 1:
                    return Color.Yellow;

                case 2:
                    return Color.Orange;

                default:
                    return Color.Red;
            }
        }
    }
}
