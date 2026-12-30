using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The baked light volumes of the buildings near the focus: one dot per cell of the layer at chest height above the shown floor,
    // coloured by the lamp light it holds with its share of sky light added in blue.
    static class LightProbeOverlay
    {
        const int MaximumDots = 6000;
        const float ChestHeight = 40f;

        public static void Build(OverlayArea Area, OverlaySketch Sketch, List<string> ListLegend, HouseLightAtlas Atlas)
        {
            int Baked = 0;
            int Stale = 0;
            foreach (Structure NearHouse in Area.ListHouses)
            {
                if (!Atlas.HasBake(NearHouse))
                {
                    continue;
                }
                StructureLightBake Bake = Atlas.GetBake(NearHouse);
                Baked++;
                if (Bake.Revision != NearHouse.Revision)
                {
                    Stale++;
                }
                AddLayer(Area, Sketch, NearHouse, Bake.Volume);
                if (Sketch.DotCount >= MaximumDots)
                {
                    break;
                }
            }
            ListLegend.Add(Baked + " of " + Area.ListHouses.Count + " buildings near have baked light, " + Stale + " out of date");
            ListLegend.Add("Dot colour: lamp light, blue: sky share.");
            ListLegend.Add("Outdoors and unbaked buildings use real-time light.");
        }

        static void AddLayer(OverlayArea Area, OverlaySketch Sketch, Structure House, LightingVolumeData Volume)
        {
            Vector3 Origin = OverlayArea.GetHouseOrigin(House) + Volume.Origin;
            float Height = OverlayArea.GetHouseLevel(House) + BuildFloor.Surface(Area.Floor) + ChestHeight;
            int Layer = Convert.ToInt32(MathF.Floor((Height - Origin.Y) / Volume.Step));
            if (Layer < 0 || Layer >= Volume.SizeY)
            {
                return;
            }
            for (int Z = 0; Z < Volume.SizeZ; Z++)
            {
                for (int X = 0; X < Volume.SizeX; X++)
                {
                    if (Sketch.DotCount >= MaximumDots)
                    {
                        return;
                    }
                    Vector3 Point = Origin + new Vector3((X + .5f) * Volume.Step, (Layer + .5f) * Volume.Step, (Z + .5f) * Volume.Step);
                    if (!Area.IsNear(Point))
                    {
                        continue;
                    }
                    Vector4 Light = Volume.GetLight(X + Volume.SizeX * (Z + Volume.SizeZ * Layer));
                    Vector3 Lit = new Vector3(Light.X, Light.Y, Light.Z) + new Vector3(.15f, .3f, .6f) * Light.W;
                    float Brightest = Math.Max(1f, Math.Max(Lit.X, Math.Max(Lit.Y, Lit.Z)));
                    Sketch.AddDot(Point, new Color(Lit / Brightest));
                }
            }
        }
    }
}
