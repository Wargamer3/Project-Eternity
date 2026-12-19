namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One frond texture (SpeedTreeRT's 0x2c-byte record, block 14000 to 14001): the blade's width to length ratio, its size and the range of angles it is turned by.
    /// </summary>
    public sealed class SpeedTreeFrondTexture
    {
        public string Name;
        public float AspectRatio;
        public float SizeScale;
        public float MinimumAngle;
        public float MaximumAngle;

        public SpeedTreeFrondTexture()
        {
            Name = string.Empty;
        }

        public void Read(SpeedTreeTokenReader Reader)
        {
            int Token = Reader.GetToken();
            while (Token != 14001)
            {
                switch (Token)
                {
                    case 14002:
                        Name = Reader.GetString();
                        break;

                    case 14003:
                        AspectRatio = Reader.GetSingle();
                        break;

                    case 14004:
                        SizeScale = Reader.GetSingle();
                        break;

                    case 14005:
                        MinimumAngle = Reader.GetSingle();
                        break;

                    case 14006:
                        MaximumAngle = Reader.GetSingle();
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
