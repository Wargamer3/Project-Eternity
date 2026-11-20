namespace ProjectEternity.GameScreens
{
    public static class PictureOptions
    {
        public static int Shadows = 0;
        public static bool Shade;
        public static bool Shafts;
        public static int Grass = 0;
        public static int Trees = 0;
        public static int TreeShadows = 1;
        public static int TreeNear = 1;
        public static int TreeFar = 2;
        public static bool Lamps;
        public static readonly float[] TreeNearMeters;
        public static readonly float[] TreeFarMeters;
        const float UnitsPerMeter = 32f;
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
                    return 1;
                }
                else
                {
                    return 3;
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
                    return "Disc";
                }
                else if (TreeShadows == 2)
                {
                    return "Near";
                }
                else
                {
                    return "Cast";
                }
            }
        }

        public static string TreeNearLabel
        {
            get
            {
                return Meters(TreeNearMeters, TreeNear);
            }
        }

        public static string TreeFarLabel
        {
            get
            {
                return Meters(TreeFarMeters, TreeFar);
            }
        }

        public static bool TreeDiscs
        {
            get
            {
                return TreeShadows == 1 || TreeShadows == 2;
            }
        }

        public static float TreeNearReach
        {
            get
            {
                return Step(TreeNearMeters, TreeNear) * UnitsPerMeter;
            }
        }

        public static float TreeFarReach
        {
            get
            {
                float Meters = Step(TreeFarMeters, TreeFar);
                if (Meters <= 0f)
                {
                    return float.MaxValue;
                }

                return Meters * UnitsPerMeter;
            }
        }

        public static float TreeDiscStart
        {
            get
            {
                if (TreeShadows != 2 || ShadowCascades <= 0)
                {
                    return 0f;
                }

                return TreeNearReach;
            }
        }

        public static float TreeDiscEnd
        {
            get
            {
                float Far = TreeFarReach;
                if (TreeShadows == 2 && Far < TreeNearReach)
                {
                    return TreeNearReach;
                }

                return Far;
            }
        }

        public static float TreeCanopyReach
        {
            get
            {
                if (TreeShadows >= 3)
                {
                    return TreeFarReach;
                }

                if (TreeShadows == 2)
                {
                    return TreeNearReach;
                }

                return 0f;
            }
        }

        static PictureOptions()
        {
            TreeNearMeters = new float[]
    {
        3f,
        5f,
        8f,
        12f,
        20f
    };
            TreeFarMeters = new float[]
    {
        12f,
        20f,
        40f,
        80f,
        0f
    };
        }


        public static bool CastsTreeCanopy(int Cascade)
        {
            if (ShadowCascades <= 0 || Cascade < 0 || Cascade >= ShadowCascades)
            {
                return false;
            }

            if (TreeShadows >= 3)
            {
                return true;
            }

            return TreeShadows == 2 && Cascade == 0;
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

        public static void CycleTreeShadows(int Direction)
        {
            TreeShadows = Wrap(TreeShadows + Direction, 4);
        }

        public static void CycleTreeNear(int Direction)
        {
            TreeNear = Wrap(TreeNear + Direction, TreeNearMeters.Length);
        }

        public static void CycleTreeFar(int Direction)
        {
            TreeFar = Wrap(TreeFar + Direction, TreeFarMeters.Length);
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

        static string Meters(float[] Steps, int Index)
        {
            float Value = Step(Steps, Index);
            if (Value <= 0f)
            {
                return "All";
            }

            return ((int)Value).ToString() + " m";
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
