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
                AddLayer(Area, Sketch, NearHouse, Bake);
                if (Sketch.DotCount >= MaximumDots)
                {
                    break;
                }
            }
            ListLegend.Add(Baked + " of " + Area.ListHouses.Count + " buildings near have baked light, " + Stale + " out of date");
            ListLegend.Add("Dot colour: lamp light, blue: sky share.");
            ListLegend.Add("Outdoors and unbaked buildings use real-time light.");
        }

        static void AddLayer(OverlayArea Area, OverlaySketch Sketch, Structure House, StructureLightBake Bake)
        {
            Vector3 Origin = OverlayArea.GetHouseOrigin(House) + Bake.Origin;
            float Height = OverlayArea.GetHouseLevel(House) + BuildFloor.Surface(Area.Floor) + ChestHeight;
            int Layer = Convert.ToInt32(MathF.Floor((Height - Origin.Y) / Bake.Step));
            if (Layer < 0 || Layer >= Bake.SizeY)
            {
                return;
            }
            for (int Z = 0; Z < Bake.SizeZ; Z++)
            {
                for (int X = 0; X < Bake.SizeX; X++)
                {
                    if (Sketch.DotCount >= MaximumDots)
                    {
                        return;
                    }
                    Vector3 Point = Origin + new Vector3((X + .5f) * Bake.Step, (Layer + .5f) * Bake.Step, (Z + .5f) * Bake.Step);
                    if (!Area.IsNear(Point))
                    {
                        continue;
                    }
                    Vector4 Light = Bake.ArrayLight[X + Bake.SizeX * (Z + Bake.SizeZ * Layer)].ToVector4();
                    Vector3 Lit = new Vector3(Light.X, Light.Y, Light.Z) + new Vector3(.15f, .3f, .6f) * Light.W;
                    float Brightest = Math.Max(1f, Math.Max(Lit.X, Math.Max(Lit.Y, Lit.Z)));
                    Sketch.AddDot(Point, new Color(Lit / Brightest));
                }
            }
        }
    }
}
