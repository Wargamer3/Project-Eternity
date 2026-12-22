namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A catch on the record board (SV_FISH_DATA): the kind of fish and its size in centimetres.
    /// </summary>
    public class FishingRank
    {
        public readonly int Kind;
        public readonly int Size;

        public FishingRank(int Kind, int Size)
        {
            this.Kind = Kind;
            this.Size = Size;
        }
    }
}
