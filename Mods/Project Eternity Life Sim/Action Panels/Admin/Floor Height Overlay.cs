using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The storeys of the buildings near the focus: an outline of each building at the height of each of its floors with that height,
    // the floor the editor shows in cyan.
    static class FloorHeightOverlay
    {
        public static void Build(OverlayArea Area, OverlaySketch Sketch, List<string> ListLegend)
        {
            foreach (Structure NearHouse in Area.ListHouses)
            {
                BoundingBox Bounds = NearHouse.Bounds;
                float Level = OverlayArea.GetHouseLevel(NearHouse);
                int Top = BuildFloor.Index(Math.Max(0f, Bounds.Max.Z - Level - 1f));
                for (int F = 0; F <= Top; F++)
                {
                    if (!Area.ShowsFloor(F))
                    {
                        continue;
                    }
                    float Height = Level + BuildFloor.Surface(F);
                    Color Tint = Color.Gray;
                    if (F == Area.Floor)
                    {
                        Tint = Color.Cyan;
                    }
                    Vector3 First = new Vector3(Bounds.Min.X, Height, Bounds.Min.Y);
                    Vector3 Second = new Vector3(Bounds.Max.X, Height, Bounds.Min.Y);
                    Vector3 Third = new Vector3(Bounds.Max.X, Height, Bounds.Max.Y);
                    Vector3 Fourth = new Vector3(Bounds.Min.X, Height, Bounds.Max.Y);
                    Sketch.AddSegment(First, Second, Tint);
                    Sketch.AddSegment(Second, Third, Tint);
                    Sketch.AddSegment(Third, Fourth, Tint);
                    Sketch.AddSegment(Fourth, First, Tint);
                    Sketch.AddLabel(First, InteriorSurvey.GetFloorName(F) + "  " + GetMeters(Height - Level) + " (" + GetMeters(Height) + ")", Tint);
                }
            }
            ListLegend.Add(Area.ListHouses.Count + " buildings within 32 m");
            ListLegend.Add("Each floor is " + GetMeters(BuildFloor.Story) + " above the last.");
            ListLegend.Add("Label: floor, height above the lot, absolute height.");
        }

        static string GetMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00") + " m";
        }
    }
}
