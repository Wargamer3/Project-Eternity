namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// DEPTH_OF_FIELD_INFO: what of a town is blurred (its cfg's DOF line, EdSetDOF, _SET_DOF_LEVEL). A town without the line has the game's own setting.
    /// </summary>
    public class DungeonDepthOfField
    {
        private const float DefaultNearDistance = 400f;
        private const float DefaultFarDistance = 1000f;
        private const int DefaultLevel = 2;
        private const int DefaultStrength = 64;
        private const float FullStrength = 128f;

        private int StrengthShare;

        public float NearDistance;
        public float FarDistance;

        /// <summary>
        /// None below 0, past the near distance alone for 1, past both for 2.
        /// </summary>
        public int Level;

        /// <summary>
        /// How far the edges of the far blur wander, in 16ths of a pixel; 0 for none.
        /// </summary>
        public int Haze;

        public DungeonDepthOfField()
        {
            SetLevel(0);
        }

        public bool IsDrawn
        {
            get
            {
                return Level >= 0;
            }
        }

        /// <summary>
        /// How strongly the blur covers the picture, from 0 to 1.
        /// </summary>
        public float Strength
        {
            get
            {
                return StrengthShare / FullStrength;
            }
        }

        /// <summary>
        /// The cfg's DOF line; its hours are read and never used.
        /// </summary>
        public void Set(int NewLevel, float NewNearDistance, float NewFarDistance, int NewStrength, int NewHaze)
        {
            NearDistance = NewNearDistance;
            FarDistance = NewFarDistance;
            StrengthShare = NewStrength;
            Haze = NewHaze;
            SetLevel(NewLevel);
        }

        /// <summary>
        /// EdSetDOFLevel: 0 brings the game's own setting back.
        /// </summary>
        public void SetLevel(int NewLevel)
        {
            Level = NewLevel;
            if (NewLevel == 0)
            {
                NearDistance = DefaultNearDistance;
                FarDistance = DefaultFarDistance;
                Level = DefaultLevel;
                StrengthShare = DefaultStrength;
                Haze = 0;
            }
        }
    }
}
