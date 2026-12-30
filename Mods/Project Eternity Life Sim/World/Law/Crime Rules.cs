namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much each crime costs whoever is known to have committed it.
    public static class CrimeRules
    {
        public static ReputationDeeds GetDeed(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                case CrimeKinds.Threat:
                    return ReputationDeeds.MinorDisservice;

                case CrimeKinds.Theft:
                    return ReputationDeeds.ModerateDisservice;

                default:
                    return ReputationDeeds.MajorDisservice;
            }
        }

        // In coins.
        public static int GetFine(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                    return 5;

                case CrimeKinds.Threat:
                    return 10;

                case CrimeKinds.Theft:
                    return 20;

                case CrimeKinds.Assault:
                    return 40;

                default:
                    return 200;
            }
        }

        // How long the guards look for whoever did it.
        public static double GetWantedHours(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                case CrimeKinds.Threat:
                    return 24d;

                case CrimeKinds.Theft:
                    return 72d;

                case CrimeKinds.Assault:
                    return 168d;

                default:
                    return 720d;
            }
        }

        // As it is told: Wren told of the assault on Otto.
        public static string GetText(CrimeKinds Kind, string VictimName)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                    return "the intrusion at " + VictimName + "'s";

                case CrimeKinds.Threat:
                    return "the threats to " + VictimName;

                case CrimeKinds.Theft:
                    return "the theft from " + VictimName;

                case CrimeKinds.Assault:
                    return "the assault on " + VictimName;

                default:
                    return "the murder of " + VictimName;
            }
        }
    }
}
