using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Life Sim's picture settings, which its option menu changes.
    public static class PictureOptions
    {
        public static int Shadows = 2;
        public static bool Shade;
        public static bool Shafts;
        public static int Grass = 1;
        public static int Trees = 1;
        // What trees cast into the sun's shadow maps: 0 nothing; 1 their lighter card level, then their impostor; 2 also their full
        // mesh where a tree covers a large part of the nearest map; 3 their full mesh wherever a map shows them more than a few texels.
        public static int TreeShadows = 1;
        // For each tree shadow setting, the tree's radius in shadow map texels from which it casts its full mesh.
        public static readonly float[] ArrayTreeShadowFullTexels = new float[] { 0f, 1000000f, 400f, 64f };
        // How soon trees give way to their lighter authored levels: each step multiplies the share of the screen a tree's file asks for
        // at each level, so the full mesh and each lighter level end closer to the eye.
        public static int TreeLod = 2;
        public static readonly float[] ArrayTreeLodScales = new float[] { 1f, 1.5f, 2f };
        // The triangles the trees of the main view may draw each frame; 0 for no limit. Past it, trees take their lighter levels closer.
        public static int TreeTriangles = 0;
        public static readonly int[] ArrayTreeTriangleLimits = new int[] { 100000, 200000, 400000, 800000, 1600000, 0 };
        public static bool Lamps;
        // Lamp and candle light read from baked volumes, with walls casting shadows, instead of computed every frame.
        public static bool BakedLight = true;
        public static int Distance = 0;
        public static bool FastTime;
        public static bool Msaa;
        public static bool Voxel;
        public static string RenderDiagnostic = string.Empty;

        public static int ShadowCascades
        {
            get
            {
                if (Shadows <= 0)
                {
                    return 0;
                }
                else if (Shadows == 1)
                {
                    return 2;
                }
                else
                {
                    return 4;
                }
            }
        }

        public static float Reach
        {
            get
            {
                if (Distance <= 0)
                {
                    return 0.55f;
                }
                else if (Distance >= 2)
                {
                    return 1.4f;
                }
                else
                {
                    return 1f;
                }
            }
        }

        public static float GrassGap
        {
            get
            {
                if (Grass <= 1)
                {
                    return 1.75f;
                }
                else
                {
                    return 1f;
                }
            }
        }

        public static string ShadowLabel
        {
            get
            {
                if (Shadows <= 0)
                {
                    return "Off";
                }
                else if (Shadows == 1)
                {
                    return "Near";
                }
                else
                {
                    return "Full";
                }
            }
        }

        public static string LampLightLabel
        {
            get
            {
                if (BakedLight)
                {
                    return "Baked";
                }

                return "Real time";
            }
        }

        public static string GrassLabel
        {
            get
            {
                if (Grass <= 0)
                {
                    return "Off";
                }
                else if (Grass == 1)
                {
                    return "Thin";
                }
                else
                {
                    return "Full";
                }
            }
        }

        public static string TreeLabel
        {
            get
            {
                if (Trees <= 0)
                {
                    return "Low";
                }
                else
                {
                    return "Full";
                }
            }
        }

        public static float TreeLodScale
        {
            get
            {
                return Step(ArrayTreeLodScales, TreeLod);
            }
        }

        // The distance at which trees change level, as a share of the distance their files ask for.
        public static string TreeLodLabel
        {
            get
            {
                return ((int)(100f / TreeLodScale + 0.5f)).ToString() + " %";
            }
        }

        public static long TreeTriangleLimit
        {
            get
            {
                return ArrayTreeTriangleLimits[Math.Clamp(TreeTriangles, 0, ArrayTreeTriangleLimits.Length - 1)];
            }
        }

        public static string TreeTriangleLabel
        {
            get
            {
                return GetTriangleText(TreeTriangleLimit);
            }
        }

        // A triangle count as 100k or 1.6M; 0 as no limit.
        public static string GetTriangleText(long Triangles)
        {
            if (Triangles <= 0)
            {
                return "Unlimited";
            }

            if (Triangles >= 1000000)
            {
                return (Triangles / 1000000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
            }

            return (Triangles / 1000).ToString() + "k";
        }

        public static float TreeShadowFullTexels
        {
            get
            {
                return Step(ArrayTreeShadowFullTexels, TreeShadows);
            }
        }

        public static string TreeShadowLabel
        {
            get
            {
                if (TreeShadows <= 0)
                {
                    return "Off";
                }
                else if (TreeShadows == 1)
                {
                    return "Light";
                }
                else if (TreeShadows == 2)
                {
                    return "Near detail";
                }
                else
                {
                    return "Full";
                }
            }
        }

        public static string DistanceLabel
        {
            get
            {
                if (Distance <= 0)
                {
                    return "Short";
                }
                else if (Distance >= 2)
                {
                    return "Far";
                }
                else
                {
                    return "Medium";
                }
            }
        }

        public static void CycleShadows(int Direction)
        {
            Shadows = Wrap(Shadows + Direction, 3);
        }

        public static void CycleGrass(int Direction)
        {
            Grass = Wrap(Grass + Direction, 3);
        }

        public static void CycleDistance(int Direction)
        {
            Distance = Wrap(Distance + Direction, 3);
        }

        public static void CycleTrees(int Direction)
        {
            Trees = Wrap(Trees + Direction, 2);
        }

        public static void CycleTreeLod(int Direction)
        {
            TreeLod = Wrap(TreeLod + Direction, ArrayTreeLodScales.Length);
        }

        public static void CycleTreeTriangles(int Direction)
        {
            TreeTriangles = Wrap(TreeTriangles + Direction, ArrayTreeTriangleLimits.Length);
        }

        public static void CycleTreeShadows(int Direction)
        {
            TreeShadows = Wrap(TreeShadows + Direction, ArrayTreeShadowFullTexels.Length);
        }

        static float Step(float[] Steps, int Index)
        {
            if (Steps == null || Steps.Length == 0)
            {
                return 0f;
            }

            if (Index < 0)
            {
                Index = 0;
            }

            if (Index >= Steps.Length)
            {
                Index = Steps.Length - 1;
            }

            return Steps[Index];
        }

        static int Wrap(int Value, int Count)
        {
            if (Value < 0)
            {
                return Count - 1;
            }

            if (Value >= Count)
            {
                return 0;
            }

            return Value;
        }
    }
}
