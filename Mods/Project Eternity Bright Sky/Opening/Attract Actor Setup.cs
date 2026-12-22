namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character of an attract movie's scene, as its InitProc loads it: the cfg it is made from, the cfg of motions loaded onto it, the frame its
    /// first motion starts at, its size and the texture animation turned on.
    /// </summary>
    public class AttractActorSetup
    {
        public const int NoTextureAnimation = -1;

        /// <summary>
        /// The script's object it answers to.
        /// </summary>
        public readonly int ObjectIndex;
        public readonly string ConfigName;
        public readonly float StartFrame;

        /// <summary>
        /// The cfgs of motions loaded onto it after its own, their numbers from their KEY_START.
        /// </summary>
        public readonly string[] ArrayMotionConfigName;
        public float Scale;

        /// <summary>
        /// TexAnimeOn: the first of its cfgs with texture animations plays this one.
        /// </summary>
        public int TextureAnimation;

        public AttractActorSetup(int ObjectIndex, string ConfigName, float StartFrame)
            : this(ObjectIndex, ConfigName, StartFrame, new string[0])
        {
        }

        public AttractActorSetup(int ObjectIndex, string ConfigName, float StartFrame, string[] ArrayMotionConfigName)
        {
            this.ObjectIndex = ObjectIndex;
            this.ConfigName = ConfigName;
            this.StartFrame = StartFrame;
            this.ArrayMotionConfigName = ArrayMotionConfigName;
            Scale = 1f;
            TextureAnimation = NoTextureAnimation;
        }
    }
}
