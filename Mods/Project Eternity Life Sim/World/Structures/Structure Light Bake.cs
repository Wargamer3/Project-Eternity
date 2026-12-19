using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Indoor light of one structure, in a grid of voxels around it. StructureLightBaker fills it on the GPU, fast or traced.
    // Rgb holds the light of the lamps under its roofs, each in its own color, shadowed by the structure's models. Lamps in the open and
    // night lamps stay real time.
    // Alpha holds the share of open sky each voxel sees, which dims the sky's ambient light indoors.
    // Positions are in the structure's render frame. The texture's width runs along X, its height along Z, and its depth along Y.
    public class StructureLightBake
    {
        public const int SlotX = 64;
        public const int SlotY = 32;
        public const int SlotZ = 64;

        public readonly int Revision;
        public readonly Vector3 Origin;
        public readonly float Step;
        public readonly int SizeX;
        public readonly int SizeY;
        public readonly int SizeZ;
        public readonly HalfVector4[] ArrayLight;
        // Xyz sums the direction toward each lamp weighted by its strength, w sums the strengths.
        public readonly HalfVector4[] ArrayAim;
        // The lamps whose light is in the bake, with the bulb and light each was baked with. The real-time lamp list leaves them out.
        public readonly List<BakedLamp> ListBakedLamp;
        // Traced with bounced light, so the shader needs no stand-in for it.
        public readonly bool Quality;
        // The trace level, as LightTraceSettings numbers it. 0 for the fast bake.
        public readonly int Level;
        // In a traced bake, the light the sun bounces in at each of BakedSun's hours, for a sun of unit strength. Null in a fast bake.
        public readonly HalfVector4[] ArraySun;
        // The Max bake's lightmaps of the structure's models, which they show in place of the volume. Null in the other bakes.
        public readonly BakedLightmap Lightmap;

        public StructureLightBake(int Revision, Vector3 Origin, float Step, int SizeX, int SizeY, int SizeZ, List<BakedLamp> ListBakedLamp, int Level, BakedLightmap Lightmap)
        {
            this.Lightmap = Lightmap;
            this.Level = Level;
            Quality = Level > 0;
            this.Revision = Revision;
            this.Origin = Origin;
            this.Step = Step;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            this.ListBakedLamp = ListBakedLamp;
            ArrayLight = new HalfVector4[SizeX * SizeY * SizeZ];
            ArrayAim = new HalfVector4[SizeX * SizeY * SizeZ];
            if (Quality)
            {
                ArraySun = new HalfVector4[SizeX * SizeY * SizeZ];
            }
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
