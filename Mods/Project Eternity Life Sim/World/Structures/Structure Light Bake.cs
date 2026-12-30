using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Indoor light of one structure, in a grid of voxels around it. StructureLightBaker fills it on the GPU, fast or traced.
    // It holds the light of the lamps under its roofs, each in its own color, shadowed by the structure's models. Lamps in the open and
    // night lamps stay real time. It also holds the share of open sky each voxel sees, which dims the sky's ambient light indoors.
    // Positions are in the structure's render frame. The texture's width runs along X, its height along Z, and its depth along Y.
    public class StructureLightBake
    {
        public const int SlotX = 64;
        public const int SlotY = 32;
        public const int SlotZ = 64;

        public readonly int Revision;
        public readonly LightingVolumeData Volume;
        // The lamps whose light is in the bake, with the bulb and light each was baked with. The real-time lamp list leaves them out.
        public readonly List<BakedLamp> ListBakedLamp;
        // Traced with bounced light, so the shader needs no stand-in for it.
        public readonly bool Quality;
        // The Max bake's lightmaps of the structure's models, which they show in place of the volume. Null in the other bakes.
        public readonly BakedLightmap Lightmap;

        // The level of a volume is the trace level, as LightTraceSettings numbers it, and 0 for the fast bake.
        public StructureLightBake(int Revision, LightingVolumeData Volume, List<BakedLamp> ListBakedLamp, BakedLightmap Lightmap)
        {
            this.Revision = Revision;
            this.Volume = Volume;
            this.ListBakedLamp = ListBakedLamp;
            this.Lightmap = Lightmap;
            Quality = Volume.Level > 0;
        }

        public bool HoldsLamp(FurnitureItem Lamp)
        {
            foreach (BakedLamp HeldLamp in ListBakedLamp)
            {
                if (HeldLamp.Lamp == Lamp)
                {
                    return true;
                }
            }

            return false;
        }

        // The bake holds the lamp as it is now: same bulb, same light.
        public bool HoldsCurrentLamp(FurnitureItem Lamp)
        {
            foreach (BakedLamp HeldLamp in ListBakedLamp)
            {
                if (HeldLamp.Lamp == Lamp)
                {
                    return HeldLamp.IsCurrent();
                }
            }

            return false;
        }

        // The bake holds each of these lamps, as baked then or not.
        public bool HoldsEveryLamp(List<BakedLamp> ListExpectedLamp)
        {
            foreach (BakedLamp ExpectedLamp in ListExpectedLamp)
            {
                if (!HoldsLamp(ExpectedLamp.Lamp))
                {
                    return false;
                }
            }

            return true;
        }

        // Every lamp the bake holds is still as it was baked. A lamp added since then is not seen here.
        public bool AreLampsCurrent()
        {
            foreach (BakedLamp HeldLamp in ListBakedLamp)
            {
                if (!HeldLamp.IsCurrent())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
