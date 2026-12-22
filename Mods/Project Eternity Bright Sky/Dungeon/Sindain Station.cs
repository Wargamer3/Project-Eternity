namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The station beside the Rainbow Butterfly Wood. The part of the story that gives the star of the wood's last gate comes much later in the game:
    /// the station hands it over.
    /// </summary>
    public class SindainStation
    {
        /// <summary>
        /// How far the story must be, the flag of what the station gives then, the item and the floor of the wood it is for.
        /// </summary>
        public readonly int StoryFlag;
        public readonly int GivenFlag;
        public readonly int ItemNumber;
        public readonly int FloorNumber;

        /// <summary>
        /// Once the Rainbow Butterfly is beaten, the star of the eighth floor's gate.
        /// </summary>
        private static readonly SindainStation[] ArrayGift = { new SindainStation(260, 616, 362, 8) };

        private SindainStation(int StoryFlag, int GivenFlag, int ItemNumber, int FloorNumber)
        {
            this.StoryFlag = StoryFlag;
            this.GivenFlag = GivenFlag;
            this.ItemNumber = ItemNumber;
            this.FloorNumber = FloorNumber;
        }

        /// <summary>
        /// What the station has for the party now, or null.
        /// </summary>
        public static SindainStation GetGift(StoryEventPlayer StoryEvents)
        {
            foreach (SindainStation ActiveGift in ArrayGift)
            {
                if (StoryEvents.GetFlag(ActiveGift.StoryFlag) != 0 && StoryEvents.GetFlag(ActiveGift.GivenFlag) == 0)
                {
                    return ActiveGift;
                }
            }

            return null;
        }
    }
}
