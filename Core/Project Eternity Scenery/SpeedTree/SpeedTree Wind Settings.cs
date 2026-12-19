namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The wind settings of the SPT header (block 1011 to 1012, 82897D18) the port uses: the leaf rocking factors of 5004 and the scale of 5005.
    /// Compute copies them into the tree's wind object (82877BA0), which rocks the leaf cards and meshes when the game fetches the leaves.
    /// </summary>
    public sealed class SpeedTreeWindSettings
    {
        public float LeafRockingAmplitude;
        public float LeafRockingFrequency;
        public float LeafRockingScale;

        /// <summary>
        /// Reads the tokens up to 1012: the first two components of 5004 and the value of 5005. The other settings are read past.
        /// </summary>
        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 1012)
            {
                switch (Token)
                {
                    case 5004:
                        LeafRockingAmplitude = Reader.GetSingle();
                        LeafRockingFrequency = Reader.GetSingle();
                        Reader.GetSingle();
                        break;

                    case 5005:
                        LeafRockingScale = Reader.GetSingle();
                        break;

                    default:
                        Reader.SkipSetting(Token);
                        break;
                }

                Token = Reader.GetToken();
            }
        }
    }
}
