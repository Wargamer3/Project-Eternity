namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The residents who come near someone in disguise look at them once.
    public sealed class DisguiseWatch
    {
        private const double SecondsBetween = 1d;
        private const float LookMeters = 10f;
        private const double RemarkSeconds = 3d;
        private const string RecognizingRemark = "Wait... I know you!";
        private const string DoubtingRemark = "Something is off about that one.";

        private double SecondsLeft;

        public void Advance(NavMapGameManager Manager, double Seconds)
        {
            SecondsLeft -= Seconds;
            if (SecondsLeft > 0d || !Manager.HasCrimes)
            {
                return;
            }

            SecondsLeft = SecondsBetween;
            foreach (PlayerCharacter DisguisedCharacter in GuardRules.GetPlayerCharacters())
            {
                if (DisguisedCharacter.Disguise.IsWorn && DisguisedCharacter.Combat.CombatEncounter == null)
                {
                    Watch(DisguisedCharacter);
                }
            }
        }

        private static void Watch(PlayerCharacter DisguisedCharacter)
        {
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                if (DisguisedCharacter.Disguise.HasLooked(Resident) || !WitnessSight.CanWitness(Resident, DisguisedCharacter)
                    || GuardRules.GetDistance(Resident, DisguisedCharacter) > LookMeters * PracticeMath.UnitsPerMeter)
                {
                    continue;
                }

                StrikeDegree Degree = DisguisedCharacter.Disguise.ShowTo(Resident);
                if (Degree == StrikeDegree.CriticalFailure)
                {
                    SpeechBubbles.Say(Resident, RecognizingRemark, RemarkSeconds);
                }
                else if (Degree == StrikeDegree.Failure)
                {
                    SpeechBubbles.Say(Resident, DoubtingRemark, RemarkSeconds);
                }
            }
        }
    }
}
