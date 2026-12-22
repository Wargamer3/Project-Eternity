using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The water of the Fish Monster Swamp. The game's fishing is not ported: with Noam's rod, the two fish the story asks for bite at once, the
    /// Holy One where the game puts it (MardanEventPlace, with a poison apple as the bait) and the Priscleen from the bank beside Noam.
    /// </summary>
    public static class SwampPond
    {
        public enum Catches { None, HolyOne, Priscleen }

        public const int ItemPriscleen = 310;
        private const int ItemRod = 302;
        public const int ItemPoisonApple = 291;

        /// <summary>
        /// The party knows where the Holy One lives, has caught it, and has brought it a Priscleen.
        /// </summary>
        private const int PlaceKnownFlag = 235;
        private const int HolyOneCaughtFlag = 240;
        private const int HolyOneHelpedFlag = 245;

        /// <summary>
        /// The program of the Holy One's catch.
        /// </summary>
        public const int HolyOneEvent = 505;

        private const float FishingDistance = 90f;

        private static readonly Vector3 HolyOnePlace = new Vector3(-297.56f, 0f, -373.68f);
        private static readonly Vector3 PriscleenPlace = new Vector3(2100f, 0f, 900f);

        /// <summary>
        /// The fish that bites from where the player stands.
        /// </summary>
        public static Catches GetCatch(Vector3 Position, StoryEventPlayer StoryEvents, PartyBag Bag)
        {
            if (Bag.GetCount(ItemRod) == 0 || StoryEvents.GetFlag(PlaceKnownFlag) == 0)
            {
                return Catches.None;
            }

            if (StoryEvents.GetFlag(HolyOneCaughtFlag) == 0)
            {
                if (Bag.GetCount(ItemPoisonApple) > 0 && Vector3.Distance(Position, HolyOnePlace) < FishingDistance)
                {
                    return Catches.HolyOne;
                }

                return Catches.None;
            }

            if (StoryEvents.GetFlag(HolyOneHelpedFlag) == 0 && Bag.GetCount(ItemPriscleen) == 0 && Vector3.Distance(Position, PriscleenPlace) < FishingDistance)
            {
                return Catches.Priscleen;
            }

            return Catches.None;
        }
    }
}
