namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How someone who follows the household takes what it does. Everyone has a temperament for life.
    public static class CompanionTemperament
    {
        public enum Temperaments { Honest, Practical, Rough }

        private const int TemperamentCount = 3;

        public static Temperaments GetTemperament(TownPerson Person)
        {
            int Sum = 0;
            foreach (char Letter in Person.Id)
            {
                Sum += Letter;
            }

            switch (Sum % TemperamentCount)
            {
                case 0:
                    return Temperaments.Honest;

                case 1:
                    return Temperaments.Practical;

                default:
                    return Temperaments.Rough;
            }
        }

        // What a crime they see does to their opinion.
        public static int GetOpinionOfCrime(Temperaments Temperament, CrimeKinds Kind)
        {
            switch (Temperament)
            {
                case Temperaments.Honest:
                    return GetHonestOpinion(Kind);

                case Temperaments.Practical:
                    return GetPracticalOpinion(Kind);

                default:
                    return GetRoughOpinion(Kind);
            }
        }

        // What a favor to a town does to their opinion.
        public static int GetOpinionOfFavor(Temperaments Temperament, ReputationDeeds Favor)
        {
            if (Temperament == Temperaments.Rough || (Temperament == Temperaments.Practical && Favor == ReputationDeeds.MinorFavor))
            {
                return 0;
            }

            return 1;
        }

        private static int GetHonestOpinion(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                case CrimeKinds.Threat:
                    return -1;

                case CrimeKinds.Theft:
                    return -2;

                case CrimeKinds.Assault:
                    return -3;

                default:
                    return -6;
            }
        }

        // Money is money, but blood draws attention.
        private static int GetPracticalOpinion(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                case CrimeKinds.Threat:
                    return 0;

                case CrimeKinds.Theft:
                    return 1;

                case CrimeKinds.Assault:
                    return -2;

                default:
                    return -4;
            }
        }

        private static int GetRoughOpinion(CrimeKinds Kind)
        {
            switch (Kind)
            {
                case CrimeKinds.Trespass:
                    return 0;

                case CrimeKinds.Murder:
                    return -2;

                default:
                    return 1;
            }
        }
    }
}
