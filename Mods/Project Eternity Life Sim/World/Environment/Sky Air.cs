namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weather of the air around the eye, weighed from several forecast samples so zone edges fade instead of cutting.
    sealed class SkyAir
    {
        public float FogDensity;
        public float Falling;
        public float Cover;
        public float Warm;
        // How dark storm clouds make the sky, from the periods' cloud darkness.
        public float Storm;
        // The cloud layer's height in metres.
        public float Height;

        public void Clear()
        {
            FogDensity = 0f;
            Falling = 0f;
            Cover = 0f;
            Warm = 0f;
            Storm = 0f;
            Height = 0f;
        }
    }
}
