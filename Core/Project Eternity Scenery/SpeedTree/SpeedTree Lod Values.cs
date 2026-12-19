namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// What SpeedTreeRT tells the game to draw at a level of detail (SLodValues, nine words, constructor 828638E8): the level of each tree part,
    /// or -1 for none, the alpha test value each is drawn with, two leaf levels while one fades into the next, and how far the billboards are faded in.
    /// </summary>
    public sealed class SpeedTreeLodValues
    {
        public const int NoLevel = -1;

        private const float NoAlphaTest = -1f;

        public int BranchLevel;
        public float BranchAlphaTest;
        public int FrondLevel;
        public float FrondAlphaTest;
        public int FirstLeafLevel;
        public int SecondLeafLevel;
        public float FirstLeafAlphaTest;
        public float SecondLeafAlphaTest;
        public float BillboardFade;

        public SpeedTreeLodValues()
        {
            BranchLevel = NoLevel;
            BranchAlphaTest = NoAlphaTest;
            FrondLevel = NoLevel;
            FrondAlphaTest = NoAlphaTest;
            FirstLeafLevel = NoLevel;
            SecondLeafLevel = NoLevel;
            FirstLeafAlphaTest = NoAlphaTest;
            SecondLeafAlphaTest = NoAlphaTest;
            BillboardFade = 0f;
        }
    }
}
