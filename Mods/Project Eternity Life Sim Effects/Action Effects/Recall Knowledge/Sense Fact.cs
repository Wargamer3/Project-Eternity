using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a creature sees and moves.
    public static class SenseFact
    {
        private const int SlowestOrdinarySpeedFeet = 25;
        private const int FastestOrdinarySpeedFeet = 30;
        private const string SlowText = "moves slowly";
        private const string OrdinaryText = "moves as fast as most";
        private const string FastText = "moves fast";

        public static string GetAnswer(PlayerCharacter Creature)
        {
            return Describe(Creature, CreatureVision.GetVision(Creature), GetPaceText(Creature));
        }

        // It sees as it doesn't and moves at another pace. A creature that flies in sight still flies.
        public static string GetFalseAnswer(PlayerCharacter Creature)
        {
            CreatureVision.Visions BelievedVision = CreatureVision.Visions.Normal;
            if (CreatureVision.GetVision(Creature) == CreatureVision.Visions.Normal)
            {
                BelievedVision = CreatureVision.Visions.Darkvision;
            }

            string BelievedPace = FastText;
            if (GetPaceText(Creature) == FastText)
            {
                BelievedPace = SlowText;
            }

            return Describe(Creature, BelievedVision, BelievedPace);
        }

        private static string Describe(PlayerCharacter Creature, CreatureVision.Visions Vision, string PaceText)
        {
            List<string> ListPart = new List<string>();
            ListPart.Add(GetVisionText(Vision));
            ListPart.Add(PaceText);
            if (OverworldEncounter.GetFlySpeedFeet(Creature) > 0)
            {
                ListPart.Add("flies");
            }

            return "It " + CreatureFacts.JoinWords(ListPart) + ".";
        }

        private static string GetVisionText(CreatureVision.Visions Vision)
        {
            switch (Vision)
            {
                case CreatureVision.Visions.LowLightVision:
                    return "sees well in dim light";

                case CreatureVision.Visions.Darkvision:
                    return "sees in the dark";

                case CreatureVision.Visions.GreaterDarkvision:
                    return "sees even in magical darkness";

                default:
                    return "needs light to see";
            }
        }

        private static string GetPaceText(PlayerCharacter Creature)
        {
            if (Creature.Ancestry.Speed < SlowestOrdinarySpeedFeet)
            {
                return SlowText;
            }

            if (Creature.Ancestry.Speed > FastestOrdinarySpeedFeet)
            {
                return FastText;
            }

            return OrdinaryText;
        }
    }
}
