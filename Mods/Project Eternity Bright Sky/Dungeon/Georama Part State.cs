namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How far the player took one plot's part (EDITPARTS_INFO, saved as SV_EDIT_PARTS_INFO): whether it was found, how many copies stand
    /// and may stand, which of its six elements are set and whether its completion event has run (bit 0 of completion_flags).
    /// </summary>
    public class GeoramaPartState
    {
        public bool IsObtained;
        public int Placed;
        public int Stock;
        public bool IsCompletionEventSeen;
        public readonly bool[] ArrayElementEnabled;

        public GeoramaPartState()
        {
            IsObtained = false;
            Placed = 0;
            Stock = 0;
            IsCompletionEventSeen = false;
            ArrayElementEnabled = new bool[GeoramaPartData.ElementCount];
        }
    }
}
